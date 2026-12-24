// Automatic update from the GitHub releases of hmei7-id/garuda-launcher: the launcher checks the latest release
// at start, and the public release build downloads its zip, checks it against SHA256SUMS.txt and installs it
// (launcher, engine, mods, language), keeping saves, the shader cache and the user's mod settings.
// Each release's SHA256SUMS.txt is signed (SHA256SUMS.txt.sig, RSA-3072/SHA-256) with the release key, whose private half
// stays on the maintainer's PC: nothing is installed unless that signature checks against the key built in here.
// MANIFEST.txt identifies changes to the installed engine before the full Windows package is installed.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

[assembly: System.Reflection.AssemblyTitle(GarudaLauncher.Program.LauncherName)]
[assembly: System.Reflection.AssemblyProduct(GarudaLauncher.Program.LauncherName)]
[assembly: System.Reflection.AssemblyCompany(GarudaLauncher.Program.Publisher)]
[assembly: System.Reflection.AssemblyVersion(GarudaLauncher.Updater.Version + ".0")]
[assembly: System.Reflection.AssemblyFileVersion(GarudaLauncher.Updater.Version + ".0")]
[assembly: System.Reflection.AssemblyInformationalVersion(GarudaLauncher.Updater.Version)]

namespace GarudaLauncher
{
    public sealed class UpdateInfo
    {
        public string Tag = "";
        public string Version = "";
        public string Name = "";
        public string Notes = "";
        public string HtmlUrl = "";
        public string ZipUrl = "";
        public string ZipName = "";
        public string SumsUrl = "";
        public string SigUrl = "";
        public string ManifestUrl = "";
        /// <summary>Set by Download when an engine build changes (new shader warm-up).</summary>
        public bool EngineChanged;
        public int ChangedFiles = -1;
        public long DownloadBytes;
    }

    public static class Updater
    {
        /// <summary>This build's version; the release tag is "v" + this.</summary>
        public const string Version = "0.0.10";
        public const string DefaultRepo = "hmei7-id/garuda-launcher";
        const string ZipSuffix = "-win64.zip";
        /// <summary>Public half of the release signing key (RSA-3072).</summary>
        const string PublicKeyXml = "<RSAKeyValue><Modulus>r6cvO96d+/dbIriJEbWPt89B54lXVsYIs/w3JU4n9JImK/mHipD8kW6aM9LUqZFKuU7vuN0Yd2aWVpQZy4JT+0CTIZrMnaUk+BB4rx9gSJvzW7O37MyjXKwlIhAoF0qNVPS8OOfjTtutnfqYzLAg5o621ahh7USh0MvbClDz2uSXbA38w8fDtrM5j/1fsR5D15/WqujbxkJCBHrGDx2/Ozk7/JLfq5vKphS4Qvh/7MBUOpb/DA5WNZwuKUfHgFxa0FDPP7aB1zMdMKGleYFZTtoIBTPJVIi0eonMgqWeK9szdCgloxKz+ZZakxf6GfTjuqYCjcHmXr2rVpoSzXK/TKu251kxboP2fNEMNeMxhzS5yI55JADnuMStb+YHj6HUe8Py8WpVYn7r9FaQLGTYun1EljmSBcgU7Ynm0X5w6sy44zlBbLvP8Pr2CSGez8qnQFh3wjVofqu82dlr51DQ/tlRXKC9yKensnNHtEqT4gbOJyZksLftrpxtOZXT5EWd</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";
        const string Root = "Garuda-Launcher/";

#if GARUDA_RELEASE
        /// <summary>The release package installs updates itself; a developer install only shows that one exists.</summary>
        public static readonly bool CanSelfUpdate = true;
#else
        public static readonly bool CanSelfUpdate = false;
#endif

        public static string Repo
        {
            get
            {
                string env = Environment.GetEnvironmentVariable("GARUDA_UPDATE_REPO");
                return string.IsNullOrWhiteSpace(env) ? DefaultRepo : env.Trim();
            }
        }

        /// <summary>The version compared with GitHub's (GARUDA_UPDATE_FAKE_VERSION: tests of the update path).</summary>
        public static string CurrentVersion
        {
            get
            {
                string env = Environment.GetEnvironmentVariable("GARUDA_UPDATE_FAKE_VERSION");
                return string.IsNullOrWhiteSpace(env) ? Version : env.Trim();
            }
        }

        public static string ReleasesPage { get { return "https://github.com/" + Repo + "/releases"; } }

        // ---- state (%GarudaAppData%\update.ini) --------------------------------------------------------------------

        static string StateFile { get { return Path.Combine(Paths.GarudaAppData, "update.ini"); } }

        public static Dictionary<string, string> ReadState()
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (File.Exists(StateFile))
                    foreach (string l in File.ReadAllLines(StateFile))
                    {
                        int eq = l.IndexOf('=');
                        if (eq > 0) d[l.Substring(0, eq).Trim()] = l.Substring(eq + 1).Trim();
                    }
            }
            catch { }
            return d;
        }

        public static void WriteState(string key, string value)
        {
            try
            {
                var d = ReadState();
                d[key] = value;
                Directory.CreateDirectory(Paths.GarudaAppData);
                File.WriteAllLines(StateFile, d.Select(kv => kv.Key + "=" + kv.Value).ToArray(), Paths.Utf8NoBom);
            }
            catch { }
        }

        static bool StateBool(string key, bool def)
        {
            string v;
            return ReadState().TryGetValue(key, out v) ? v == "1" : def;
        }

        /// <summary>Check GitHub when the launcher opens (default on).</summary>
        public static bool CheckEnabled
        {
            get { return StateBool("check", true); }
            set { WriteState("check", value ? "1" : "0"); }
        }

        /// <summary>Install a newer release by itself at launcher start (default on; release package only).</summary>
        public static bool AutoInstall
        {
            get { return StateBool("auto_install", true); }
            set { WriteState("auto_install", value ? "1" : "0"); }
        }

        public static string LastChecked { get { string v; return ReadState().TryGetValue("last_check", out v) ? v : ""; } }
        public static string LastSeenLatest { get { string v; return ReadState().TryGetValue("latest", out v) ? v : ""; } }

        // ---- versions -----------------------------------------------------------------------------------------------

        /// <summary>Compares dotted numbers ("2026.12.19.2"); a leading "v" and non-digits are ignored.</summary>
        public static int Compare(string a, string b)
        {
            var x = Regex.Matches(a ?? "", @"\d+").Cast<Match>().Select(m => long.Parse(m.Value, CultureInfo.InvariantCulture)).ToList();
            var y = Regex.Matches(b ?? "", @"\d+").Cast<Match>().Select(m => long.Parse(m.Value, CultureInfo.InvariantCulture)).ToList();
            for (int i = 0; i < Math.Max(x.Count, y.Count); i++)
            {
                long p = i < x.Count ? x[i] : 0, q = i < y.Count ? y[i] : 0;
                if (p != q) return p < q ? -1 : 1;
            }
            return 0;
        }

        public static bool IsNewer(UpdateInfo u) { return u != null && Compare(u.Version, CurrentVersion) > 0; }

        // ---- GitHub -------------------------------------------------------------------------------------------------

        static HttpWebRequest Request(string url, int timeoutMs)
        {
            try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch { }   // TLS 1.2
            var r = (HttpWebRequest)WebRequest.Create(url);
            r.UserAgent = "Garuda-Launcher/" + Version;
            r.Accept = "application/vnd.github+json";
            r.Timeout = timeoutMs;
            r.ReadWriteTimeout = timeoutMs;
            r.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            return r;
        }

        static string GetText(string url, int timeoutMs)
        {
            using (var resp = (HttpWebResponse)Request(url, timeoutMs).GetResponse())
            using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                return sr.ReadToEnd();
        }

        static string JsonString(string json, string key)
        {
            var m = Regex.Match(json, "\"" + Regex.Escape(key) + "\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"");
            return m.Success ? Unescape(m.Groups[1].Value) : "";
        }

        static string Unescape(string s)
        {
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c != '\\' || i + 1 >= s.Length) { sb.Append(c); continue; }
                char n = s[++i];
                switch (n)
                {
                    case 'n': sb.Append('\n'); break;
                    case 'r': break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (i + 4 < s.Length)
                        {
                            sb.Append((char)int.Parse(s.Substring(i + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                            i += 4;
                        }
                        break;
                    default: sb.Append(n); break;
                }
            }
            return sb.ToString();
        }

        /// <summary>The latest published release (not drafts or pre-releases); null with <paramref name="error"/> set.</summary>
        public static UpdateInfo FetchLatest(out string error)
        {
            error = null;
            try
            {
                // GARUDA_UPDATE_API: another API base (tests of the update path against a local server).
                string api = Environment.GetEnvironmentVariable("GARUDA_UPDATE_API");
                api = string.IsNullOrWhiteSpace(api) ? "https://api.github.com" : api.Trim().TrimEnd('/');
                string json = GetText(api + "/repos/" + Repo + "/releases/latest", 12000);
                var u = new UpdateInfo();
                u.Tag = JsonString(json, "tag_name");
                u.Version = u.Tag.TrimStart('v', 'V');
                u.Name = JsonString(json, "name");
                u.Notes = JsonString(json, "body");
                var page = Regex.Match(json, "\"html_url\"\\s*:\\s*\"(https://github\\.com/[^\"]+/releases/tag/[^\"]+)\"");
                u.HtmlUrl = page.Success ? page.Groups[1].Value : ReleasesPage;
                foreach (Match m in Regex.Matches(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+)\""))
                {
                    string url = m.Groups[1].Value;
                    string name = Uri.UnescapeDataString(url.Substring(url.LastIndexOf('/') + 1));
                    if (name.EndsWith(ZipSuffix, StringComparison.OrdinalIgnoreCase)) { u.ZipUrl = url; u.ZipName = name; }
                    else if (name.Equals("SHA256SUMS.txt", StringComparison.OrdinalIgnoreCase)) u.SumsUrl = url;
                    else if (name.Equals("SHA256SUMS.txt.sig", StringComparison.OrdinalIgnoreCase)) u.SigUrl = url;
                    else if (name.Equals("MANIFEST.txt", StringComparison.OrdinalIgnoreCase)) u.ManifestUrl = url;
                }
                if (string.IsNullOrEmpty(u.Tag)) { error = "no release"; return null; }
                WriteState("last_check", DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
                WriteState("latest", u.Version);
                return u;
            }
            catch (WebException ex)
            {
                var hr = ex.Response as HttpWebResponse;
                error = hr != null ? ((int)hr.StatusCode).ToString(CultureInfo.InvariantCulture) + " " + hr.StatusDescription : ex.Message;
                return null;
            }
            catch (Exception ex) { error = ex.Message; return null; }
        }

        // ---- download ------------------------------------------------------------------------------------------------

        static string Sha256(string path)
        {
            using (var sha = SHA256.Create())
            using (var fs = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
        }

        static string Sha256(byte[] data)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
        }

        static byte[] GetBytes(string url, int timeoutMs)
        {
            var req = Request(url, timeoutMs);
            req.Accept = "application/octet-stream";
            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var s = resp.GetResponseStream())
            using (var ms = new MemoryStream())
            {
                s.CopyTo(ms);
                return ms.ToArray();
            }
        }

        /// <summary>True if <paramref name="sigText"/> (base64) is the release key's RSA/SHA-256 signature of <paramref name="data"/>.</summary>
        public static bool VerifySignature(byte[] data, string sigText)
        {
            try
            {
                byte[] sig = Convert.FromBase64String((sigText ?? "").Trim());
                using (var rsa = new RSACryptoServiceProvider())
                {
                    rsa.PersistKeyInCsp = false;
                    rsa.FromXmlString(PublicKeyXml);
                    return rsa.VerifyData(data, "SHA256", sig);
                }
            }
            catch { return false; }
        }

        /// <summary>"sha256  name" lines (sha256sum format) as name → lower-case hash.</summary>
        static Dictionary<string, string> ParseSums(string text)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string raw in (text ?? "").TrimStart('\uFEFF').Split('\n'))
            {
                var m = Regex.Match(raw.Trim(), @"^([0-9a-fA-F]{64})\s+\*?(.+)$");
                if (m.Success) d[m.Groups[2].Value.Trim().Replace('\\', '/')] = m.Groups[1].Value.ToLowerInvariant();
            }
            return d;
        }

        /// <summary>Counts changed files and checks for an engine build change using the signed manifest.</summary>
        static void PlanFiles(UpdateInfo u, Dictionary<string, string> manifest)
        {
            var changed = new List<string>();
            string root = InstallRoot;
            foreach (var kv in manifest)
            {
                string rel = kv.Key;
                if (rel.Equals("garuda_engine/bin/garuda.exe", StringComparison.OrdinalIgnoreCase)) continue;
                string local = Path.Combine(root, rel.Replace('/', '\\'));
                bool exists = File.Exists(local);
                if (exists && Keep(rel)) continue;
                bool same = false;
                try { same = exists && Sha256(local) == kv.Value; } catch { }
                if (!same) changed.Add(rel);
            }
            u.ChangedFiles = changed.Count;
            u.EngineChanged = changed.Any(r => r.StartsWith("garuda_engine/cpu/", StringComparison.OrdinalIgnoreCase)
                                               && r.EndsWith(".exe", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Checks the signature of the release's SHA256SUMS.txt and downloads the full Windows package to
        /// %GarudaAppData%\updates and checks its SHA-256. Returns the zip path, or null with <paramref name="error"/>.</summary>
        public static string Download(UpdateInfo u, Action<long, long> progress, out string error, Action verifying = null)
        {
            error = null;
            if (u == null || string.IsNullOrEmpty(u.ZipUrl) || string.IsNullOrEmpty(u.SumsUrl))
            {
                error = "the release has no " + ZipSuffix + " or SHA256SUMS.txt";
                return null;
            }
            if (string.IsNullOrEmpty(u.SigUrl)) { error = "the release is not signed (no SHA256SUMS.txt.sig)"; return null; }
            string dir = Path.Combine(Paths.GarudaAppData, "updates");
            string zip = null, part = null;
            try
            {
                byte[] sumsBytes = GetBytes(u.SumsUrl, 20000);
                string sig = Encoding.ASCII.GetString(GetBytes(u.SigUrl, 20000));
                if (!VerifySignature(sumsBytes, sig)) { error = "SHA256SUMS.txt is not signed with the release key"; return null; }
                var sums = ParseSums(Encoding.UTF8.GetString(sumsBytes));

                u.EngineChanged = true; u.ChangedFiles = -1;
                string manSha;
                if (!string.IsNullOrEmpty(u.ManifestUrl) && sums.TryGetValue("MANIFEST.txt", out manSha))
                {
                    byte[] man = GetBytes(u.ManifestUrl, 20000);
                    if (Sha256(man) == manSha) PlanFiles(u, ParseSums(Encoding.UTF8.GetString(man)));
                }
                string name = u.ZipName;
                string want;
                if (!sums.TryGetValue(name, out want)) { error = "SHA256SUMS.txt does not list " + name; return null; }

                zip = Path.Combine(dir, name);
                part = zip + ".part";
                Directory.CreateDirectory(dir);
                foreach (string old in Directory.GetFiles(dir))
                    if (!old.Equals(zip, StringComparison.OrdinalIgnoreCase)) { try { File.Delete(old); } catch { } }

                if (File.Exists(zip) && Sha256(zip) == want) { u.DownloadBytes = new FileInfo(zip).Length; return zip; }   // already downloaded
                var req = Request(u.ZipUrl, 30000);
                req.Accept = "application/octet-stream";
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var src = resp.GetResponseStream())
                using (var dst = File.Create(part))
                {
                    long total = resp.ContentLength, done = 0;
                    var buf = new byte[1 << 16];
                    if (progress != null) progress(done, total);
                    int n;
                    while ((n = src.Read(buf, 0, buf.Length)) > 0)
                    {
                        dst.Write(buf, 0, n);
                        done += n;
                        if (progress != null) progress(done, total);
                    }
                }
                u.DownloadBytes = new FileInfo(part).Length;
                if (verifying != null) verifying();
                string got = Sha256(part);
                if (got != want)
                {
                    try { File.Delete(part); } catch { }
                    error = "SHA-256 mismatch (" + got.Substring(0, 12) + " != " + want.Substring(0, 12) + ")";
                    return null;
                }
                if (File.Exists(zip)) File.Delete(zip);
                File.Move(part, zip);
                return zip;
            }
            catch (Exception ex)
            {
                try { if (part != null && File.Exists(part)) File.Delete(part); } catch { }
                error = ex.Message;
                return null;
            }
        }

        // ---- install ---------------------------------------------------------------------------------------------------

        public static string InstallRoot { get { return AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/'); } }
        static string SelfExe { get { return Path.Combine(InstallRoot, "Garuda-Launcher.exe"); } }
        static string OldExe { get { return Path.Combine(InstallRoot, "Garuda-Launcher.old.exe"); } }

        /// <summary>Files of the user that an update never replaces once they exist (mod settings and state).</summary>
        static bool Keep(string rel)
        {
            string r = rel.Replace('\\', '/').ToLowerInvariant();
            if (r.StartsWith("garuda_engine/cache/")) return true;
            if (r == "garuda_engine/music-apps/spotify/plugins/vi_radio.toml" ||
                r == "garuda_engine/music-apps/apple/applemusicvi/vi_radio.toml" ||
                r == "garuda_engine/music-apps/ytmusic/plugins/ytm_radio.toml" ||
                r == "garuda_engine/music-apps/combined/plugins/vi_radio.toml" ||
                r == "garuda_engine/music-apps/combined/plugins/ytm_radio.toml" ||
                r == "garuda_engine/music-apps/combined/applemusicvi/vi_radio.toml") return true;
            if (r == "garuda_engine/bin/bindings.ini" || r == "garuda_engine/bin/imgui.ini") return true;
            if (r.StartsWith("garuda_engine/bin/mods/garudamod/") && r.EndsWith(".ini")
                && !r.StartsWith("garuda_engine/bin/mods/garudamod/locales/") && !r.StartsWith("garuda_engine/bin/mods/garudamod/themes/"))
                return true;
            return false;
        }

        /// <summary>True while this package's engine runs (its DLLs and mods are in use).</summary>
        public static bool EngineRunning()
        {
            string bin = Path.Combine(InstallRoot, "garuda_engine");
            foreach (var p in Process.GetProcessesByName("garuda"))
            {
                try
                {
                    string path = p.MainModule.FileName;
                    if (path.StartsWith(bin, StringComparison.OrdinalIgnoreCase)) return true;
                }
                catch { return true; }   // cannot read it: assume ours
            }
            return false;
        }

        static bool SameFile(string a, string b)
        {
            try
            {
                return File.Exists(a) && File.Exists(b) && new FileInfo(a).Length == new FileInfo(b).Length && Sha256(a) == Sha256(b);
            }
            catch { return false; }
        }

        /// <summary>Installs a downloaded release zip over this package. The running launcher renames itself to
        /// Garuda-Launcher.old.exe (removed at the next start) so its file can be replaced; everything is extracted to a
        /// staging folder first. Returns null on success, else the reason nothing (or not all) was installed.</summary>
        public static string Install(string zipPath, string version)
        {
            if (!CanSelfUpdate) return "developer install: updates are installed from the release package only";
            if (EngineRunning()) return "game running";
            string root = InstallRoot;
            string stage = Path.Combine(Paths.GarudaAppData, @"updates\staging");
            try
            {
                if (Directory.Exists(stage)) Directory.Delete(stage, true);
                Directory.CreateDirectory(stage);
                var files = new List<string>();
                using (var z = ZipFile.OpenRead(zipPath))
                {
                    foreach (var e in z.Entries)
                    {
                        if (!e.FullName.StartsWith(Root, StringComparison.OrdinalIgnoreCase) || e.FullName.EndsWith("/")) continue;
                        string rel = e.FullName.Substring(Root.Length);
                        if (rel.Length == 0 || rel.Contains("..")) continue;
                        string dst = Path.Combine(stage, rel.Replace('/', '\\'));
                        Directory.CreateDirectory(Path.GetDirectoryName(dst));
                        e.ExtractToFile(dst, true);
                        files.Add(rel.Replace('/', '\\'));
                    }
                }
                const string engineBin = @"garuda_engine\bin\garuda.exe";
                if (!files.Contains("Garuda-Launcher.exe", StringComparer.OrdinalIgnoreCase)
                    || !files.Contains(engineBin, StringComparer.OrdinalIgnoreCase))
                    return "the zip is not a Garuda-Launcher package";

                // Select the matching staged CPU build before comparing or replacing the installed engine.
                const string engineAdl = @"garuda_engine\cpu\garuda-adl.exe";
                bool onAdl = File.Exists(Path.Combine(stage, engineAdl))
                    && SameFile(Path.Combine(root, engineBin), Path.Combine(root, engineAdl));

                if (!CanWriteInstall()) return NoWrite;

                // Rollback copy of this version: every file the update replaces, and the list of files it adds.
                // Only the newest one is kept; a failed install puts it back at once.
                var rb = new Rollback(Version);
                try
                {
                    if (File.Exists(OldExe)) File.Delete(OldExe);
                    rb.Save(@"Garuda-Launcher.exe");
                    if (File.Exists(SelfExe)) File.Move(SelfExe, OldExe);
                    foreach (string rel in files)
                    {
                        string dst = Path.Combine(root, rel);
                        if (File.Exists(dst) && Keep(rel)) continue;
                        string sourceRel = onAdl && rel.Equals(engineBin, StringComparison.OrdinalIgnoreCase) ? engineAdl : rel;
                        string src = Path.Combine(stage, sourceRel);
                        if (SameFile(src, dst)) continue;
                        if (!rel.Equals("Garuda-Launcher.exe", StringComparison.OrdinalIgnoreCase)) rb.Save(rel);
                        Directory.CreateDirectory(Path.GetDirectoryName(dst));
                        File.Copy(src, dst, true);
                    }
                    rb.Commit();
                }
                catch (Exception ex)
                {
                    string back = rb.Restore();
                    return ex.Message + (back == null ? " (rolled back to " + Version + ")" : " (rollback failed: " + back + ")");
                }
                WriteState("installed", version);
                WriteState("installed_at", DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
                WriteState("skip", "");
                try { Directory.Delete(stage, true); File.Delete(zipPath); } catch { }
                return null;
            }
            catch (Exception ex)
            {
                // the launcher must stay startable
                try { if (!File.Exists(SelfExe) && File.Exists(OldExe)) File.Move(OldExe, SelfExe); } catch { }
                return ex.Message;
            }
        }

        // ---- write access (Program Files and other protected folders) ---------------------------------------------

        public const string NoWrite = "no write access to the launcher folder";

        /// <summary>True if this process can create and replace files in the launcher's folder.</summary>
        public static bool CanWriteInstall()
        {
            string probe = Path.Combine(InstallRoot, ".garuda-write-test-" + Process.GetCurrentProcess().Id);
            try
            {
                File.WriteAllText(probe, "x");
                File.Delete(probe);
                return true;
            }
            catch { try { if (File.Exists(probe)) File.Delete(probe); } catch { } return false; }
        }

        /// <summary>Runs this launcher again as administrator with the given command line (one UAC prompt) and waits
        /// for it. Returns its exit code, or -1 if the prompt was refused or it could not start.</summary>
        public static int RunElevated(string args, int timeoutMs)
        {
            try
            {
                var psi = new ProcessStartInfo(SelfExe, args) { UseShellExecute = true, Verb = "runas", WorkingDirectory = InstallRoot,
                                                                WindowStyle = ProcessWindowStyle.Hidden };
                using (var p = Process.Start(psi))
                {
                    if (p == null) return -1;
                    if (!p.WaitForExit(timeoutMs)) return -1;
                    return p.ExitCode;
                }
            }
            catch { return -1; }
        }

        // ---- rollback ------------------------------------------------------------------------------------------------

        static string RollbackDir { get { return Path.Combine(Paths.GarudaAppData, @"updates\rollback"); } }
        static string RollbackFiles { get { return Path.Combine(RollbackDir, "files"); } }
        static string RollbackList { get { return Path.Combine(RollbackDir, "added.txt"); } }
        static string RollbackInfo { get { return Path.Combine(RollbackDir, "version.txt"); } }

        /// <summary>The version a rollback returns to, or "" if there is none.</summary>
        public static string RollbackVersion
        {
            get
            {
                try { return File.Exists(RollbackInfo) ? File.ReadAllText(RollbackInfo).Trim() : ""; }
                catch { return ""; }
            }
        }

        /// <summary>A version the user rolled back from: shown as available, not installed by itself again.</summary>
        public static string SkippedVersion { get { string v; return ReadState().TryGetValue("skip", out v) ? v : ""; } }

        sealed class Rollback
        {
            readonly string version;
            readonly HashSet<string> saved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            readonly List<string> added = new List<string>();
            readonly string tmp;

            public Rollback(string version)
            {
                this.version = version;
                tmp = RollbackDir + ".new";
                if (Directory.Exists(tmp)) Directory.Delete(tmp, true);
                Directory.CreateDirectory(Path.Combine(tmp, "files"));
            }

            /// <summary>Keeps the current copy of <paramref name="rel"/> (once) before the update replaces it.</summary>
            public void Save(string rel)
            {
                if (!saved.Add(rel)) return;
                string src = Path.Combine(InstallRoot, rel);
                if (!File.Exists(src)) { added.Add(rel); return; }
                string dst = Path.Combine(tmp, "files", rel);
                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                File.Copy(src, dst, true);
            }

            /// <summary>Makes this the rollback copy (replacing the previous one).</summary>
            public void Commit()
            {
                File.WriteAllLines(Path.Combine(tmp, "added.txt"), added.ToArray(), Paths.Utf8NoBom);
                File.WriteAllText(Path.Combine(tmp, "version.txt"), version, Paths.Utf8NoBom);
                if (Directory.Exists(RollbackDir)) Directory.Delete(RollbackDir, true);
                Directory.Move(tmp, RollbackDir);
            }

            /// <summary>Puts back what this install changed so far. Null on success.</summary>
            public string Restore()
            {
                try
                {
                    string files = Path.Combine(tmp, "files");
                    foreach (string f in Directory.GetFiles(files, "*", SearchOption.AllDirectories))
                    {
                        string rel = f.Substring(files.Length + 1);
                        string dst = rel.Equals("Garuda-Launcher.exe", StringComparison.OrdinalIgnoreCase) ? SelfExe : Path.Combine(InstallRoot, rel);
                        Directory.CreateDirectory(Path.GetDirectoryName(dst));
                        File.Copy(f, dst, true);
                    }
                    foreach (string rel in added) { try { File.Delete(Path.Combine(InstallRoot, rel)); } catch { } }
                    try { Directory.Delete(tmp, true); } catch { }
                    return null;
                }
                catch (Exception ex) { return ex.Message; }
            }
        }

        /// <summary>Returns this package to the version kept before the last update (launcher, engine, mods as they
        /// were; the user's kept files were never replaced). The rolled-back-from version is not installed by itself
        /// again. Null on success; the caller restarts the launcher.</summary>
        public static string RollbackNow()
        {
            if (!CanSelfUpdate) return "developer install: no rollback";
            if (EngineRunning()) return "game running";
            string back = RollbackVersion;
            if (back.Length == 0) return "no rollback copy";
            if (!CanWriteInstall()) return NoWrite;
            try
            {
                string files = RollbackFiles;
                if (File.Exists(OldExe)) File.Delete(OldExe);
                if (File.Exists(SelfExe)) File.Move(SelfExe, OldExe);
                foreach (string f in Directory.GetFiles(files, "*", SearchOption.AllDirectories))
                {
                    string dst = Path.Combine(InstallRoot, f.Substring(files.Length + 1));
                    Directory.CreateDirectory(Path.GetDirectoryName(dst));
                    File.Copy(f, dst, true);
                }
                if (File.Exists(RollbackList))
                    foreach (string rel in File.ReadAllLines(RollbackList))
                        if (rel.Trim().Length > 0) { try { File.Delete(Path.Combine(InstallRoot, rel.Trim())); } catch { } }
                WriteState("skip", Version);
                WriteState("installed", back);
                Directory.Delete(RollbackDir, true);
                return null;
            }
            catch (Exception ex)
            {
                try { if (!File.Exists(SelfExe) && File.Exists(OldExe)) File.Move(OldExe, SelfExe); } catch { }
                return ex.Message;
            }
        }

        /// <summary>At launcher start: removes the previous launcher left by an update.</summary>
        public static void CleanupAfterUpdate()
        {
            try { if (File.Exists(OldExe)) File.Delete(OldExe); } catch { }
        }

        /// <summary>Starts the (updated) launcher again; the caller closes this one.</summary>
        public static void Relaunch()
        {
            try { Process.Start(new ProcessStartInfo(SelfExe) { WorkingDirectory = InstallRoot, UseShellExecute = true }); } catch { }
        }

        /// <summary>The first lines of the release notes (for the status card).</summary>
        public static string NotesSummary(UpdateInfo u, int maxLines)
        {
            if (u == null || string.IsNullOrEmpty(u.Notes)) return "";
            var lines = u.Notes.Split('\n').Select(l => l.Trim()).Where(l => l.StartsWith("- ")).Take(maxLines)
                .Select(l => "• " + Regex.Replace(l.Substring(2), @"\*\*|`", "")).ToArray();
            return string.Join("\n", lines);
        }
    }
}
