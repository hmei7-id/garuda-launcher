using System.Text.RegularExpressions;
// GARUDA's engine backend: the AMER engine (larp.exe), installed as garuda_engine.
//
// The launcher keeps every one of its own settings and screens; when the runner is AMER's larp.exe
// (https://github.com/MorizBrasco/amer, GPL-3.0 like GARUDA) the launch is translated from the
// GARUDA command line ("play ... --set GARUDA_*") to AMER's ("run <game> --console <c> --execute"
// plus LARP_* environment). larp.exe runs as its own process: no AMER code is linked in here.
//
// Shared with GARUDA on purpose: the save/data folder (Paths.DataDir, so the user's save and the
// title's settings.ini with first-person / motion blur / DOF / density options carry over), the
// DLSS / FSR / MFG-Unlocker DLL folders the launcher already manages, and the launcher's own
// settings file (the AMER runner path is stored under its own key so a GARUDA-only launcher
// reading the same file keeps its garuda.exe runner).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Win32;

namespace GarudaLauncher
{
    public static class AmerBackend
    {
        public const string RunnerKey = "GARUDA_LAUNCHER_ENGINE_RUNNER";
        public const string GameTitle = "Garuda | hmei7.id";
        /// <summary>The product name of engines built before the rename to hmei7.id (fallback copies still carry it).</summary>
        public const string OldGameTitle = "Garuda | Lam Dev";

        /// <summary>True for the product name garuda.exe carries, old or new.</summary>
        public static bool IsGarudaProduct(string productName)
        {
            return string.Equals(productName, GameTitle, StringComparison.Ordinal) || string.Equals(productName, OldGameTitle, StringComparison.Ordinal);
        }

        // ---- window title: "Americas | LarpCity dev 27 fps ..." -> "Garuda | hmei7.id 27 fps ..." ----
        // The engine rewrites its caption with the frame rate every few seconds, so the launcher keeps
        // renaming it while the game runs (larp.exe itself is left untouched: changing the binary would
        // invalidate the warmed pipeline cache).
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool EnumWindows(EnumProc cb, IntPtr lp);
        delegate bool EnumProc(IntPtr h, IntPtr lp);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr h);
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern int GetWindowTextW(IntPtr h, StringBuilder sb, int max);
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern int GetClassNameW(IntPtr h, StringBuilder sb, int max);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr h, int nCmdShow);
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern IntPtr SendMessageTimeoutW(IntPtr h, uint msg, IntPtr wp, string lp, uint flags, uint timeout, out IntPtr result);

        // "<anything> | LarpCity dev <counters>": the engine builds it on whatever caption the window has,
        // so "Americas | LarpCity dev 27 fps" and "Garuda | hmei7.id | LarpCity dev 27 fps" both occur.
        static readonly System.Text.RegularExpressions.Regex EngineCaption =
            new System.Text.RegularExpressions.Regex(@"^.*?\s*\|\s*(?:LarpCity(?:\s+(?:dev|v?\d[\w.\-]*))?|larp\b|vodka\b(?:\s+v?\d[\w.\-]*)?)(?<rest>.*)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        public static string RenameCaption(string caption)
        {
            if (string.IsNullOrEmpty(caption)) return null;
            var m = EngineCaption.Match(caption);
            string want = m.Success ? GameTitle + m.Groups["rest"].Value
                        : (caption.StartsWith(GameTitle, StringComparison.Ordinal) ? caption : GameTitle);   // the title's bare name
            return string.Equals(want, caption, StringComparison.Ordinal) ? null : want;
        }

        public static void StartTitleThread(System.Diagnostics.Process p, bool hideUacOverlays = false)
        {
            var t = new System.Threading.Thread(delegate()
            {
                try
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    while (!p.HasExited)
                    {
                        uint want = (uint)p.Id;
                        var wins = new List<IntPtr>();
                        EnumWindows(delegate(IntPtr h, IntPtr lp)
                        {
                            uint pid; GetWindowThreadProcessId(h, out pid);
                            if (pid == want && IsWindowVisible(h)) wins.Add(h);
                            return true;
                        }, IntPtr.Zero);
                        foreach (IntPtr h in wins)
                        {
                            if (hideUacOverlays)
                            {
                                // Windows 11 spawns 50x50 UAC_InputIndicatorOverlayWnd inside larp.exe before swapchain
                                // creation; hiding it prevents larp.exe from binding D3D12 to the 50x50 box (blank white screen).
                                var cls = new StringBuilder(128);
                                GetClassNameW(h, cls, cls.Capacity);
                                string c = cls.ToString();
                                if (c.StartsWith("UAC_", StringComparison.OrdinalIgnoreCase)
                                    || c.StartsWith("UAC ", StringComparison.OrdinalIgnoreCase))
                                {
                                    ShowWindow(h, 0 /* SW_HIDE */);
                                    continue;
                                }
                            }
                            var sb = new StringBuilder(512);
                            GetWindowTextW(h, sb, sb.Capacity);
                            string renamed = RenameCaption(sb.ToString());
                            if (renamed != null && sb.Length > 0)
                            {
                                IntPtr r;
                                SendMessageTimeoutW(h, 0x000C /* WM_SETTEXT */, IntPtr.Zero, renamed, 0x0002 /* SMTO_ABORTIFHUNG */, 200, out r);
                            }
                        }
                        System.Threading.Thread.Sleep((hideUacOverlays && sw.Elapsed.TotalSeconds < 20.0) ? 25 : 150);
                    }
                }
                catch { }
            });
            t.IsBackground = true;
            t.Name = "garuda-title";
            t.Start();
        }

        // Where the AMER build is looked for, first hit wins (an explicit saved path is checked before these).
        public static IEnumerable<string> CandidateRunners()
        {
            string env = Environment.GetEnvironmentVariable("GARUDA_AMER_EXE");
            if (!string.IsNullOrWhiteSpace(env)) yield return env.Trim().Trim('"');
#if GARUDA_RELEASE
            // The release looks only beside itself (and in its own data folder).
            yield return Path.Combine(Paths.RepoRoot, @"garuda_engine\bin\garuda.exe");
            yield return Path.Combine(Paths.GarudaAppData, @"garuda_engine\bin\garuda.exe");
            yield break;
#else
            yield return @"F:\project_six\garuda_engine\bin\garuda.exe";
            yield return Path.Combine(Paths.RepoRoot, @"garuda_engine\bin\garuda.exe");
            yield return Path.Combine(Paths.GarudaAppData, @"garuda_engine\bin\garuda.exe");
            yield return @"F:\project_six\garuda_engine\bin\larp.exe";
            yield return Path.Combine(Paths.RepoRoot, @"garuda_engine\bin\larp.exe");
            yield return Path.Combine(Paths.GarudaAppData, @"garuda_engine\bin\larp.exe");
#endif
        }

        /// <summary>The second engine ("Kualitas Visual"): VODKA's vodka.exe, if installed.</summary>
        public static string FindVodkaRunner()
        {
            string env = Environment.GetEnvironmentVariable("GARUDA_VODKA_EXE");
            var c = new List<string>();
            if (!string.IsNullOrWhiteSpace(env)) c.Add(env.Trim().Trim('"'));
#if !GARUDA_RELEASE
            c.Add(@"F:\project_six\vodka_engine\v0.7.1\vodka.exe");
#endif
            c.Add(Path.Combine(Paths.RepoRoot, @"vodka_engine\v0.7.1\vodka.exe"));
            foreach (string x in c) { try { if (File.Exists(x)) return Path.GetFullPath(x); } catch { } }
            return null;
        }

        /// <summary>The default engine ("Performa"): AMER's larp.exe.</summary>
        public static string FindPerformanceRunner()
        {
            foreach (string c in CandidateRunners())
            {
                try { if (File.Exists(c) && !IsVodka(c)) return Path.GetFullPath(c); } catch { }
            }
            return null;
        }

        public static string FindRunner(string saved)
        {
            if (IsAmer(saved) && File.Exists(saved))
            {
                // A saved garuda_engine\bin\larp.exe moves to garuda.exe beside it (same engine, Garuda's name and icon).
                try
                {
                    if (string.Equals(Path.GetFileName(saved), "larp.exe", StringComparison.OrdinalIgnoreCase))
                    {
                        string g = Path.Combine(Path.GetDirectoryName(saved), "garuda.exe");
                        if (File.Exists(g) && IsAmer(g)) return g;
                    }
                }
                catch { }
                return saved;
            }
            foreach (string c in CandidateRunners())
            {
                try { if (File.Exists(c)) return Path.GetFullPath(c); } catch { }
            }
            return null;
        }

        /// <summary>True when runnerPath points to an external LARP More Better binary (larp.exe / larp-znver5.exe outside garuda_engine).</summary>
        public static bool IsLarpEngine(string runnerPath)
        {
            if (string.IsNullOrEmpty(runnerPath)) return false;
            string n = Path.GetFileName(runnerPath);
            if (!string.Equals(n, "larp.exe", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(n, "larp-znver5.exe", StringComparison.OrdinalIgnoreCase))
                return false;
            try
            {
                string bin = Path.GetDirectoryName(Path.GetFullPath(runnerPath));
                string parent = Path.GetDirectoryName(bin);
                if (string.Equals(Path.GetFileName(parent), "garuda_engine", StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            catch { }
            return true;
        }

        static bool CopyIfNewer(string srcFile, string dstFile, bool preserveExistingConfig)
        {
            string fileName = Path.GetFileName(dstFile);
            bool destinationExists = File.Exists(dstFile);
            if (!destinationExists && fileName.EndsWith(".asi", StringComparison.OrdinalIgnoreCase)
                && File.Exists(dstFile + ".disabled")) return false;
            if (preserveExistingConfig && destinationExists)
            {
                if (string.Equals(fileName, "vi_radio.toml", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(fileName, "ytm_radio.toml", StringComparison.OrdinalIgnoreCase)
                    || fileName.EndsWith(".ini", StringComparison.OrdinalIgnoreCase)
                    || fileName.EndsWith(".toml", StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            string parent = Path.GetDirectoryName(dstFile);
            if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
            bool needCopy = !destinationExists;
            if (!needCopy)
            {
                var si = new FileInfo(srcFile);
                var di = new FileInfo(dstFile);
                if (si.Length != di.Length || si.LastWriteTimeUtc > di.LastWriteTimeUtc)
                    needCopy = true;
            }
            if (needCopy)
            {
                File.Copy(srcFile, dstFile, true);
                return true;
            }
            return false;
        }

        static bool IsSkippedCrossEngineFile(string relPath)
        {
            string norm = relPath.Replace('/', '\\');
            string fn = Path.GetFileName(norm);
            if (fn.EndsWith(".log", StringComparison.OrdinalIgnoreCase)
                || fn.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase)
                || fn.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
                return true;
            // Never cross-copy engine-specific loaders or legacy AMER weather fix (avoids double-loading VISE)
            if (string.Equals(fn, "vise_loader.dll", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fn, "xinput1_4.dll", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fn, "vise_core.dll", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fn, "vise.ini", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fn, "vise-bundle.json", StringComparison.OrdinalIgnoreCase)
                || string.Equals(fn, "garuda_weather_fix.dll", StringComparison.OrdinalIgnoreCase))
                return true;
            return false;
        }

        /// <summary>
        /// Synchronizes bundled music apps and user mods between Garuda Engine (`garuda_engine\bin\mods\`)
        /// and LARP More Better (`larp_engine\bin\mods\`) whenever switching engines or launching.
        /// Preserves user configs (`.toml`/`.ini`) and skips conflicting VISE loader binaries.
        /// </summary>
        public static int SyncModsAcrossEngines(LauncherConfig cfg)
        {
            if (cfg == null || cfg.ModsDisabled) return 0;
            // Isolated profile homes (e.g. GarudaMandy via GARUDA_LAUNCHER_HOME / --home) keep their own mods cleanly isolated.
            if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GARUDA_LAUNCHER_HOME")))
            {
                CoreServices.ApplyMusicAppState(cfg);
                return 0;
            }
            int copied = 0;
            try
            {
                CoreServices.ApplyMusicAppState(cfg);
                bool toLarp = IsLarpEngine(cfg.RunnerPath);
                string garudaRunner = FindPerformanceRunner();
                string garudaMods = (!string.IsNullOrEmpty(garudaRunner) && File.Exists(garudaRunner))
                    ? Path.Combine(Path.GetDirectoryName(Path.GetFullPath(garudaRunner)), "mods")
                    : null;
                string larpRunner = toLarp ? cfg.RunnerPath : FindLarpRunner(cfg.LarpRunnerPath);
                string larpMods = (!string.IsNullOrEmpty(larpRunner) && File.Exists(larpRunner))
                    ? Path.Combine(Path.GetDirectoryName(Path.GetFullPath(larpRunner)), "mods")
                    : null;

                if (toLarp && !string.IsNullOrEmpty(larpMods))
                {
                    Directory.CreateDirectory(larpMods);
                    // 1. Sync selected bundled music app into <larp-bin>\mods\
                    if (cfg.MusicApp != "off")
                    {
                        string root = CoreServices.BundledMusicRoot(cfg);
                        if (!string.IsNullOrEmpty(root))
                        {
                            string sub = "combined";
                            if (cfg.MusicApp == "spotify") sub = "spotify";
                            else if (cfg.MusicApp == "apple") sub = "apple";
                            else if (cfg.MusicApp == "ytmusic") sub = "ytmusic";
                            string src = Path.Combine(root, sub);
                            if (Directory.Exists(src))
                            {
                                string[] allFiles = Directory.GetFiles(src, "*", SearchOption.AllDirectories);
                                for (int i = 0; i < allFiles.Length; i++)
                                {
                                    string f = allFiles[i];
                                    string rel = f.Substring(src.Length).TrimStart('\\', '/');
                                    string target = Path.Combine(larpMods, rel);
                                    if (CopyIfNewer(f, target, true)) copied++;
                                }
                            }
                        }
                    }
                    else
                    {
                        // Music off: disable hub/tile scripts in LARP without removing user mods
                        foreach (string s in new[] { "music_hub.luau", "apple_music_tile.luau" })
                        {
                            string p = Path.Combine(Path.Combine(larpMods, "scripts"), s);
                            try { if (File.Exists(p)) File.Delete(p); } catch { }
                        }
                    }

                    // 2. Sync user custom mods & custom VISE scripts from Garuda -> LARP More Better
                    if (!string.IsNullOrEmpty(garudaMods) && Directory.Exists(garudaMods)
                        && !string.Equals(Path.GetFullPath(garudaMods), Path.GetFullPath(larpMods), StringComparison.OrdinalIgnoreCase))
                    {
                        string[] gFiles = Directory.GetFiles(garudaMods, "*", SearchOption.AllDirectories);
                        for (int i = 0; i < gFiles.Length; i++)
                        {
                            string f = gFiles[i];
                            string rel = f.Substring(garudaMods.Length).TrimStart('\\', '/');
                            if (IsSkippedCrossEngineFile(rel)) continue;
                            // Map Garuda's VISE\scripts\*.luau and VISE\plugins\* into LARP's mods\scripts\* and mods\plugins\*
                            string targetRel = rel;
                            if (rel.StartsWith(@"VISE\", StringComparison.OrdinalIgnoreCase))
                            {
                                string inner = rel.Substring(5);
                                if (inner.StartsWith(@"scripts\", StringComparison.OrdinalIgnoreCase)
                                    || inner.StartsWith(@"plugins\", StringComparison.OrdinalIgnoreCase))
                                    targetRel = inner;
                                else
                                    continue; // skip VISE\vise_core.dll, VISE\vise.ini, VISE\vise.log, etc.
                            }
                            string target = Path.Combine(larpMods, targetRel);
                            if (CopyIfNewer(f, target, true)) copied++;
                        }
                    }
                }
                else if (!toLarp && !string.IsNullOrEmpty(garudaMods) && !string.IsNullOrEmpty(larpMods)
                    && Directory.Exists(larpMods)
                    && !string.Equals(Path.GetFullPath(garudaMods), Path.GetFullPath(larpMods), StringComparison.OrdinalIgnoreCase))
                {
                    // Switching back to Garuda: bring over any custom user .asi / folders / custom scripts added in LARP
                    Directory.CreateDirectory(garudaMods);
                    string[] lFiles = Directory.GetFiles(larpMods, "*", SearchOption.AllDirectories);
                    for (int i = 0; i < lFiles.Length; i++)
                    {
                        string f = lFiles[i];
                        string rel = f.Substring(larpMods.Length).TrimStart('\\', '/');
                        if (IsSkippedCrossEngineFile(rel)) continue;
                        // Skip bundled music runtime subdirs already managed by BundledMusicFolder (keep user configs/scripts)
                        if (rel.StartsWith(@"licenses\", StringComparison.OrdinalIgnoreCase)
                            || rel.StartsWith(@"phone-display\", StringComparison.OrdinalIgnoreCase)
                            || rel.StartsWith(@"profiles\", StringComparison.OrdinalIgnoreCase))
                            continue;
                        string targetRel = rel;
                        if (rel.StartsWith(@"scripts\", StringComparison.OrdinalIgnoreCase))
                        {
                            string fn = Path.GetFileName(rel);
                            // Don't clobber Garuda's VISE\scripts\ with older music scripts; sync custom user Luau scripts cleanly
                            if (Directory.Exists(Path.Combine(garudaMods, "VISE")))
                                targetRel = Path.Combine("VISE", rel);
                            else if (string.Equals(fn, "spotify_phone.luau", StringComparison.OrdinalIgnoreCase)
                                || string.Equals(fn, "youtube_music_phone.luau", StringComparison.OrdinalIgnoreCase))
                                continue;
                        }
                        else if (rel.StartsWith(@"plugins\", StringComparison.OrdinalIgnoreCase))
                        {
                            if (Directory.Exists(Path.Combine(garudaMods, "VISE")))
                                targetRel = Path.Combine("VISE", rel);
                        }
                        string target = Path.Combine(garudaMods, targetRel);
                        if (CopyIfNewer(f, target, true)) copied++;
                    }
                }
                CoreServices.ApplyMusicAppState(cfg);
            }
            catch { }
            return copied;
        }

        public static void SyncModsForLarp(LauncherConfig cfg)
        {
            SyncModsAcrossEngines(cfg);
        }

        public static string EngineDisplayName(string runnerPath)
        {
            if (IsLarpEngine(runnerPath)) return "LARP More Better";
            if (IsVodka(runnerPath)) return "VODKA";
            return "Garuda";
        }

        public static string FindLarpRunner(string savedLarpPath = null)
        {
            var c = new List<string>();
            if (!string.IsNullOrWhiteSpace(savedLarpPath)) c.Add(savedLarpPath.Trim().Trim('"'));
            string env = Environment.GetEnvironmentVariable("GARUDA_LARP_EXE");
            if (!string.IsNullOrWhiteSpace(env)) c.Add(env.Trim().Trim('"'));
            c.Add(Path.Combine(Paths.RepoRoot, @"larp_engine\bin\larp.exe"));
            c.Add(Path.Combine(Paths.GarudaAppData, @"larp_engine\bin\larp.exe"));
#if !GARUDA_RELEASE
            c.Add(@"F:\project_six\larp_engine\bin\larp.exe");
            c.Add(@"F:\larp-1.2.3\larp.exe");
#endif
            foreach (string x in c)
            {
                try { if (!string.IsNullOrEmpty(x) && File.Exists(x)) return Path.GetFullPath(x); }
                catch { }
            }
            return null;
        }

        public const string LarpReleasesUrl = "https://github.com/larp-more-better/larp-more-better/releases";
        public const string LarpDropinUrl = "https://github.com/larp-more-better/larp-more-better/releases/download/v0.7.0-hotfix2/LarpMoreBetter-0.7.0-hotfix2.zip";
        public const string LarpDropinSha256 = "638ac18dbe1ba19c53056d9bcbacc9d9d18ed2eaae5a019012f87653bd8660b0";

        public static string DownloadAndInstallLarp(string garudaRunner, Action<string> onProgress, out string error)
        {
            error = "";
            string baseDir = Path.Combine(Paths.RepoRoot, "larp_engine");
            try
            {
                Directory.CreateDirectory(baseDir);
                string probe = Path.Combine(baseDir, ".write-probe");
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
            }
            catch
            {
                baseDir = Path.Combine(Paths.GarudaAppData, "larp_engine");
                Directory.CreateDirectory(baseDir);
            }
            string binDir = Path.Combine(baseDir, "bin");
            Directory.CreateDirectory(binDir);
            string tmpZip = Path.Combine(Path.GetTempPath(), "garuda-lmb-" + Guid.NewGuid().ToString("N") + ".zip");
            string tmpEx = Path.Combine(Path.GetTempPath(), "garuda-lmb-ex-" + Guid.NewGuid().ToString("N"));
            try
            {
                System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.Tls12;
                if (onProgress != null) onProgress("0%");
                var req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(LarpDropinUrl);
                req.UserAgent = "GarudaLauncher/" + Updater.Version;
                req.Timeout = 30000;
                using (var resp = (System.Net.HttpWebResponse)req.GetResponse())
                using (var src = resp.GetResponseStream())
                using (var dst = File.Create(tmpZip))
                {
                    long total = resp.ContentLength;
                    byte[] buf = new byte[65536];
                    long done = 0;
                    int n;
                    int lastPct = -1;
                    while ((n = src.Read(buf, 0, buf.Length)) > 0)
                    {
                        dst.Write(buf, 0, n);
                        done += n;
                        if (total > 0)
                        {
                            int pct = (int)((done * 100L) / total);
                            if (pct != lastPct)
                            {
                                lastPct = pct;
                                if (onProgress != null) onProgress(pct.ToString(CultureInfo.InvariantCulture) + "%");
                            }
                        }
                    }
                }
                if (onProgress != null) onProgress("SHA-256...");
                string gotHash;
                using (var sha = System.Security.Cryptography.SHA256.Create())
                using (var fs = File.OpenRead(tmpZip))
                    gotHash = BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
                if (!string.Equals(gotHash, LarpDropinSha256, StringComparison.OrdinalIgnoreCase))
                {
                    error = "SHA-256 mismatch (" + gotHash + ")";
                    return null;
                }
                if (onProgress != null) onProgress("Extracting...");
                System.IO.Compression.ZipFile.ExtractToDirectory(tmpZip, tmpEx);
                // Full archive extracts bin/* (including streamline, dlss, fsr, presets, D3D12) and root files (shader_tune_table.json, etc.)
                string extractRoot = tmpEx;
                string[] topDirs = Directory.GetDirectories(tmpEx);
                if (topDirs.Length == 1 && !Directory.Exists(Path.Combine(tmpEx, "bin")) && Directory.Exists(Path.Combine(topDirs[0], "bin")))
                    extractRoot = topDirs[0];
                foreach (string f in Directory.GetFiles(extractRoot, "*", SearchOption.AllDirectories))
                {
                    string rel = f.Substring(extractRoot.Length).TrimStart('\\', '/');
                    // Preserve user saves/data/mods if upgrading in place
                    if (rel.StartsWith(@"data\", StringComparison.OrdinalIgnoreCase)) continue;
                    string dst = Path.Combine(baseDir, rel);
                    string pdir = Path.GetDirectoryName(dst);
                    if (!string.IsNullOrEmpty(pdir)) Directory.CreateDirectory(pdir);
                    File.Copy(f, dst, true);
                }

                // Copy shared D3D12 Agility SDK, SDL3, and VC++ runtime DLLs beside larp.exe if available from garuda_engine\bin
                try
                {
                    string gBin = (!string.IsNullOrEmpty(garudaRunner) && File.Exists(garudaRunner))
                        ? Path.GetDirectoryName(Path.GetFullPath(garudaRunner))
                        : Path.Combine(Paths.RepoRoot, @"garuda_engine\bin");
                    if (Directory.Exists(gBin))
                    {
                        foreach (string dll in new[] { "SDL3.dll", "msvcp140.dll", "vcruntime140.dll", "vcruntime140_1.dll" })
                        {
                            string s = Path.Combine(gBin, dll);
                            string d = Path.Combine(binDir, dll);
                            if (File.Exists(s) && !File.Exists(d)) File.Copy(s, d, false);
                        }
                        string sD3d = Path.Combine(gBin, @"D3D12\D3D12Core.dll");
                        if (File.Exists(sD3d))
                        {
                            string dD3dDir = Path.Combine(binDir, "D3D12");
                            Directory.CreateDirectory(dD3dDir);
                            string dD3d = Path.Combine(dD3dDir, "D3D12Core.dll");
                            if (!File.Exists(dD3d)) File.Copy(sD3d, dD3d, false);
                        }
                    }
                }
                catch { }

                string exePath = Path.Combine(binDir, "larp.exe");
                if (!File.Exists(exePath)) { error = "larp.exe not found in archive"; return null; }
                return exePath;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return null;
            }
            finally
            {
                try { if (File.Exists(tmpZip)) File.Delete(tmpZip); } catch { }
                try { if (Directory.Exists(tmpEx)) Directory.Delete(tmpEx, true); } catch { }
            }
        }

        /// <summary>Auto-detects the shader cache directory for a LARP More Better installation, checking beside the runner and %LOCALAPPDATA%\larp\cache.</summary>
        public static string AutoDetectLarpCacheDir(string larpRunner)
        {
            var candidates = new List<string>();
            if (!string.IsNullOrEmpty(larpRunner))
            {
                try
                {
                    string binDir = Path.GetDirectoryName(Path.GetFullPath(larpRunner));
                    string rootDir = Path.GetDirectoryName(binDir);
                    if (string.Equals(Path.GetFileName(binDir), "bin", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(rootDir))
                        candidates.Add(Path.Combine(rootDir, "cache"));
                    candidates.Add(Path.Combine(binDir, "cache"));
                }
                catch { }
            }
            string localLarp = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"larp\cache");
            candidates.Add(localLarp);
            // Prefer the first candidate that already contains compiled shaders or LARP pipeline catalogs/packfiles!
            foreach (string c in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    if (Directory.Exists(Path.Combine(c, "shaders")) || Directory.Exists(Path.Combine(c, "pipelines")))
                        return c;
                }
                catch { }
            }
            return candidates.Count > 0 ? candidates[0] : localLarp;
        }

        /// <summary>A LARP-contract engine: AMER's larp.exe, LARP More Better, VODKA's vodka.exe, or Garuda's garuda.exe.</summary>
        public static bool IsAmer(string runnerPath)
        {
            if (string.IsNullOrEmpty(runnerPath)) return false;
            string n = Path.GetFileName(runnerPath);
            if (string.Equals(n, "larp.exe", StringComparison.OrdinalIgnoreCase)
                || string.Equals(n, "larp-znver5.exe", StringComparison.OrdinalIgnoreCase)
                || string.Equals(n, "vodka.exe", StringComparison.OrdinalIgnoreCase)) return true;
            // garuda.exe is the LARP engine only as Garuda's own build (garuda_engine\bin, or its version info says so):
            // the old, retired engine of that name is not.
            return string.Equals(n, "garuda.exe", StringComparison.OrdinalIgnoreCase) && IsGarudaBuild(runnerPath);
        }

        /// <summary>Garuda's build of the LARP engine (garuda.exe): it sits in garuda_engine\bin or names itself "Garuda | hmei7.id" (older builds: "Garuda | Lam Dev").</summary>
        public static bool IsGarudaBuild(string runnerPath)
        {
            try
            {
                string bin = Path.GetDirectoryName(Path.GetFullPath(runnerPath));
                if (string.Equals(Path.GetFileName(bin), "bin", StringComparison.OrdinalIgnoreCase)
                    && string.Equals(Path.GetFileName(Path.GetDirectoryName(bin)), "garuda_engine", StringComparison.OrdinalIgnoreCase)) return true;
                if (!File.Exists(runnerPath)) return false;
                var vi = System.Diagnostics.FileVersionInfo.GetVersionInfo(runnerPath);
                return IsGarudaProduct(vi.ProductName);
            }
            catch { return false; }
        }

        /// <summary>The engine reads its keyboard and mouse from bindings.ini beside it (VODKA's input): vodka.exe, and
        /// Garuda's build from version 2 on (built on VODKA v0.7.5; version 1 was AMER-based and reads LARP_CONTROLS_INI).</summary>
        public static bool ReadsBindingsIni(string runnerPath)
        {
            if (IsVodka(runnerPath)) return true;
            try
            {
                if (string.IsNullOrEmpty(runnerPath) || !File.Exists(runnerPath)) return false;
                var vi = System.Diagnostics.FileVersionInfo.GetVersionInfo(runnerPath);
                return IsGarudaProduct(vi.ProductName) && vi.FileMajorPart >= 2;
            }
            catch { return false; }
        }

        /// <summary>An engine with VODKA's XeSS (upscaler and frame generation): vodka.exe, or garuda.exe 2.x
        /// (Garuda 2 is built on VODKA v0.7.5).</summary>
        public static bool HasXess(string runnerPath)
        {
            if (IsVodka(runnerPath)) return true;
            try
            {
                if (string.IsNullOrEmpty(runnerPath) || !File.Exists(runnerPath)) return false;
                var vi = System.Diagnostics.FileVersionInfo.GetVersionInfo(runnerPath);
                return IsGarudaProduct(vi.ProductName) && vi.FileMajorPart >= 2;
            }
            catch { return false; }
        }

        /// <summary>VODKA's engine (vodka.exe): it has the weather fix, Ray Reconstruction, XeSS and the INT8 path built in.</summary>
        public static bool IsVodka(string runnerPath)
        {
            return !string.IsNullOrEmpty(runnerPath)
                && string.Equals(Path.GetFileName(runnerPath), "vodka.exe", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>The cache beside the engine's install: garuda_engine\cache for garuda_engine\bin\larp.exe,
        /// vodka_engine\cache for vodka_engine\v0.7.1\vodka.exe (each engine keeps its own warmed cache).</summary>
        public static string CacheDir(string runner = null)
        {
            if (string.IsNullOrEmpty(runner) || !File.Exists(runner)) runner = FindRunner(null);
            if (runner != null)
            {
                if (IsLarpEngine(runner)) return AutoDetectLarpCacheDir(runner);
                return Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(runner)), "cache");
            }
            return Path.Combine(Paths.GarudaAppData, "garuda_engine_cache");
        }

        public static string ControlsIniPath { get { return Path.Combine(Paths.GarudaAppData, "amer-controls.ini"); } }

        // ---- command line -------------------------------------------------------------------

        public static List<string> BuildArgs(LauncherConfig cfg)
        {
            cfg.NormalizeState();
            var a = new List<string>();
            a.Add("run");
            a.Add(Path.Combine(cfg.GameDir ?? "", "game_scarlett_master.exe"));
            a.Add("--console");
            a.Add(cfg.Console == "series-x" ? "series-x" : "series-s");
            a.Add("--execute");
            return a;
        }

        // ---- resolution / upscaler mapping ----------------------------------------------------

        // Output size, and the render scale as AMER's upscaler_scale ("off" = native, no upscaler).
        public static void ResolveResolution(LauncherConfig cfg, out string output, out string scale)
        {
            string rm = cfg.ResMode ?? "";
            output = "1920x1080";
            scale = "off";
            if (rm == "ss_720_nat") { output = "1280x720"; return; }
            if (rm == "sx_1440") output = "2560x1440";
            else if (rm == "sx_4k") output = "3840x2160";
            else if (rm == "sx_1080_1440") { output = "2560x1440"; scale = "0.75"; return; }  // 1080p rendered, shown at 1440p

            if (rm.EndsWith("_1080_nat")) { scale = "off"; return; }
            if (rm.EndsWith("_1080_dlaa")) { scale = "1.00"; return; }
            if (rm.EndsWith("_720_dlss")) { scale = "0.667"; return; }
            if (rm.EndsWith("_626_dlss")) { scale = "0.58"; return; }
            if (rm.EndsWith("_540_dlss")) { scale = "0.50"; return; }
            if (rm.EndsWith("_360_dlss")) { scale = "0.333"; return; }
            // 1440p / 4K / 1080->1440: the DLSS mode picks the scale.
            switch (cfg.DlssMode)
            {
                case "dlaa": scale = "1.00"; break;
                case "quality": scale = "0.667"; break;
                case "balanced": scale = "0.58"; break;
                case "performance": scale = "0.50"; break;
                case "ultraperformance": scale = "0.333"; break;
                default: scale = (rm == "sx_1080_1440") ? "0.75" : "off"; break;
            }
        }

        /// <summary>The frame generator the launcher picks for `fg` (2-6): DLSS-G needs RTX 40+, RTX 20/30 and AMD get
        /// FSR's (one frame), above 2x NVIDIA gets MVFG. With FG off it is the one F10 would use if FG went on there.</summary>
        public static string FgGenerator(LauncherConfig cfg, int fg)
        {
            if (fg < 2) fg = 2;
            bool nv = IsNvidia();
            string t = cfg.FgType ?? "auto";
            // Above 2x: AMER's own MVFG; the VODKA-based engines (garuda.exe 2.x, vodka.exe) have no "mvfg" word, their
            // multi-frame path is DLSS-G itself.
            string multi = HasXess(cfg.RunnerPath) ? "dlss" : "mvfg";
            if (t == "dlss") return fg == 2 ? ((IsNvidiaAdaOrNewer() || DlssgOnRtx30(cfg)) ? "dlss" : "fsr") : multi;
            if (t == "xess" && HasXess(cfg.RunnerPath) && XessFgInstalled()) return "xess";
            if (t == "fsr" || t == "fsr4" || t == "xess") return "fsr";
            return nv ? (fg == 2 ? (IsNvidiaAdaOrNewer() ? "dlss" : "fsr") : multi) : "fsr";
        }

        /// <summary>[picture] key -> the environment variable that would fix it.</summary>
        public static readonly KeyValuePair<string, string>[] PictureEnv = new[]
        {
            new KeyValuePair<string, string>("frame_rate", "LARP_FRAME_RATE"),
            new KeyValuePair<string, string>("upscaler", "LARP_UPSCALER"),
            new KeyValuePair<string, string>("upscaler_mode", "LARP_UPSCALER_SCALE"),
            new KeyValuePair<string, string>("upscaler_sharpening", "LARP_SHARPENING"),
            new KeyValuePair<string, string>("frame_generation", "LARP_FRAME_GENERATION"),
            new KeyValuePair<string, string>("frame_generator", "LARP_FRAME_GENERATOR"),
            new KeyValuePair<string, string>("reflex", "LARP_REFLEX"),
            new KeyValuePair<string, string>("texture_detail", "LARP_TEXTURE_DETAIL"),
        };

        /// <summary>The launcher's picture settings in [picture]'s words (the engine's F10 choices). Only for the
        /// engine runners; a setting with no word there is left out (it stays in the environment).</summary>
        public static Dictionary<string, string> PictureValues(LauncherConfig cfg)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (cfg == null || !IsAmer(cfg.RunnerPath)) return d;
            string output, scale;
            ResolveResolution(cfg, out output, out scale);
            int fg = 0;
            int.TryParse(cfg.FgMode ?? "0", NumberStyles.Integer, CultureInfo.InvariantCulture, out fg);
            if (fg >= 2 && scale == "off") scale = "1.00";

            if (cfg.FpsCap == "20" || cfg.FpsCap == "30" || cfg.FpsCap == "40" || cfg.FpsCap == "60") d["frame_rate"] = cfg.FpsCap;
            // 120 and Uncapped (240) have no [picture] word: clear an older cap there ("default"), so that reading it
            // back (LoadPicture) cannot turn the launcher's choice into that old 30; LARP_FRAME_RATE carries the cap.
            else if (cfg.FpsCap == "120" || cfg.FpsCap == "1000") d["frame_rate"] = "default";
            string up = scale == "off" ? "off" : UpscalerName(cfg);
            if (up == "off" || up == "dlss" || up == "fsr")
            {
                d["upscaler"] = up;
                string mode = ScaleToMode(scale);
                if (up == "off") d["upscaler_mode"] = "quality";   // what F10 starts from if the upscaler goes on there
                else if (mode != null) d["upscaler_mode"] = mode;
                else d.Remove("upscaler");                          // 0.75 (1080p shown at 1440p): both stay in the environment
            }
            d["upscaler_sharpening"] = "off";
            d["frame_generation"] = fg >= 2 ? fg.ToString(CultureInfo.InvariantCulture) + "x" : "off";
            string gen = FgGenerator(cfg, fg);
            // XeSS FG is a [picture] word too: written, so an older "fsr"/"dlss" there cannot come back as the choice.
            if (gen == "dlss" || gen == "fsr" || gen == "mvfg" || gen == "xess") d["frame_generator"] = gen;
            d["reflex"] = (fg >= 2 && IsNvidia()) ? "on" : "off";
            if (cfg.Ps5Pro && cfg.Console == "series-x" && IsNvidia()) d["reflex"] = "boost";   // VODKA's PS5 Pro profile
            d["texture_detail"] = cfg.AmerTextureDetail == "1" ? "1 level down" : (cfg.AmerTextureDetail == "2" ? "2 levels down" : "full");
            return d;
        }

        static string ScaleToMode(string scale)
        {
            switch (scale)
            {
                case "1.00": return "native";
                case "0.77": return "ultra quality";
                case "0.667": return "quality";
                case "0.58": return "balanced";
                case "0.50": return "performance";
                case "0.333": return "ultra performance";
                default: return null;
            }
        }

        static bool XessInstalled() { return File.Exists(Path.Combine(Paths.IntelXeSSDir, "libxess.dll")); }
        static bool XessFgInstalled() { return File.Exists(Path.Combine(Paths.IntelXeSSDir, "libxess_fg.dll")); }

        /// <summary>An NVIDIA card older than RTX 40 (no official DLSS-G).</summary>
        public static bool IsPreAdaNvidia() { return IsNvidia() && !IsNvidiaAdaOrNewer(); }

        /// <summary>The DLSS INT8 package (dlssg_sm86) and Streamline's DLSS-G plugin are both installed.</summary>
        static bool Int8FgInstalled(string runnerPath)
        {
            return File.Exists(Path.Combine(Paths.GetDlssInt8Dir(runnerPath), "dlssg_sm86.dll"))
                && File.Exists(Path.Combine(Paths.NvidiaSdkBinDir, "sl.dlss_g.dll"))
                && File.Exists(Path.Combine(Paths.NvidiaSdkBinDir, "nvngx_dlssg.dll"));
        }

        /// <summary>Real DLSS Frame Generation (2x) on RTX 20/30 through the INT8 package's sm86 path: Garuda 2 /
        /// vodka.exe on a pre-Ada NVIDIA card with the package installed. Only when the user picks DLSS-G.</summary>
        public static bool DlssgOnRtx30(LauncherConfig cfg)
        {
            return cfg != null && HasXess(cfg.RunnerPath) && IsNvidia() && !IsNvidiaAdaOrNewer() && Int8FgInstalled(cfg.RunnerPath);
        }

        static string UpscalerName(LauncherConfig cfg)
        {
            // AMER has DLSS, FSR (FSR 4 on AMD cards that have it, else 3.1) and DittoSR; VODKA adds XeSS.
            if (cfg.Upscaler == "xess" && HasXess(cfg.RunnerPath) && XessInstalled()) return "xess";
            if (cfg.Upscaler == "fsr" || cfg.Upscaler == "xess") return "fsr";
            return "dlss";
        }

        /// <summary>The launcher's INT8 choice in VODKA's words (LARP_DLSS_INT8), or null for off.</summary>
        static string VodkaInt8(string mode)
        {
            switch (mode ?? "off")
            {
                case "auto-precision": return "auto-precision";
                case "auto-performance": return "auto-performance";
                case "m-int8": return "preset-m-precision";
                case "m-perf": return "preset-m-performance";
                case "l-int8": return "preset-l-precision";
                case "l-perf": return "preset-l-performance";
                default: return null;
            }
        }

        static bool IsNvidiaAdaOrNewer()
        {
            foreach (string n in GpuNames())
            {
                // Only NVIDIA adapters count (a virtual "Display Adapter" must not match "ADA"): RTX 40xx/50xx/60xx,
                // RTX PRO / RTX xxxx Ada workstation cards. DLSS frame generation needs Ada (RTX 40) or newer.
                string u = n.ToUpperInvariant();
                if (!u.Contains("NVIDIA")) continue;
                if (Regex.IsMatch(u, @"RTX\s*(40|50|60)\d\d\b") || u.Contains("RTX PRO") || Regex.IsMatch(u, @"\bADA\b")) return true;
            }
            return false;
        }

        internal static bool IsNvidia()
        {
            foreach (string n in GpuNames()) if (n.ToUpperInvariant().Contains("NVIDIA")) return true;
            return false;
        }

        static List<string> _gpuNames;
        static List<string> GpuNames()
        {
            if (_gpuNames != null) return _gpuNames;
            var list = new List<string>();
            try
            {
                using (var cls = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}"))
                {
                    if (cls != null)
                    {
                        foreach (string sub in cls.GetSubKeyNames())
                        {
                            try
                            {
                                using (var k = cls.OpenSubKey(sub))
                                {
                                    object d = k == null ? null : k.GetValue("DriverDesc");
                                    if (d != null) list.Add(d.ToString());
                                }
                            }
                            catch { }
                        }
                    }
                }
            }
            catch { }
            _gpuNames = list;
            return list;
        }

        /// <summary>
        /// The weather fix (VODKA's port of sov87/larp-weather-fix, GPL-3.0) is a DLL the engine loads from its
        /// mods folder; it does nothing unless GARUDA_WEATHER_FIX=1. Put in place (or refreshed) when the toggle is on.
        /// </summary>
        public static string EnsureWeatherMod(LauncherConfig cfg)
        {
            try
            {
                if (cfg != null && (IsVodka(cfg.RunnerPath) || HasXess(cfg.RunnerPath)))
                {
                    // VODKA / Garuda 2.x have the weather and rain fixes built in. The old DLL also wakes on
                    // LARP_WEATHER_FIX=1, hooks first and leaves the built-in rain fix with no hook: retire it.
                    string old = Path.Combine(Path.Combine(Path.GetDirectoryName(cfg.RunnerPath), "mods"), "garuda_weather_fix.dll");
                    if (File.Exists(old))
                    {
                        string bak = old + ".disabled";
                        if (File.Exists(bak)) File.Delete(bak);
                        File.Move(old, bak);
                    }
                    return null;
                }
                if (cfg == null || !cfg.WeatherFix || !IsAmer(cfg.RunnerPath)) return null;
                string src = Path.Combine(Path.Combine(Paths.AssetsDir, "mods"), "garuda_weather_fix.dll");
                if (!File.Exists(src)) return "weather fix: " + src + " missing";
                string dir = Path.Combine(Path.GetDirectoryName(cfg.RunnerPath), "mods");
                Directory.CreateDirectory(dir);
                string dst = Path.Combine(dir, "garuda_weather_fix.dll");
                if (!File.Exists(dst) || new FileInfo(dst).Length != new FileInfo(src).Length || !FilesEqual(src, dst))
                    File.Copy(src, dst, true);
                return null;
            }
            catch (Exception ex) { return "weather fix: " + ex.Message; }
        }

        static bool FilesEqual(string a, string b)
        {
            byte[] x = File.ReadAllBytes(a), y = File.ReadAllBytes(b);
            if (x.Length != y.Length) return false;
            for (int i = 0; i < x.Length; i++) if (x[i] != y[i]) return false;
            return true;
        }

        /// <summary>The largest dedicated video memory (MiB) of the NVIDIA/AMD/Intel display adapters, 0 if unknown.</summary>
        /// <summary>The Indonesian subtitle pack beside the performance engine (the quality engine has no translation hook).</summary>
        public static bool SubtitlePackReady(string runner)
        {
            try
            {
                if (!IsAmer(runner) || IsVodka(runner)) return false;
                return File.Exists(Path.Combine(Path.GetDirectoryName(runner), "lang", "id-ID.lpack"));
            }
            catch { return false; }
        }

        public static long GpuVramMb()
        {
            long best = 0;
            try
            {
                using (var cls = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}"))
                {
                    if (cls == null) return 0;
                    foreach (string sub in cls.GetSubKeyNames())
                    {
                        try
                        {
                            using (var k = cls.OpenSubKey(sub))
                            {
                                if (k == null) continue;
                                object v = k.GetValue("HardwareInformation.qwMemorySize");
                                long bytes = 0;
                                if (v is long) bytes = (long)v;
                                else if (v is byte[] && ((byte[])v).Length >= 8) bytes = BitConverter.ToInt64((byte[])v, 0);
                                else if (v is int) bytes = (uint)(int)v;
                                if (bytes / (1024 * 1024) > best) best = bytes / (1024 * 1024);
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
            return best;
        }

        // ---- PS5 Pro console profile and owned add-ons (ported from VODKA v0.8.0, launcher only) --------------

        /// <summary>VODKA v0.8.0's "PS5 Pro" detail overrides (launcher/src/graphics-presets.ts proDetail, adapted there
        /// from recompdev/tequila v0.3.0 and LMB v0.6.3, GPL-3.0). All are title fields of [untested] in settings.ini
        /// that the engine already reads (larp-game settings.rs); written on top of the Series X profile.</summary>
        public static readonly KeyValuePair<string, string>[] Ps5ProDetail = new Dictionary<string, string>
        {
            { "bvh_quality", "ultra" },
            { "rt_directional_shadows", "low" },
            { "rt_lod_light_shadows", "on" },
            { "rt_dynamic_shadows", "on" },
            { "global_illumination_quality", "high" },
            { "reflection_quality", "high" },
            { "mirror_quality", "high" },
            { "directional_shadow_quality", "high" },
            { "local_shadow_quality", "high" },
            { "shadow_soft_shadows", "high" },
            { "directional_screen_space_shadow_quality", "2" },
            { "lighting_quality", "high" },
            { "particle_quality", "high" },
            { "subsurface_scatter_quality", "high" },
            { "tessellation", "high" },
            { "texture_quality", "high" },
            { "volumetrics_quality", "medium" },
            { "water_quality", "high" },
            { "async_compute_enabled", "on" },
            { "damage_models_enabled", "on" },
            { "decal_quality", "high" },
            { "decoration_resolution_shift", "0" },
            { "deepsurface_quality", "high" },
            { "fur_display_quality", "high" },
            { "hair_gpu_memory_budget", "high" },
            { "hair_simulation_quality", "high" },
            { "texture_streaming_quality", "medium" },
            { "ped_max_texture_quality", "high" },
            { "ped_prop_max_texture_quality", "high" },
            { "pom_quality", "high" },
            { "shadow_alpha_shadow_quality", "high" },
            { "shadow_alpha_tinted_shadows", "on" },
            { "shadow_grass_shadows", "high" },
            { "shadow_long_shadows", "on" },
            { "shadow_particle_shadows", "on" },
            { "tree_tessellation_enabled", "off" },
            { "vehicle_max_texture_quality", "ultra" },
            { "vehicle_hd_count", "2" },
            { "volumetrics_lighting_quality", "medium" },
            { "volumetrics_raymarch_resolution_unclamped", "on" },
            { "water_lighting_quality", "high" },
            { "water_simulation_quality", "high" },
            { "water_surface_wave_sim_quality", "high" },
            { "weapon_max_texture_quality", "medium" },
            { "map_msaa", "on" },
            { "vrs_enabled", "on" },
            { "timecycle_quality", "medium" },
        }.ToArray();

        /// <summary>The [untested] values the PS5 Pro profile writes (empty when it is off or the runner is not an engine runner).</summary>
        public static Dictionary<string, string> Ps5ProValues(LauncherConfig cfg)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (cfg == null || !cfg.Ps5Pro || cfg.Console != "series-x" || !IsAmer(cfg.RunnerPath)) return d;
            foreach (var kv in Ps5ProDetail) d[kv.Key] = kv.Value;
            return d;
        }

        /// <summary>DLSS Ray Reconstruction's runtime (nvngx_dlssd.dll) is installed beside Streamline.</summary>
        public static bool RrRuntimeInstalled() { return File.Exists(Path.Combine(Paths.NvidiaSdkBinDir, "nvngx_dlssd.dll")); }

        /// <summary>Store ids of the add-ons the user says they own (LARP_OWNED, VODKA's xstore.rs): only these get a valid
        /// licence; nothing else is granted. Ultimate Edition Upgrade 9PN4LLBR8RCH, Vice City Pack 9PLVSSH8849X.</summary>
        public static string OwnedIds(LauncherConfig cfg)
        {
            var ids = new List<string>();
            if (cfg != null && cfg.OwnUltimateEdition) ids.Add("9PN4LLBR8RCH");
            if (cfg != null && cfg.OwnViceCityPack) ids.Add("9PLVSSH8849X");
            return string.Join(",", ids.ToArray());
        }

        // ---- environment ----------------------------------------------------------------------

        public static Dictionary<string, string> BuildEnv(LauncherConfig cfg, SystemStatus st, bool preload)
        {
            cfg.NormalizeState();
            var e = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string cache = CoreServices.GetCacheDir(cfg);

            bool isLarpExt = IsLarpEngine(cfg.RunnerPath);
            string larpBinDir = isLarpExt ? Path.GetDirectoryName(Path.GetFullPath(cfg.RunnerPath)) : null;
            e["LARP_GAME_DIR"] = cfg.GameDir ?? "";
            e["LARP_CACHE_DIR"] = cache;
            e["LARP_DATA_DIR"] = Paths.DataDir;            // the user's own save and settings.ini
            if (isLarpExt && !string.IsNullOrEmpty(larpBinDir) && Directory.Exists(Path.Combine(larpBinDir, "streamline")))
            {
                // Let LARP More Better use its own bundled Streamline / DLSS / FSR DLLs cleanly.
                e["LARP_STREAMLINE_DIR"] = Path.Combine(larpBinDir, "streamline");
                if (Directory.Exists(Path.Combine(larpBinDir, "dlss")))
                    e["LARP_DLSS_PATH"] = Path.Combine(larpBinDir, "dlss");
            }
            else if (Directory.Exists(Paths.NvidiaSdkBinDir))
            {
                e["LARP_DLSS_PATH"] = Paths.NvidiaSdkBinDir;
            }
            if (HasXess(cfg.RunnerPath) && (XessInstalled() || XessFgInstalled())) e["LARP_XESS_PATH"] = Paths.IntelXeSSDir;
            if (IsVodka(cfg.RunnerPath) || HasXess(cfg.RunnerPath))
            {
                // VODKA-based engines (vodka.exe, Garuda 2): DLSS INT8 (RTX 20/30 Tensor path) and DLSS Ray Reconstruction (XeSS above).
                // Each only when its runtime package is installed, else the engine's defaults.
                string int8 = VodkaInt8(cfg.DlssInt8);
                string int8Dir = Paths.GetDlssInt8Dir(cfg.RunnerPath);
                if (int8 != null && File.Exists(Path.Combine(int8Dir, "dlssg_sm86.dll")))
                {
                    e["LARP_DLSS_INT8"] = int8;
                    e["LARP_DLSS_INT8_DIR"] = int8Dir;
                }
                // PS5 Pro on NVIDIA turns Ray Reconstruction on as VODKA does, but only on 12 GB+ cards: on the
                // 8 GB RTX 3060 it measured -18% FPS (PP_R1 2026-12-19), so there it follows the RR toggle alone.
                bool proRr = cfg.Ps5Pro && cfg.Console == "series-x" && IsNvidia() && GpuVramMb() >= 11776;
                if ((cfg.DlssRr || proRr) && RrRuntimeInstalled())
                {
                    e["LARP_RR"] = "1";
                    // DLSS Super Resolution CNN presets (A..E) should not override Ray Reconstruction's
                    // Transformer/RR2 Preset F (required by nvngx_dlssd.dll & dlssg_sm86 SM86 INT8 RR2).
                    string p = (cfg.DlssPreset ?? "").Trim().ToLowerInvariant();
                    if (p == "f" || p == "j" || p == "k" || p == "l" || p == "m")
                        e["LARP_RR_PRESET"] = p;
                    else
                        e["LARP_RR_PRESET"] = "f";
                }
            }
            if (isLarpExt && !string.IsNullOrEmpty(larpBinDir) && Directory.Exists(Path.Combine(larpBinDir, "fsr")))
                e["LARP_FSR_PATH"] = Path.Combine(larpBinDir, "fsr");
            else if (Directory.Exists(Paths.AmdFidelityFxDir))
                e["LARP_FSR_PATH"] = Paths.AmdFidelityFxDir;
            // Add-ons the user owns on their console account (runtime-only: not part of the pipeline manifest).
            string owned = OwnedIds(cfg);
            if (owned.Length > 0) e["LARP_OWNED"] = owned;

            // AMER launcher's own tuned baseline (AmerLauncher v5.2.4).
            long freeGb = FreeGb(cache);
            int dstorageCap = freeGb >= 18 ? 12 : (freeGb >= 12 ? 4 : (freeGb >= 9 ? 3 : 0));
            int cores = Environment.ProcessorCount;
            e["MIMALLOC_PURGE_DELAY"] = "10";
            e["LARP_DSTORAGE_CACHE_GB"] = dstorageCap.ToString(CultureInfo.InvariantCulture);
            // Garuda 2.2 (VODKA v0.7.7) also keeps large plain-zlib decodes in that store, under a budget of its own
            // (8 GiB by default) that LARP_DSTORAGE_CACHE_GB does not cover: on 2026-12-17 two test runs took F: from
            // 14 to 6 GB free. Keep it small and tied to the free space like the BCPack budget (the user keeps F: at
            // 10 GiB free or more). It is a total: once reached, nothing more is stored; stored entries stay served.
            // Older engines ignore it, and it is not part of the pipeline manifest identity.
            int zlibCapMb = freeGb >= 18 ? 2048 : (freeGb >= 14 ? 1024 : 0);
            e["LARP_DSTORAGE_ZLIB_CAP_MB"] = zlibCapMb.ToString(CultureInfo.InvariantCulture);
            // Streaming workers (read + inflate + BCPack decode). 4 starved fast highway driving on an i7-12700F
            // (2026-12-15 audit: 5 hitches in 16 min during 50-177 MB/s bursts while the game used ~6 of 20 threads).
            // CPUs with 16+ threads get 8 (still under the engine's own 12); smaller ones keep AMER's cores/3 (2-4).
            int dsWorkers = cores >= 16 ? 8 : Math.Max(2, Math.Min(4, cores / 3));
            e["LARP_DSTORAGE_WORKERS"] = dsWorkers.ToString(CultureInfo.InvariantCulture);
            e["LARP_DSTORAGE_STAGING_MB"] = "32";
            e["LARP_KEEP_WORLD_LOAD"] = "1";
            e["LARP_XMA_PRIORITY"] = "1";
            e["LARP_TITLE_WATCHDOG"] = "0";
            e["LARP_SEND_AS_PREPARED"] = "0";
            // ReBAR GPU Upload Heaps (Garuda 2.x / VODKA, LarpCity #5707): writes fed graphics heap & upload buffer
            // objects in-place over CPU-mapped VRAM (D3D12_HEAP_TYPE_GPU_UPLOAD) where supported (Win11 24H2 + ReBAR),
            // falling back automatically to the copy queue on older GPUs/OSes. Measured on RTX 3060 8 GB True 1080p
            // Native SDR moving route: Avg 31.27 -> 34.12-34.73 FPS, Min5s 23.4 -> 31.0 FPS, P95 35.74 -> 31.61 ms,
            // frames >33.33 ms cut to 8/1733 (99.54% >= 30 FPS), 0 visual change, 0 shader recompile.
            if (!isLarpExt && (IsVodka(cfg.RunnerPath) || HasXess(cfg.RunnerPath)))
            {
                e["LARP_HEAP_DIRECT"] = "1";
                e["LARP_OBJECT_DIRECT"] = "1";
            }
            // NVIDIA float fast paths (AMER's own default). Translations are keyed by it: the cache was compiled once for
            // it (2026-12-14, 99,934 pipelines); G14 vs G12b: same visuals, base FPS +0-4%, no stall. Off on other vendors.
            if (IsNvidia()) e["LARP_HOST_FLOAT"] = "1";
            e["LARP_DRIVER_CACHE_QUIET"] = "1";
            e["LARP_ASYNC_RESIDENT"] = "1";
            e["LARP_UI_HALF"] = "0";
            // VRAM: on >=10 GB cards keep the unused-mip cache uncapped (reduces texture re-reads); on <=8 GB cards
            // let the engine's own target-scaled ceiling (~288 MiB on 8 GB) bound kept_mb so dead mips never balloon
            // to 1+ GB and push DXGI usage into the 7.0 GB WDDM paging cliff.
            long vram = GpuVramMb();
            if (vram >= 10000) e["LARP_KEPT_MIPS_MB"] = vram.ToString(CultureInfo.InvariantCulture);
            e["LARP_FORCE_AF"] = "16";
            // Button icons in the game: PlayStation symbols (Cross/Circle/Square/Triangle, L1-R2) by default, whatever pad
            // is used; Xbox, automatic (by the pad found at start) or keyboard key caps on request. Not part of the cache key.
            e["LARP_PROMPTS"] = string.IsNullOrEmpty(cfg.Prompts) ? "playstation" : cfg.Prompts;
            e["LARP_LANGUAGE"] = "en";                       // AMER's overlay has no Indonesian; the launcher stays bilingual
            // Subtitles & game text in Indonesian: the performance engine's runtime translation (lang\id-ID.lpack beside it).
            // The title is then given en-US, the text the translation looks up; English otherwise (nothing set).
            if (cfg.SubtitleLang == "id" && SubtitlePackReady(cfg.RunnerPath)) e["LARP_GAME_LANGUAGE"] = "id";

            // Picture
            string output, scale;
            ResolveResolution(cfg, out output, out scale);
            e["LARP_RESOLUTION"] = output;
            int fg = 0;
            int.TryParse(cfg.FgMode ?? "0", NumberStyles.Integer, CultureInfo.InvariantCulture, out fg);
            if (fg >= 2 && scale == "off") scale = "1.00";  // frame generation needs an upscaler: native-size DLAA/FSR-AA keeps the resolution
            if (scale == "off")
            {
                e["LARP_UPSCALER"] = "off";
            }
            else
            {
                string up = UpscalerName(cfg);
                e["LARP_UPSCALER"] = up;
                e["LARP_UPSCALER_SCALE"] = scale;
                if (up == "dlss" && !string.IsNullOrEmpty(cfg.DlssPreset) && cfg.DlssPreset != "auto" && cfg.DlssPreset != "default")
                    e["LARP_DLSS_PRESET"] = cfg.DlssPreset.ToUpperInvariant();
                else if (up == "dlss" && IsNvidia() && !IsNvidiaAdaOrNewer())
                    e["LARP_DLSS_PRESET"] = "E";   // auto on RTX 20/30: the CNN model (AMER v5.2.2 default); the transformer is heavy on Turing/Ampere
            }
            e["LARP_SHARPENING"] = "0";

            // Frame generation
            e["LARP_FRAME_GENERATION"] = fg >= 2 ? fg.ToString(CultureInfo.InvariantCulture) + "x" : "off";
            bool nv = IsNvidia();
            if (fg >= 2)
            {
                string gen = FgGenerator(cfg, fg);
                e["LARP_FRAME_GENERATOR"] = gen;
                if (gen == "dlss" && fg == 2 && DlssgOnRtx30(cfg))
                {
                    // DLSS-G on RTX 20/30: the INT8 package generates the frame (it replaces the MFG Unlocker).
                    // Its proxy loads only with an INT8 mode; auto-precision keeps the Quality tier's official model.
                    string int8Dir = Paths.GetDlssInt8Dir(cfg.RunnerPath);
                    if (!e.ContainsKey("LARP_DLSS_INT8")) e["LARP_DLSS_INT8"] = "auto-precision";
                    e["LARP_DLSS_INT8_DIR"] = int8Dir;
                    e["LARP_DLSS_INT8_FG"] = "1";
                    e["LARP_STREAMLINE_DIR"] = Paths.NvidiaSdkBinDir;
                }
                e["LARP_PRESENT_QUEUE"] = cfg.SyncPresentFg ? "0" : "1";
                if (!cfg.FgHudless) e["LARP_FG_HUDLESS"] = "0";
                if (fg > 2 || cfg.MfgUnlocker)
                {
                    e["LARP_MFG_UNLOCKER"] = "1";
                    string dll = Path.Combine(Paths.MfgUnlockerDir, "MFGUnlocker.dll");
                    if (File.Exists(dll)) e["LARP_MFG_UNLOCKER_DLL"] = dll;
                }
                e["LARP_REFLEX"] = nv ? ((cfg.Ps5Pro && cfg.Console == "series-x") ? "boost" : "on") : "off";
            }
            else
            {
                e["LARP_PRESENT_QUEUE"] = nv ? "1" : "0";
                e["LARP_REFLEX"] = "off";
            }
            e["LARP_FRAME_RATE"] = cfg.FpsCap == "1000" ? "240" : (cfg.FpsCap ?? "30");

            // Dynamic weather fix (mods\garuda_weather_fix.dll reads this; off = the DLL does nothing)
            bool builtInWeather = IsVodka(cfg.RunnerPath) || HasXess(cfg.RunnerPath);   // Garuda 2.x = VODKA base: weather + rain fixes built in
            if (cfg.WeatherFix) e[builtInWeather ? "LARP_WEATHER_FIX" : "GARUDA_WEATHER_FIX"] = "1";
            // Rain Fix: build 1.0.2.1 lost falling rain in free roam (wet roads, no drops). Runtime-only, F10 can still override.
            if (builtInWeather) e["LARP_RAIN_FIX"] = cfg.RainFix ? "1" : "0";
            // the game's drizzle (0.2) is too thin to see at 720p with an upscaler and FG: a floor while it rains
            if (builtInWeather && cfg.RainFix && cfg.RainStrength != "game")
                e["LARP_RAIN_MIN"] = cfg.RainStrength == "heavy" ? "1.0" : "0.6";
            // Parachute guard: the 1.0.2.1 parachute stage can call through an object it just cleared; the guard recovers
            // only that one fault (other crashes keep the normal diagnostics). Inactive until the fault happens.
            if (builtInWeather && cfg.ParachuteGuard) e["LARP_PARACHUTE_GUARD"] = "1";

            // Whiskey v0.7.0 ports (Garuda 2.3.0): runtime-only switches, so the pipeline manifest and shader cache stay
            if (cfg.SyncAfterGuard) e["LARP_SYNC_AFTER_GUARD"] = "1";
            if (cfg.FgFenceCap) e["LARP_FG_FENCE_CAP"] = "1";
            if (cfg.SdlDirectInput) e["LARP_SDL_DIRECTINPUT"] = "1";
            // Default HUD = Merah Garuda (Ember base with the Garuda red accent and a white logo glyph)
            if (string.IsNullOrEmpty(cfg.OverlayTheme)) e["LARP_OVERLAY_THEME"] = "preset=ember;accent=#D7263D;accent-fg=#FFFFFF";
            else e["LARP_OVERLAY_THEME"] = cfg.OverlayTheme == "whiskey" ? "preset=ember;accent=#C87A2B" : "preset=" + cfg.OverlayTheme;

            // Overlay (F9 panel) from the launcher's FPS overlay choice: 3 = hidden
            if (cfg.FpsOverlayMode == "1" || cfg.FpsOverlayMode == "2" || cfg.FpsOverlayMode == "4") e["LARP_PERF_OVERLAY"] = "mini";
            // Texture detail (full by default; coarser only when chosen)
            if (cfg.AmerTextureDetail == "1" || cfg.AmerTextureDetail == "2") e["LARP_TEXTURE_DETAIL"] = cfg.AmerTextureDetail;
            // Pipelines: "all" makes every known pipeline (and its quad-mask variant) while loading, so none is made
            // from its blob at first draw in play (the hitch source in the stall audit). Longer load, more RAM.
            if (cfg.AmerPipelineMode == "all")
            {
                e["LARP_KEEP_GRAPHICS_PIPELINES"] = "1";
                e["LARP_QUAD_PREWARM"] = "1";
                // Keep the translated shaders in RAM (+~1.1 GB): with them shed after load, a pipeline first asked
                // for in play waited 1.4-4.1 s for its shaders (G8/G9); kept, 0 waits (G11).
                e["LARP_SHED_DXIL"] = "0";
                // Loading: the engine makes those pipelines with at most 8 workers on a 32 GB PC (its RAM-class cap),
                // though its own free-RAM rule (1.5 GiB a worker) allows more. 14 on an i7-12700F / 32 GB: pipelines ready
                // 113.5 -> 97.9 s, world 12 s sooner, RAM floor -1.2 GB, no errors (2026-12-16, LW8a/b vs LW14a/b). In play
                // the engine keeps its usual 8. Garuda 2 (VODKA-based) engines only; other RAM classes keep the engine's own.
                int loadWorkers = (IsVodka(cfg.RunnerPath) || HasXess(cfg.RunnerPath)) ? LoadPipelineWorkers(cores) : 0;
                if (loadWorkers > 8)
                {
                    e["LARP_PIPELINE_WORKERS"] = loadWorkers.ToString(CultureInfo.InvariantCulture);
                    e["LARP_IN_WORLD_PIPELINE_WORKERS"] = "8";
                }
            }

            // Picture settings the engine's F10 menu also has go through [picture] of settings.ini, not the
            // environment: an environment value fixes the option ("LARP_X wins over it") and locks it in F10. The
            // launcher writes them there before each start and reads F10's changes back (TitleSettingsIni), so the
            // two stay in step. A value [picture] has no word for (240 FPS, 1440p's 0.75, XeSS) stays in the environment.
            bool pictureWritten = false;
            try { TitleSettingsIni.SaveFrom(cfg); pictureWritten = true; } catch { }
            if (pictureWritten)
            {
                var pic = PictureValues(cfg);
                foreach (var kv in PictureEnv)
                {
                    string pv;
                    if (!pic.TryGetValue(kv.Key, out pv)) continue;
                    // frame_rate "default" = a cap [picture] has no word for: the environment keeps it.
                    if (kv.Key == "frame_rate" && string.Equals(pv, "default", StringComparison.OrdinalIgnoreCase)) continue;
                    e.Remove(kv.Value);
                }
            }

            // Display
            e["LARP_DISPLAY_MODE"] = cfg.DisplayMode == "borderless" ? "borderless" : "windowed";
            if (cfg.DisplayMode == "borderless") e["LARP_BORDERLESS_EXACT"] = "1";
            if (!cfg.AllowTearing) e["LARP_NO_TEARING"] = "1";

            // Input
            string cm = cfg.ControlsMode ?? "auto";
            if (cm == "keyboard") e["LARP_CONTROLS"] = "mnk";
            else if (cm == "gamepad" || cm == "dualsense") e["LARP_CONTROLS"] = "pad";
            else if (!cfg.MnkEnabled) e["LARP_CONTROLS"] = "pad";
            if (cm == "dualsense") { e["LARP_DUALSENSE"] = "1"; e["LARP_DS_TRIGGERS"] = "1"; e["LARP_DS_HAPTICS"] = "1"; }
            if (cfg.MouseInvertY) e["LARP_MOUSE_INVERT_Y"] = "1";
            string ctl = WriteControlsIni(cfg);
            if (ctl != null) e["LARP_CONTROLS_INI"] = ctl;

            // Mods
            if (cfg.ModsDisabled) e["LARP_NO_MODS"] = "1";

            // Diagnostics that AMER also has
            if (cfg.DiagDredMode != "off") e["LARP_D3D12_DRED"] = "1";

            if (preload)
            {
                e["LARP_PRELOAD"] = "1";
                e["LARP_CORES"] = "free";
                long ramGb = TotalRamGb();
                int cap = ramGb >= 32 ? cores : (ramGb > 16 ? 16 : (ramGb > 12 ? 8 : 4));
                e["LARP_PRELOAD_THREADS"] = Math.Max(2, Math.Min(cap, cores)).ToString(CultureInfo.InvariantCulture);
            }

            // Advanced: the launcher's extra overrides, AMER keys only (GARUDA_* keys mean nothing to larp.exe).
            foreach (var kv in CoreServices.ParseExtraOverrides(cfg.ExtraOverrides))   // same ';' / ',' rules as the Advanced tab
            {
                if (kv.Key.StartsWith("LARP_", StringComparison.OrdinalIgnoreCase)
                    || kv.Key.StartsWith("VODKA_", StringComparison.OrdinalIgnoreCase)
                    || kv.Key.StartsWith("MIMALLOC_", StringComparison.OrdinalIgnoreCase))
                    e[kv.Key] = kv.Value;
            }
            if (!preload)
            {
                if (!isLarpExt && !e.ContainsKey("LARP_MODS_DIR"))
                {
                    string music = CoreServices.BundledMusicFolder(cfg);
                    if (music != null)
                        e["LARP_MODS_DIR"] = music;
                }
                foreach (var mkv in CoreServices.BundledMusicEnv(cfg))
                    e[mkv.Key] = mkv.Value;
            }
            return e;
        }

        static long FreeGb(string dir)
        {
            try
            {
                string existing = Path.GetFullPath(dir);
                while (!Directory.Exists(existing))
                {
                    existing = Path.GetDirectoryName(existing);
                    if (string.IsNullOrEmpty(existing)) return 0;
                }

                // Query the cache directory so a junction uses its target volume's budget.
                string directory = existing.TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
                ulong available;
                return GetDiskFreeSpaceEx(directory, out available, IntPtr.Zero, IntPtr.Zero)
                    ? (long)(available >> 30) : 0;
            }
            catch { return 0; }
        }

        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
        static extern bool GetDiskFreeSpaceEx(string directory, out ulong available, IntPtr total, IntPtr free);

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        class MemStatus
        {
            public uint dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(MemStatus));
            public uint dwMemoryLoad;
            public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
        }
        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GlobalMemoryStatusEx([System.Runtime.InteropServices.In, System.Runtime.InteropServices.Out] MemStatus m);

        /// <summary>"all" (every pipeline made at load) with 30 GB of RAM or more, else "drawn".</summary>
        public static string DefaultPipelineMode()
        {
            return TotalRamGb() >= 30 ? "all" : "drawn";
        }

        static long TotalRamGb()
        {
            try { var m = new MemStatus(); if (GlobalMemoryStatusEx(m)) return (long)(m.ullTotalPhys >> 30); } catch { }
            return 16;
        }

        /// <summary>Pipeline workers while the world loads: one per 1.5 GiB of free RAM now (the engine's own rule),
        /// at most 14; 0 (the engine's default) below 16 threads or outside the 28-32 GB class it caps at 8.</summary>
        static int LoadPipelineWorkers(int cores)
        {
            if (cores < 16) return 0;
            try
            {
                var m = new MemStatus();
                if (!GlobalMemoryStatusEx(m)) return 0;
                long totalGb = (long)(m.ullTotalPhys >> 30);
                if (totalGb < 28 || totalGb > 32) return 0;
                long perWorker = 3L << 29;   // 1.5 GiB, the engine's PHYS_PER_WORKER
                return (int)Math.Min(14L, (long)(m.ullAvailPhys / (ulong)perWorker));
            }
            catch { return 0; }
        }

        // ---- keyboard bindings: GARUDA bindings.ini (key -> pad button) to AMER controls.ini (action -> key) ----

        // AMER's controls.ini action names and the pad button each one sends (docs/controls-and-input.md,
        // "sprint sends Xbox A, crouch sends L3, reload sends Xbox B"; jump sends X, enter_vehicle Y).
        static readonly string[][] ActionForButton = new[]
        {
            new[] { "MoveUp", "move_up" }, new[] { "MoveDown", "move_down" },
            new[] { "MoveLeft", "move_left" }, new[] { "MoveRight", "move_right" },
            new[] { "A", "sprint" }, new[] { "B", "reload" }, new[] { "X", "jump" }, new[] { "Y", "enter_vehicle" },
            new[] { "LB", "weapon_wheel" }, new[] { "RB", "cover" },
            new[] { "LT", "aim_key" }, new[] { "RT", "shoot_key" },
            new[] { "LS", "crouch" }, new[] { "RS", "look_behind" },
            new[] { "Menu", "menu" }, new[] { "View", "view" },
            new[] { "DpadUp", "dpad_up" }, new[] { "DpadDown", "dpad_down" },
            new[] { "DpadLeft", "dpad_left" }, new[] { "DpadRight", "dpad_right" },
        };

        // Written when the launcher has a bindings.ini; null keeps AMER's Classic PC layout.
        public static string WriteControlsIni(LauncherConfig cfg)
        {
            try
            {
                if (!File.Exists(Paths.BindingsFile)) return null;
                var items = BindingsStore.CreateDefaults();
                double sens;
                BindingsStore.Load(items, out sens);
                var keysFor = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var it in items) keysFor[it.Key] = it.Value ?? "";

                var sb = new StringBuilder();
                sb.AppendLine("; Written by the GARUDA launcher from its Controls tab (bindings.ini) for AMER larp.exe.");
                sb.AppendLine("; Edit the bindings in the launcher; this file is rewritten at every launch.");
                sb.AppendLine("profile = custom");
                // GARUDA's sensitivity is stick deflection per pixel (default 0.135); AMER's is a multiplier (default 1.0).
                double mult = sens > 0 ? sens / 0.135 : 1.0;
                sb.AppendLine("sensitivity = " + mult.ToString("0.###", CultureInfo.InvariantCulture));
                sb.AppendLine("invert_y = " + (cfg.MouseInvertY ? "1" : "0"));
                sb.AppendLine("wheel_invert = 0");
                sb.AppendLine("vehicle_auto_center = 1");
                sb.AppendLine("keyboard_driving = 1");
                foreach (var pair in ActionForButton)
                {
                    string v;
                    keysFor.TryGetValue(pair[0], out v);
                    var keys = (v ?? "").Split(',').Select(k => k.Trim()).Where(k => k.Length > 0).ToList();
                    // Left / right mouse buttons are already AMER's aim / shoot; binding them again would take them over.
                    if (pair[1] == "shoot_key") keys.RemoveAll(k => string.Equals(k, "Mouse1", StringComparison.OrdinalIgnoreCase));
                    if (pair[1] == "aim_key") keys.RemoveAll(k => string.Equals(k, "Mouse2", StringComparison.OrdinalIgnoreCase));
                    sb.AppendLine(pair[1] + " = " + (keys.Count == 0 ? "none" : string.Join(", ", keys.Select(k => k.ToUpperInvariant()).ToArray())));
                }
                // AMER actions with no GARUDA pad-button equivalent: unbound unless AMER's Classic defaults are free.
                sb.AppendLine("confirm = none");
                sb.AppendLine("cancel = none");
                sb.AppendLine("interact = none");
                sb.AppendLine("focus = CAPSLOCK");
                sb.AppendLine("pause = P");
                sb.AppendLine("map = M");
                Directory.CreateDirectory(Path.GetDirectoryName(ControlsIniPath));
                File.WriteAllText(ControlsIniPath, sb.ToString(), Paths.Utf8NoBom);
                return ControlsIniPath;
            }
            catch { return null; }
        }

        // One-time copy of the user's save before AMER first writes to it.
        public static void BackupSaveOnce(string lang)
        {
            try
            {
                // Only the user's own data folder: BackupSaves copies <GarudaAppData>\data, so a run on a private copy
                // (LARP_DATA_DIR / GARUDA_DATA_DIR: the test harness) would back up the real save again on every run
                // (261 copies, 1.1 GB by 2026-12-19) without ever covering the private one.
                if (!string.Equals(Path.GetFullPath(Paths.DataDir).TrimEnd('\\'),
                        Path.GetFullPath(Path.Combine(Paths.GarudaAppData, "data")).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                    return;
                // one marker per data folder, so a test run on a private copy never stands in for the real save's backup
                string id;
                using (var sha = System.Security.Cryptography.SHA256.Create())
                    id = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(Paths.DataDir.ToLowerInvariant()))).Replace("-", "").Substring(0, 12);
                string marker = Path.Combine(Paths.GarudaAppData, "amer-first-save-backup-" + id + ".done");
                if (File.Exists(marker)) return;
                string r = CoreServices.BackupSaves(lang);
                File.WriteAllText(marker, DateTime.Now.ToString("s", CultureInfo.InvariantCulture) + " " + (r ?? ""), Paths.Utf8NoBom);
            }
            catch { }
        }
    }

    /// <summary>
    /// Reads the engine's shader & pipeline cache (about 274k small files, 9 GB) into the Windows file cache in the
    /// background, so the game's "Loading cached pipelines" step finds it in memory. Measured: the same read takes
    /// 110 s from disk (cold: after a reboot or after a game run pushed it out of memory) and 13 s from memory.
    /// Started when the launcher opens and again when the game exits; one pass at a time; reads only, writes nothing.
    /// </summary>
    public static class CachePrefetch
    {
        static int _running;
        public static volatile string LastResult = "";

        public static void StartBackground(string runner)
        {
            try
            {
                string cache = runner;
                if (!string.IsNullOrEmpty(runner) && runner.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    if (!AmerBackend.IsAmer(runner)) return;
                    cache = AmerBackend.CacheDir(runner);
                }
                if (string.IsNullOrEmpty(cache) || !Directory.Exists(cache)) return;
                var t = new System.Threading.Thread(delegate() { try { Run(cache, 6); } catch { } });
                t.IsBackground = true;
                t.Priority = System.Threading.ThreadPriority.BelowNormal;
                t.Name = "garuda-cache-prefetch";
                t.Start();
            }
            catch { }
        }

        /// <summary>One pass over cache\pipelines and cache\shaders; returns false if a pass is already running.</summary>
        public static bool Run(string cache, int threads)
        {
            if (System.Threading.Interlocked.CompareExchange(ref _running, 1, 0) != 0) return false;
            try
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var files = new System.Collections.Concurrent.ConcurrentQueue<string>();
                foreach (string sub in new[] { "pipelines", "shaders" })
                {
                    string d = Path.Combine(cache, sub);
                    if (!Directory.Exists(d)) continue;
                    try { foreach (string f in Directory.EnumerateFiles(d, "*", SearchOption.AllDirectories)) files.Enqueue(f); } catch { }
                }
                int count = files.Count;
                long bytes = 0;
                var workers = new List<System.Threading.Thread>();
                for (int i = 0; i < Math.Max(1, threads); i++)
                {
                    var w = new System.Threading.Thread(delegate()
                    {
                        byte[] buf = new byte[1 << 18];
                        string f;
                        long mine = 0;
                        while (files.TryDequeue(out f))
                        {
                            try
                            {
                                using (var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 4096, FileOptions.SequentialScan))
                                {
                                    int n;
                                    while ((n = fs.Read(buf, 0, buf.Length)) > 0) mine += n;
                                }
                            }
                            catch { }
                        }
                        System.Threading.Interlocked.Add(ref bytes, mine);
                    });
                    w.IsBackground = true;
                    w.Priority = System.Threading.ThreadPriority.BelowNormal;
                    w.Start();
                    workers.Add(w);
                }
                foreach (var w in workers) w.Join();
                LastResult = string.Format(CultureInfo.InvariantCulture, "{0} files, {1:0.0} GB, {2:0.0} s", count, bytes / 1073741824.0, sw.Elapsed.TotalSeconds);
                return true;
            }
            finally { System.Threading.Interlocked.Exchange(ref _running, 0); }
        }
    }
}
