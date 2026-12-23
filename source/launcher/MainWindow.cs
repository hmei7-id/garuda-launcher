using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace GarudaLauncher
{
    public static class Program
    {
        internal const string Publisher = "hmei7.id";
        internal const string LauncherName = "Garuda Launcher";

        [STAThread]
        public static int Main(string[] args)
        {
            string forceLang = null;
            bool doCheck = false;
            bool doPrint = false;
            string launchLog = null;   // headless: launch exactly as PLAY does, log the engine's console, wait for it to exit
            string unmuteTarget = null;
            bool doUnmute = false;
            string shotDir = null;
            string paletteOverride = null;
            string simulatePad = null;
            string installRuntime = null;   // headless: the Runtimes page's Install button for one package id
            bool doPrefetch = false;        // headless: read the engine cache into the Windows file cache, timed
            bool doDriverSync = false;      // headless: one DriverCacheSync pass (the driver's shader cache follows the GPU identity)
            bool doAutoTune = false;        // headless: Auto Setting report (hardware, checks, recommendations)
            bool doAutoTuneApply = false;   // headless: apply the recommended settings to this home's config
            bool doUpdateCheck = false;     // headless: latest GitHub release vs this build
            bool doEngineCheck = false;     // headless: EngineCheck.cs (the engine briefly, minimised and muted)
            bool doUpdateApply = false;     // headless: download + install the latest release (release package only)
            string autoTuneFix = null;      // headless: fix these check ids (user-level ones; admin ones raise UAC)

            for (int i = 0; i < args.Length; i++)
            {
                string rawArg = args[i] ?? "";
                string a = rawArg.Trim().ToLowerInvariant();
                if (a == "--home" && i + 1 < args.Length)
                {
                    string hd = (args[++i] ?? "").Trim().Trim('"');
                    if (!string.IsNullOrWhiteSpace(hd))
                        Environment.SetEnvironmentVariable("GARUDA_LAUNCHER_HOME", hd);
                }
                else if (a.StartsWith("--home="))
                {
                    string hd = rawArg.Trim().Substring("--home=".Length).Trim().Trim('"');
                    if (!string.IsNullOrWhiteSpace(hd))
                        Environment.SetEnvironmentVariable("GARUDA_LAUNCHER_HOME", hd);
                }
                else if (a == "id" || a == "en") forceLang = a;
                else if (a == "--lang" && i + 1 < args.Length) forceLang = (args[++i] ?? "").Trim().ToLowerInvariant();
                else if (a == "--check") doCheck = true;
                else if (a == "--print-command") doPrint = true;
                else if (a == "--launch-wait" && i + 1 < args.Length) launchLog = args[++i];
                else if (a == "--unmute")
                {
                    doUnmute = true;
                    if (i + 1 < args.Length && !(args[i + 1] ?? "").StartsWith("-")) unmuteTarget = args[++i];
                }
                else if (a == "--screenshot" && i + 1 < args.Length) shotDir = args[++i];
                else if (a == "--palette" && i + 1 < args.Length) paletteOverride = args[++i];
                else if (a == "--simulate-pad" && i + 1 < args.Length) simulatePad = (args[++i] ?? "").Trim().ToLowerInvariant();
                else if (a == "--install-runtime" && i + 1 < args.Length) installRuntime = (args[++i] ?? "").Trim().ToLowerInvariant();
                else if (a == "--prefetch-cache") doPrefetch = true;
                else if (a == "--sync-driver-cache") doDriverSync = true;
                else if (a == "--autotune") doAutoTune = true;
                else if (a == "--autotune-apply") doAutoTuneApply = true;
                else if (a == "--update-check") doUpdateCheck = true;
                else if (a == "--engine-check") doEngineCheck = true;
                else if (a == "--update-apply") doUpdateApply = true;
                else if (a == "--update-rollback")
                {
                    string rbv = Updater.RollbackVersion;
                    string rfail = Updater.RollbackNow();
                    Console.WriteLine(rfail == null ? "UPDATE_ROLLED_BACK=" + rbv : "UPDATE_ERROR=" + rfail);
                    return rfail == null ? 0 : 1;
                }
                else if (a == "--autotune-fix" && i + 1 < args.Length) autoTuneFix = args[++i];
                else if (a == "--autotune-fix-elevated" && i + 1 < args.Length)
                {
                    // the elevated copy Auto Setting starts behind one UAC prompt: do the admin fixes and leave
                    string ids = args[++i];
                    string runner = i + 1 < args.Length ? (args[++i] ?? "").Trim('"') : "";
                    return AutoTune.FixElevated(ids, runner);
                }
            }

            if (!string.IsNullOrEmpty(simulatePad))
            {
                GamepadBridge.SimulatedSnapshot = GamepadBridge.CreateSimulatedSnapshot(simulatePad);
            }

            if (doUnmute)
            {
                int n = AudioUnmuter.ClearPersistedMuteForExe(unmuteTarget);
                Console.WriteLine("UNMUTED_KEYS=" + n);
                return 0;
            }

            // Recursive self-spawn guard (GARUDA_LAUNCHER_PID)
            string parentLauncherPid = Environment.GetEnvironmentVariable("GARUDA_LAUNCHER_PID");
            if (!string.IsNullOrWhiteSpace(parentLauncherPid))
            {
                int ppid;
                int selfPid = Process.GetCurrentProcess().Id;
                if (int.TryParse(parentLauncherPid.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out ppid) && ppid > 0 && ppid != selfPid)
                {
                    try
                    {
                        using (var parentProc = Process.GetProcessById(ppid))
                        {
                            if (!parentProc.HasExited &&
                                parentProc.ProcessName.IndexOf("Garuda-Launcher", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                Console.Error.WriteLine("Refusing recursive Garuda-Launcher.exe spawn (GARUDA_LAUNCHER_PID=" + ppid + ").");
                                return 1;
                            }
                        }
                    }
                    catch { }
                }
            }

            var cfg = CoreServices.LoadConfig();
            if (forceLang == "en" || forceLang == "id") cfg.Language = forceLang;
            cfg.NormalizeState();

            if (!string.IsNullOrEmpty(installRuntime))
            {
                RuntimePackageStatus target = null;
                foreach (var st in RuntimeManager.InspectAll(cfg)) if (st.Id == installRuntime) target = st;
                if (target == null) { Console.WriteLine("UNKNOWN_RUNTIME=" + installRuntime); return 2; }
                bool ok = RuntimeManager.InstallPackage(target, cfg, delegate(string line) { Console.WriteLine(line); });
                var after = RuntimeManager.InspectAll(cfg).Find(x => x.Id == installRuntime);
                Console.WriteLine("INSTALL_OK=" + ok + " STATE=" + (after != null ? after.State.ToString() : "?"));
                return ok ? 0 : 1;
            }

            if (doPrefetch)
            {
                string cache = CoreServices.GetCacheDir(cfg);
                bool ran = CachePrefetch.Run(cache, 6);
                Console.WriteLine("RUNNER=" + cfg.RunnerPath);
                Console.WriteLine("PREFETCH=" + (ran ? CachePrefetch.LastResult : "busy") + " CACHE=" + cache);
                return ran ? 0 : 1;
            }

            if (doAutoTune || doAutoTuneApply || autoTuneFix != null)
            {
                var rep = AutoTune.Run(cfg);
                if (autoTuneFix != null)
                {
                    var ids = new HashSet<string>(autoTuneFix.Split(','), StringComparer.OrdinalIgnoreCase);
                    Console.WriteLine("AUTOTUNE_FIX=" + AutoTune.Fix(cfg, rep.Checks.Where(c => ids.Contains(c.Id)), rep.Facts, true));
                    rep = AutoTune.Run(cfg);
                }
                if (doAutoTuneApply)
                {
                    AutoTune.ApplyRecommended(cfg, rep.Facts);
                    CoreServices.SaveConfig(cfg);
                    Console.WriteLine("AUTOTUNE_APPLIED=1");
                    rep = AutoTune.Run(cfg);
                }
                Console.Write(AutoTune.FormatReport(rep));
                return 0;
            }

            if (doEngineCheck)
            {
                var ecr = EngineCheck.Run(cfg, delegate(string s) { Console.WriteLine("ENGINE_CHECK_STEP " + s); });
                foreach (string l in ecr.Lines()) Console.WriteLine(l);
                return ecr.AllGood ? 0 : 2;
            }

            if (doUpdateCheck || doUpdateApply)
            {
                string uerr;
                var u = Updater.FetchLatest(out uerr);
                Console.WriteLine("UPDATE_REPO=" + Updater.Repo + " CURRENT=" + Updater.CurrentVersion + " SELF_UPDATE=" + Updater.CanSelfUpdate
                    + " WRITABLE=" + Updater.CanWriteInstall() + " ROLLBACK=" + Updater.RollbackVersion + " SKIP=" + Updater.SkippedVersion);
                if (u == null) { Console.WriteLine("UPDATE_ERROR=" + uerr); return 1; }
                Console.WriteLine("UPDATE_LATEST=" + u.Version + " NEWER=" + Updater.IsNewer(u) + " ZIP=" + u.ZipName + " SUMS=" + (u.SumsUrl.Length > 0)
                    + " SIG=" + (u.SigUrl.Length > 0) + " MANIFEST=" + (u.ManifestUrl.Length > 0));
                if (doUpdateApply && Updater.IsNewer(u))
                {
                    string zip = Updater.Download(u, null, out uerr);
                    if (zip == null) { Console.WriteLine("UPDATE_ERROR=" + uerr); return 1; }
                    Console.WriteLine("UPDATE_DOWNLOADED=" + zip + " ENGINE_CHANGED=" + u.EngineChanged
                        + " CHANGED_FILES=" + u.ChangedFiles + " BYTES=" + u.DownloadBytes);
                    string fail = Updater.Install(zip, u.Version);
                    Console.WriteLine(fail == null ? "UPDATE_INSTALLED=" + u.Version : "UPDATE_ERROR=" + fail);
                    return fail == null ? 0 : 1;
                }
                return 0;
            }

            if (doDriverSync)
            {
                Console.WriteLine("RUNNER=" + cfg.RunnerPath);
                Console.WriteLine("GPU=" + (DriverCacheSync.CurrentGpuSuffix() ?? "?"));
                string r = DriverCacheSync.Run(cfg.RunnerPath);
                Console.WriteLine("DRIVER_CACHE_SYNC=" + r);
                return r.StartsWith("error", StringComparison.Ordinal) ? 1 : 0;
            }

            if (!string.IsNullOrEmpty(launchLog))
            {
                var lst = CoreServices.ProbeSystem(cfg.RunnerPath);
                var lpad = GamepadLayoutConfig.Load();
                // Headless (test harness) starts never raise a UAC prompt: they only say the bit is missing, as a
                // start without it recompiles every pipeline (see CoreServices.HasVodkaNvProfile).
                if (AmerBackend.IsAmer(cfg.RunnerPath))
                    Console.WriteLine("DRIVER_CACHE_SYNC=" + DriverCacheSync.Run(cfg.RunnerPath));
                if (CoreServices.HasVodkaNvProfile(cfg.RunnerPath))
                {
                    string nvText;
                    int nvCode = CoreServices.NvProfileExitCode(cfg.RunnerPath, 8000, out nvText);
                    Console.WriteLine("NV_SHADER_HEAP=" + (nvCode == 0 ? "set" : nvCode == 2 ? "MISSING" : nvCode == 3 ? "n/a" : "unknown(" + nvCode + ")"));
                }
                var w = new StreamWriter(launchLog, false, Paths.Utf8NoBom); w.AutoFlush = true;
                object wl = new object();
                var done = new System.Threading.ManualResetEvent(false);
                int code = -1;
                Process lp;
                string err = CoreServices.LaunchGameWithCapture(cfg, lst, lpad,
                    delegate(string kind, string line) { lock (wl) { try { w.WriteLine(line); } catch { } } },
                    delegate(int c) { code = c; done.Set(); }, out lp);
                if (!string.IsNullOrEmpty(err) || lp == null) { Console.Error.WriteLine("LAUNCH_ERROR=" + err); w.Dispose(); return 2; }
                Console.WriteLine("LAUNCHED_PID=" + lp.Id);
                done.WaitOne();
                lock (wl) { w.Dispose(); }
                Console.WriteLine("EXIT_CODE=" + code);
                return 0;
            }

            if (doCheck || doPrint)
            {
                var st = CoreServices.ProbeSystem(cfg.RunnerPath);
                var padLayout = GamepadLayoutConfig.Load();
                if (doCheck)
                {
                    GamepadBridge.ProbeInitial();
                    GamepadSnapshot pad = GamepadBridge.Poll(padLayout);
                    string iR, oR, sT, cR;
                    cfg.GetResolutionInfo(out iR, out oR, out sT, out cR);
                    string padSummary = (pad != null && pad.Connected)
                        ? string.Format(CultureInfo.InvariantCulture, "{0} ({1}, style={2})", pad.DeviceName, pad.Backend, pad.DetectedStyle)
                        : "None";
                    var mods = CoreServices.DiscoverMods(cfg);
                    var rts = RuntimeManager.InspectAll(cfg);
                    int rtOk = 0, rtMissing = 0;
                    for (int ri = 0; ri < rts.Count; ri++)
                    {
                        if (rts[ri].State == RuntimeState.Missing) rtMissing++;
                        else rtOk++;
                    }

                    Console.WriteLine("App         : " + LauncherName + " v" + Updater.Version + " (" + Publisher + ")");
                    Console.WriteLine("Language    : " + cfg.Language);
                    Console.WriteLine("Repo        : " + Paths.RepoRoot);
                    Console.WriteLine("GameDir     : " + cfg.GameDir + " (exists=" + File.Exists(System.IO.Path.Combine(cfg.GameDir, "game_scarlett_master.exe")) + ")");
                    Console.WriteLine("Runner      : " + cfg.RunnerPath);
                    Console.WriteLine("Console     : " + cfg.Console + " (" + iR + " -> " + oR + ")");
                    Console.WriteLine("DLSS        : " + cfg.DlssMode + " (preset=" + (string.IsNullOrEmpty(cfg.DlssPreset) ? "default" : cfg.DlssPreset) + ", int8=" + cfg.DlssInt8 + ")");
                    Console.WriteLine("PerfMode    : " + cfg.PerfMode);
                    Console.WriteLine("NVIDIA DLSS : " + (string.IsNullOrEmpty(st.StreamlineDir) ? "MISSING" : st.StreamlineDir));
                    Console.WriteLine("AMD FSR 3   : " + (string.IsNullOrEmpty(st.FidelityFxDir) ? "MISSING" : st.FidelityFxDir));
                    Console.WriteLine("Runtimes    : " + rtOk + "/" + rts.Count + " verified (" + rtMissing + " missing)");
                    Console.WriteLine("NV Heap     : " + st.NvHeapText);
                    Console.WriteLine("Gamepad     : " + padSummary);
                    Console.WriteLine("DataDir     : " + Paths.DataDir);
                    Console.WriteLine("TitleIni    : " + Paths.TitleSettingsFile);
                    Console.WriteLine("FirstPerson : " + (cfg.FirstPerson ? "on" : "off"));
                    Console.WriteLine("PostFX      : motion_blur=" + (cfg.MotionBlur ? "on" : "off")
                        + " dof=" + (cfg.DepthOfField ? "on" : "off")
                        + " vignette=" + (cfg.Vignette ? "on" : "off")
                        + " aim_vignette=" + (cfg.AimVignette ? "on" : "off")
                        + " dark_edges=" + (cfg.DarkEdges ? "on" : "off")
                        + " heat_haze=" + (cfg.HeatHaze ? "on" : "off"));
                    Console.WriteLine("Mods        : " + (cfg.ModsDisabled ? "disabled (GARUDA_NO_MODS=1)" : "enabled")
                        + " (count=" + mods.Count + ", dirs=" + string.Join("; ", CoreServices.GetModSearchDirs(cfg).ToArray()) + ")");
                    Console.WriteLine("SettingsTxt : " + Paths.SettingsFile);
                    Console.WriteLine("BindingsIni : " + Paths.BindingsFile);
                    GamepadBridge.Shutdown();
                    return 0;
                }
                Console.WriteLine("LANG=" + cfg.Language);
                Console.WriteLine("RUNNER=" + cfg.RunnerPath);
                string resolvedCache = CoreServices.GetCacheDir(cfg);
                string cacheBus;
                var cacheMedia = StorageProbe.DetectDriveMedia(resolvedCache, out cacheBus);
                var cpuProf = CoreServices.DetectCpuPrecompileProfile(cfg);
                Console.WriteLine("CACHE=" + resolvedCache);
                Console.WriteLine("CACHE_DRIVE=" + cacheMedia.ToString().ToUpperInvariant() + (string.IsNullOrEmpty(cacheBus) ? "" : " (" + cacheBus + ")"));
                Console.WriteLine("PRECOMPILE_CPU=" + cpuProf.CpuName + " (" + cpuProf.PhysicalCores + "C/" + cpuProf.LogicalThreads + "T) JOBS=" + cpuProf.RecommendedJobs);
                Console.WriteLine("DATA_DIR=" + Paths.DataDir);
                Console.WriteLine("SETTINGS_INI=" + Paths.TitleSettingsFile);
                Console.WriteLine("PERF_MODE=" + cfg.PerfMode);
                Console.WriteLine("HIGH_PRIO=" + cfg.HighPriority);
                Console.WriteLine("ARGS=" + CoreServices.BuildArgsString(cfg, padLayout));
                if (AmerBackend.IsAmer(cfg.RunnerPath))
                {
                    Console.WriteLine("ENGINE=AMER");
                    foreach (var kv in AmerBackend.BuildEnv(cfg, st, false).OrderBy(x => x.Key, StringComparer.Ordinal))
                        Console.WriteLine("ENV " + kv.Key + "=" + kv.Value);
                    foreach (var kv in AmerBackend.PictureValues(cfg).OrderBy(x => x.Key, StringComparer.Ordinal))
                        Console.WriteLine("INI picture." + kv.Key + "=" + kv.Value);
                }
                return 0;
            }

            // Palette before anything touches Theme (its brushes are made once, from the palette in force)
            ThemePalette.Current = ThemePalette.Normalize(string.IsNullOrEmpty(paletteOverride) ? cfg.LauncherPalette : paletteOverride);
            if (string.IsNullOrEmpty(shotDir) && cfg.LauncherSplash) GarudaSplash.Show(cfg.Language);
            var app = new Application();
            app.Resources = Theme.BuildResources();
            var win = new MainWindow(cfg, shotDir);
            app.Run(win);
            return 0;
        }
    }

    internal static class Theme
    {
        internal static BitmapImage LoadLauncherBitmap(string path)
        {
            using (var stream = File.OpenRead(path))
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = stream;
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
        }

        // Every colour passes through the chosen palette (ThemePalette: Whiskey "Aged Barrel" by default, "Garuda Klasik"
        // = these original values unchanged, or the light "Parchment"). Raw* keeps a colour as written (brand marks).
        public static SolidColorBrush B(string hex)
        {
            var b = new SolidColorBrush(C(hex));
            b.Freeze();
            return b;
        }

        public static Color C(string hex) { return ThemePalette.Map(RawC(hex)); }

        public static Color RawC(string hex) { return (Color)ColorConverter.ConvertFromString(hex); }

        public static SolidColorBrush Raw(string hex)
        {
            var b = new SolidColorBrush(RawC(hex));
            b.Freeze();
            return b;
        }

        /// <summary>A colour mixed toward white (text on see-through glass stays readable over a bright backdrop).</summary>
        public static SolidColorBrush Lighten(SolidColorBrush b, double t)
        {
            Color c = b.Color;
            var o = new SolidColorBrush(Color.FromArgb(c.A,
                (byte)(c.R + (255 - c.R) * t), (byte)(c.G + (255 - c.G) * t), (byte)(c.B + (255 - c.B) * t)));
            o.Freeze();
            return o;
        }

        /// <summary>A hex colour as the palette shows it, for XAML strings.</summary>
        public static string Hex(string hex) { return ThemePalette.Hex(C(hex)); }

        public static string MapXamlColors(string xaml)
        {
            if (ThemePalette.IsClassic) return xaml;
            return System.Text.RegularExpressions.Regex.Replace(xaml, "#[0-9A-Fa-f]{8}\\b|#[0-9A-Fa-f]{6}\\b", delegate(System.Text.RegularExpressions.Match m) { return Hex(m.Value); });
        }

        public static readonly SolidColorBrush BgDeep = B("#0B111E");
        public static readonly SolidColorBrush BgFrame = B("#FF070B14");
        public static readonly SolidColorBrush BgPage = B("#FF0F1727");
        public static readonly SolidColorBrush BgRaise = B("#FF1A2540");
        public static readonly SolidColorBrush LineFrame = B("#FF1B2538");
        public static readonly SolidColorBrush BgSidebar = B("#F2111827");
        public static readonly SolidColorBrush BgTitle = B("#FA0E1523");
        public static readonly SolidColorBrush BgCard = B("#E6151E30");
        public static readonly SolidColorBrush BgCardAlt = B("#F01C2840");
        public static readonly SolidColorBrush BgInput = B("#FF101827");
        public static readonly SolidColorBrush BorderCard = B("#FF283854");
        public static readonly SolidColorBrush BorderHover = B("#FF46608A");
        public static readonly SolidColorBrush BorderGlow = B("#FF38BDF8");
        public static readonly SolidColorBrush TextPri = B("#FFF1F5F9");
        public static readonly SolidColorBrush TextSec = B("#FF94A3B8");
        public static readonly SolidColorBrush TextMuted = B("#FF64748B");
        public static readonly SolidColorBrush AccentCyan = B("#FF38BDF8");
        public static readonly SolidColorBrush AccentPink = B("#FFF43F5E");
        public static readonly SolidColorBrush AccentPurple = B("#FFA855F7");
        public static readonly SolidColorBrush AccentGreen = B("#FF22C55E");
        public static readonly SolidColorBrush AccentAmber = B("#FFF59E0B");
        public static readonly SolidColorBrush AccentRed = B("#FFEF4444");

        /// <summary>GARUDA's own pink-purple-cyan stripe, always (logo frame).</summary>
        public static LinearGradientBrush BrandStripe()
        {
            var g = new LinearGradientBrush();
            g.StartPoint = new Point(0, 0.5);
            g.EndPoint = new Point(1, 0.5);
            g.GradientStops.Add(new GradientStop(RawC("#FFF43F5E"), 0.0));
            g.GradientStops.Add(new GradientStop(RawC("#FFA855F7"), 0.5));
            g.GradientStops.Add(new GradientStop(RawC("#FF38BDF8"), 1.0));
            g.Freeze();
            return g;
        }

        /// <summary>GARUDA's own rose gradient for the publisher badge.</summary>
        public static LinearGradientBrush BrandGrad()
        {
            var g = new LinearGradientBrush(RawC("#FFE11D48"), RawC("#FFF43F5E"), new Point(0, 0), new Point(1, 1));
            g.Freeze();
            return g;
        }

        /// <summary>Background of the active rail item: Whiskey's accent tint, or GARUDA's raised navy.</summary>
        public static Brush NavActiveBg()
        {
            if (ThemePalette.IsClassic) return BgRaise;
            if (ThemePalette.IsGlass)
            {
                var gl = new LinearGradientBrush(RawC("#3AE0283E"), RawC("#10E0283E"), new Point(0, 0.5), new Point(1, 0.5));
                gl.Freeze();
                return gl;
            }
            return Raw(ThemePalette.IsLight ? "#24A65C14" : "#2EC87A2B");
        }

        /// <summary>Liquid-glass card fill: smoked translucent surface with a faint top-left sheen. Plain gradient
        /// brushes only (no blur effect), so it costs nothing extra to draw.</summary>
        public static Brush GlassFill()
        {
            var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
            g.GradientStops.Add(new GradientStop(RawC("#30FFE8EC"), 0.0));     // frosted sheen, top-left
            g.GradientStops.Add(new GradientStop(RawC("#5C2A181D"), 0.30));
            g.GradientStops.Add(new GradientStop(RawC("#661A0F13"), 0.70));
            g.GradientStops.Add(new GradientStop(RawC("#70120A0D"), 1.0));
            g.Freeze();
            return g;
        }

        /// <summary>Liquid-glass rim: bright specular top edge fading to a faint red underglow.</summary>
        public static Brush GlassRim()
        {
            var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            g.GradientStops.Add(new GradientStop(RawC("#99FFFFFF"), 0.0));
            g.GradientStops.Add(new GradientStop(RawC("#2EFFFFFF"), 0.25));
            g.GradientStops.Add(new GradientStop(RawC("#14FFFFFF"), 0.7));
            g.GradientStops.Add(new GradientStop(RawC("#59E0283E"), 1.0));
            g.Freeze();
            return g;
        }

        public static LinearGradientBrush NeonStripe()
        {
            if (ThemePalette.IsGlass)
            {
                // Garuda red with a gold heart (Garuda Pancasila colours)
                var r = new LinearGradientBrush();
                r.StartPoint = new Point(0, 0.5);
                r.EndPoint = new Point(1, 0.5);
                r.GradientStops.Add(new GradientStop(RawC("#FFB3122A"), 0.0));
                r.GradientStops.Add(new GradientStop(RawC("#FFE0283E"), 0.35));
                r.GradientStops.Add(new GradientStop(RawC("#FFE9B949"), 0.5));
                r.GradientStops.Add(new GradientStop(RawC("#FFE0283E"), 0.65));
                r.GradientStops.Add(new GradientStop(RawC("#FFB3122A"), 1.0));
                r.Freeze();
                return r;
            }
            if (!ThemePalette.IsClassic)
            {
                string a = ThemePalette.IsLight ? "#FFA65C14" : "#FFC87A2B", b = ThemePalette.IsLight ? "#FFC0701F" : "#FFDB8C3B";
                var w = new LinearGradientBrush();
                w.StartPoint = new Point(0, 0.5);
                w.EndPoint = new Point(1, 0.5);
                w.GradientStops.Add(new GradientStop(RawC(a), 0.0));
                w.GradientStops.Add(new GradientStop(RawC(b), 0.5));
                w.GradientStops.Add(new GradientStop(RawC(a), 1.0));
                w.Freeze();
                return w;
            }
            var g = new LinearGradientBrush();
            g.StartPoint = new Point(0, 0.5);
            g.EndPoint = new Point(1, 0.5);
            g.GradientStops.Add(new GradientStop(C("#FFF43F5E"), 0.0));
            g.GradientStops.Add(new GradientStop(C("#FFA855F7"), 0.5));
            g.GradientStops.Add(new GradientStop(C("#FF38BDF8"), 1.0));
            g.Freeze();
            return g;
        }

        public static LinearGradientBrush PlayGrad()
        {
            if (ThemePalette.IsGlass)
            {
                // Glossy crimson: a lighter top band over the Garuda red (liquid-glass button, no effect needed)
                var r = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
                r.GradientStops.Add(new GradientStop(RawC("#FFF0566A"), 0.0));
                r.GradientStops.Add(new GradientStop(RawC("#FFE0283E"), 0.48));
                r.GradientStops.Add(new GradientStop(RawC("#FFC4162E"), 0.52));
                r.GradientStops.Add(new GradientStop(RawC("#FFA8102A"), 1.0));
                r.Freeze();
                return r;
            }
            if (!ThemePalette.IsClassic)
            {
                var w = ThemePalette.IsLight
                    ? new LinearGradientBrush(RawC("#FFA65C14"), RawC("#FFBF6E1E"), new Point(0, 0), new Point(1, 1))
                    : new LinearGradientBrush(RawC("#FFC87A2B"), RawC("#FFDB8C3B"), new Point(0, 0), new Point(1, 1));
                w.Freeze();
                return w;
            }
            var g = new LinearGradientBrush(C("#FFE11D48"), C("#FFF43F5E"), new Point(0, 0), new Point(1, 1));
            g.Freeze();
            return g;
        }

        public static LinearGradientBrush BlueGrad()
        {
            if (ThemePalette.IsGlass)
            {
                var r = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
                r.GradientStops.Add(new GradientStop(RawC("#E6532430"), 0.0));
                r.GradientStops.Add(new GradientStop(RawC("#E63E1820"), 0.5));
                r.GradientStops.Add(new GradientStop(RawC("#E6331419"), 1.0));
                r.Freeze();
                return r;
            }
            if (!ThemePalette.IsClassic)
            {
                var w = ThemePalette.IsLight
                    ? new LinearGradientBrush(RawC("#FF5E554B"), RawC("#FF746A5E"), new Point(0, 0), new Point(1, 1))
                    : new LinearGradientBrush(RawC("#FF7A4A1E"), RawC("#FF96602A"), new Point(0, 0), new Point(1, 1));
                w.Freeze();
                return w;
            }
            var g = new LinearGradientBrush(C("#FF0284C7"), C("#FF2563EB"), new Point(0, 0), new Point(1, 1));
            g.Freeze();
            return g;
        }

        public static ResourceDictionary BuildResources()
        {
            const string xaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style x:Key='DarkToggle' TargetType='CheckBox'>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='VerticalAlignment' Value='Center'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='CheckBox'>
          <Border x:Name='track' Width='42' Height='22' CornerRadius='11' Background='#2B3950' BorderBrush='#475569' BorderThickness='1'>
            <Ellipse x:Name='knob' Width='16' Height='16' Fill='#CBD5E1' HorizontalAlignment='Left' Margin='2,0,0,0'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsChecked' Value='True'>
              <Setter TargetName='track' Property='Background' Value='#0EA5E9'/>
              <Setter TargetName='track' Property='BorderBrush' Value='#38BDF8'/>
              <Setter TargetName='knob' Property='HorizontalAlignment' Value='Right'/>
              <Setter TargetName='knob' Property='Margin' Value='0,0,2,0'/>
              <Setter TargetName='knob' Property='Fill' Value='#FFFFFF'/>
            </Trigger>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='track' Property='BorderBrush' Value='#7DD3FC'/>
            </Trigger>
            <Trigger Property='IsKeyboardFocused' Value='True'>
              <Setter TargetName='track' Property='BorderBrush' Value='#38BDF8'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style TargetType='ComboBoxItem'>
    <Setter Property='Background' Value='#141D2E'/>
    <Setter Property='Foreground' Value='#F1F5F9'/>
    <Setter Property='Padding' Value='10,7'/>
    <Setter Property='FontSize' Value='12.5'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ComboBoxItem'>
          <Border x:Name='bd' Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}'>
            <ContentPresenter/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsHighlighted' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='#253552'/>
            </Trigger>
            <Trigger Property='IsSelected' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='#0284C7'/>
              <Setter Property='Foreground' Value='#FFFFFF'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style TargetType='ComboBox'>
    <Setter Property='Foreground' Value='#F1F5F9'/>
    <Setter Property='Background' Value='#101827'/>
    <Setter Property='BorderBrush' Value='#304260'/>
    <Setter Property='BorderThickness' Value='1'/>
    <Setter Property='Padding' Value='10,6'/>
    <Setter Property='FontSize' Value='12.3'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='SnapsToDevicePixels' Value='True'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ComboBox'>
          <Grid>
            <ToggleButton x:Name='tb' Focusable='False'
                          IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'
                          Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}'>
              <ToggleButton.Template>
                <ControlTemplate TargetType='ToggleButton'>
                  <Border x:Name='bdr' CornerRadius='7' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}'>
                    <Grid>
                      <Grid.ColumnDefinitions>
                        <ColumnDefinition Width='*'/>
                        <ColumnDefinition Width='28'/>
                      </Grid.ColumnDefinitions>
                      <Path Grid.Column='1' Data='M 0 0 L 4.5 5 L 9 0' Stroke='#94A3B8' StrokeThickness='1.6' HorizontalAlignment='Center' VerticalAlignment='Center'/>
                    </Grid>
                  </Border>
                  <ControlTemplate.Triggers>
                    <Trigger Property='IsMouseOver' Value='True'>
                      <Setter TargetName='bdr' Property='BorderBrush' Value='#38BDF8'/>
                    </Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
              </ToggleButton.Template>
            </ToggleButton>
            <ContentPresenter Margin='10,0,30,0' VerticalAlignment='Center' HorizontalAlignment='Left' IsHitTestVisible='False'
                              Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'/>
            <Popup x:Name='PART_Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>
              <Border MinWidth='{TemplateBinding ActualWidth}' MaxHeight='300' Margin='0,3,0,0' CornerRadius='8'
                      Background='#141D2E' BorderBrush='#38BDF8' BorderThickness='1'>
                <ScrollViewer VerticalScrollBarVisibility='Auto'>
                  <StackPanel IsItemsHost='True'/>
                </ScrollViewer>
              </Border>
            </Popup>
          </Grid>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style TargetType='TextBox'>
    <Setter Property='Background' Value='#101827'/>
    <Setter Property='Foreground' Value='#F1F5F9'/>
    <Setter Property='CaretBrush' Value='#38BDF8'/>
    <Setter Property='BorderBrush' Value='#304260'/>
    <Setter Property='BorderThickness' Value='1'/>
    <Setter Property='Padding' Value='9,6'/>
    <Setter Property='FontSize' Value='12.3'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='TextBox'>
          <Border x:Name='bd' CornerRadius='7' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}'>
            <ScrollViewer x:Name='PART_ContentHost' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsKeyboardFocused' Value='True'>
              <Setter TargetName='bd' Property='BorderBrush' Value='#38BDF8'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key='OperationProgress' TargetType='ProgressBar'>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ProgressBar'>
          <Grid ClipToBounds='True'>
            <Border x:Name='PART_Track' CornerRadius='4' Background='{TemplateBinding Background}'/>
            <Border x:Name='PART_Indicator' HorizontalAlignment='Left' CornerRadius='4' Background='{TemplateBinding Foreground}'/>
            <Border x:Name='Pulse' CornerRadius='4' Visibility='Collapsed' Background='{TemplateBinding Foreground}'/>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property='IsIndeterminate' Value='True'>
              <Setter TargetName='PART_Indicator' Property='Visibility' Value='Collapsed'/>
              <Setter TargetName='Pulse' Property='Visibility' Value='Visible'/>
              <Trigger.EnterActions>
                <BeginStoryboard Name='PulseAnimation'>
                  <Storyboard>
                    <DoubleAnimation Storyboard.TargetName='Pulse' Storyboard.TargetProperty='Opacity'
                                     From='0.22' To='0.85' Duration='0:0:0.75' AutoReverse='True' RepeatBehavior='Forever'/>
                  </Storyboard>
                </BeginStoryboard>
              </Trigger.EnterActions>
              <Trigger.ExitActions>
                <RemoveStoryboard BeginStoryboardName='PulseAnimation'/>
              </Trigger.ExitActions>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style TargetType='ScrollBar'>
    <Setter Property='Width' Value='8'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ScrollBar'>
          <Grid Background='Transparent'>
            <Track x:Name='PART_Track' IsDirectionReversed='True'>
              <Track.Thumb>
                <Thumb>
                  <Thumb.Template>
                    <ControlTemplate TargetType='Thumb'>
                      <Border CornerRadius='4' Background='#475569' Margin='1'/>
                    </ControlTemplate>
                  </Thumb.Template>
                </Thumb>
              </Track.Thumb>
            </Track>
          </Grid>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
</ResourceDictionary>";
            return (ResourceDictionary)XamlReader.Parse(MapXamlColors(xaml));
        }
    }

    internal sealed class ComboOpt
    {
        public string Value;
        public string Label;
        public ComboOpt(string v, string l) { Value = v; Label = l; }
        public override string ToString() { return Label; }
    }

    internal sealed class NavTarget
    {
        public string Key;
        public FrameworkElement Element;
        public Action Activate;
    }

    internal sealed class FocusRingAdorner : Adorner
    {
        private static readonly Pen OuterPen;
        private static readonly Pen InnerPen;

        static FocusRingAdorner()
        {
            OuterPen = new Pen(Theme.B("#6638BDF8"), 4.0);
            OuterPen.Freeze();
            InnerPen = new Pen(Theme.AccentCyan, 2.0);
            InnerPen.Freeze();
        }

        public FocusRingAdorner(UIElement adornedElement) : base(adornedElement)
        {
            IsHitTestVisible = false;
        }

        protected override void OnRender(DrawingContext dc)
        {
            var fe = AdornedElement as FrameworkElement;
            if (fe == null) return;
            double w = fe.ActualWidth;
            double h = fe.ActualHeight;
            if (w <= 0 || h <= 0) return;
            var rect = new Rect(-2.5, -2.5, w + 5.0, h + 5.0);
            dc.DrawRoundedRectangle(null, OuterPen, rect, 9, 9);
            dc.DrawRoundedRectangle(null, InnerPen, rect, 9, 9);
        }
    }

    public sealed partial class MainWindow : Window
    {
        // Win32 WM_DEVICECHANGE & RegisterDeviceNotification
        private const int WM_DEVICECHANGE = 0x0219;
        private const int DBT_DEVICEARRIVAL = 0x8000;
        private const int DBT_DEVICEREMOVECOMPLETE = 0x8004;
        private const int DBT_DEVNODES_CHANGED = 0x0007;
        private const int DBT_DEVTYP_DEVICEINTERFACE = 5;
        private const uint DEVICE_NOTIFY_WINDOW_HANDLE = 0x00000000;
        private static readonly Guid GUID_DEVINTERFACE_HID = new Guid("4D1E55B2-F16F-11CF-88CB-001111000030");

        [StructLayout(LayoutKind.Sequential)]
        private struct DEV_BROADCAST_DEVICEINTERFACE
        {
            public int dbcc_size;
            public int dbcc_devicetype;
            public int dbcc_reserved;
            public Guid dbcc_classguid;
            public short dbcc_name;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr RegisterDeviceNotification(IntPtr hRecipient, IntPtr notificationFilter, uint flags);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnregisterDeviceNotification(IntPtr handle);

        private static readonly string[] TabOrder = new[] { "home", "settings", "mods", "runtimes", "console", "diagnostics", "tools" };
        private static readonly string[] SettingsSubTabOrder = new[] { "graphics", "upscaling", "controls", "paths", "advanced" };
        private const int MaxConsoleLogs = 2000;

        private sealed class ConsoleLogEntry
        {
            public string Timestamp;
            public string Level;   // "info" | "warn" | "error"
            public string Source;  // "OUT" | "ERR" | "SYS"
            public string Text;
        }

        private readonly LauncherConfig _cfg;
        private SystemStatus _sys;
        private GamepadLayoutConfig _padLayout;
        private GamepadSnapshot _lastPad;
        private string _effectiveUiMode = "keyboard";
        private string _effectiveGlyphStyleValue = "xbox";
        /// <summary>The pad glyph style in use; the icon renderer draws [Y]/[L1] badges in this style.</summary>
        private string _effectiveGlyphStyle
        {
            get { return _effectiveGlyphStyleValue; }
            set { _effectiveGlyphStyleValue = value; UiIcons.PadStyle = value ?? "xbox"; }
        }
        private string _activeTab = "home";
        private string _settingsSubTab = "graphics";
        private readonly string _shotDir;

        // Runtimes state (read-only inspected)
        private List<RuntimePackageStatus> _runtimes = new List<RuntimePackageStatus>();
        private bool _runtimesChecked = false;
        private bool _runtimeBusy = false;
        private string _runtimeBusyId = "";
        private int _runtimeInstallTotal;
        private readonly Dictionary<string, bool> _runtimeInstallResults = new Dictionary<string, bool>();
        private RuntimeInstallStage _runtimeInstallStage;
        private TextBlock _runtimePhaseText;

        // Active process & Console state
        private Process _activeProcess = null;
        private string _activeKind = ""; // "" | "play" | "shaders"
        private DateTime _activeStartUtc = DateTime.MinValue;
        private bool _lastRunFailed = false;
        private DispatcherTimer _statusTickTimer = null;
        private readonly object _logLock = new object();
        private readonly List<ConsoleLogEntry> _consoleLogs = new List<ConsoleLogEntry>();
        private string _consoleFilter = "all"; // "all" | "info" | "warn" | "error"

        // Shader cache inspection & live Precompile UI state
        private ShaderCacheInfo _cacheInfo = null;
        private string _precompileCpuSummary = "";
        private string _precompilePhaseText = "";
        private string _precompileSummaryText = "";
        private bool _precompileFinished = false;
        private bool _precompileOk = true;
        private int _precompileFilesScanned = 0;
        private int _precompileUniqueFound = 0;
        private int _precompileDone = 0;
        private int _precompileTotal = 0;
        private int _precompileCachedHits = 0;
        private int _precompileNewTranslated = 0;
        private int _precompilePipesReused = 0;
        private int _precompilePipesCreated = 0;
        private Border _precompileCard = null;
        private TextBlock _precompileCpuTxt = null;
        private TextBlock _precompilePhaseTxt = null;
        private TextBlock _precompileDetailTxt = null;
        private ProgressBar _precompileBar = null;
        private Button _precompileCancelBtn = null;
        private string _consoleSearch = "";
        private bool _consoleAutoScroll = true;
        private StackPanel _consoleOutputPanel = null;
        private ScrollViewer _consoleScroll = null;
        private TextBlock _consoleCountAll = null;
        private TextBlock _consoleCountInfo = null;
        private TextBlock _consoleCountWarn = null;
        private TextBlock _consoleCountError = null;

        // Bindings & Pad Mapping
        private readonly List<BindingItem> _bindings;
        private double _sensitivity = 0.135;
        private BindingItem _listeningItem = null;
        private bool _listeningAppend = false;
        private int _padCaptureSlot = -1;
        private uint _prevCaptureRawMask = 0;
        private bool _layoutEditMode = false;
        private bool _pendingUiRebuild = false;

        private TextBlock _listenBanner = null;
        private TextBlock _conflictBanner = null;
        private TextBlock _xinputBanner = null;
        private TextBlock _padCaptureBanner = null;
        private TextBlock _padEnvPreview = null;
        private ControllerCanvas _controllerCanvas = null;
        private readonly Dictionary<string, TextBlock> _rowValTexts = new Dictionary<string, TextBlock>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Border> _rowBorders = new Dictionary<string, Border>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<int, Border> _padSlotBorders = new Dictionary<int, Border>();
        private readonly Dictionary<int, TextBlock> _padSlotTexts = new Dictionary<int, TextBlock>();

        // Polling & Device Hot-Plug
        private DispatcherTimer _padTimer = null;
        private IntPtr _devNotifyHandle = IntPtr.Zero;
        private HwndSource _hwndSource = null;

        // Joystick UI Navigation
        private readonly List<NavTarget> _navTargets = new List<NavTarget>();
        private readonly List<ComboBox> _tabCombos = new List<ComboBox>();
        private ComboBox _openCombo = null;
        private int _navIndex = -1;
        private string _savedNavKey = null;
        private FocusRingAdorner _focusAdorner = null;
        private FrameworkElement _adornedElement = null;
        private ushort _prevNavButtons = 0;
        private int _prevNavDir = 0;
        private DateTime _navRepeatAt = DateTime.MaxValue;

        // Shell refs
        private ContentControl _pageHost;
        private ScrollViewer _activeScroll;
        private StackPanel _navPanel;
        private TextBlock _subTitleLbl;
        private TextBlock _langFooterLbl;
        private Border _sidebarInputBadge;
        private TextBlock _sidebarInputText;
        private TextBlock _sidebarDeviceSub;
        private StackPanel _sidebarGlyphBox;
        private TextBlock _sidebarGlyphLbl;
        private ComboBox _sidebarGlyphCombo;
        private TextBlock _sidebarNavHint;
        private TextBlock _statusBarTxt;
        private TextBlock _statusHintTxt;
        private Border _statusBar;
        private System.Windows.Shapes.Ellipse _bottomStatusDot;
        private Button _bottomShadersBtn;
        private Button _bottomPlayBtn;
        private ComboBox _langCombo;
        private bool _suppressEvents = false;
        private TextBox _nvOutBox = null;

        public MainWindow(LauncherConfig cfg, string shotDir)
        {
            _cfg = cfg;
            _shotDir = shotDir;
            bool freshInstall = !File.Exists(Paths.SettingsFile);   // Auto Setting applies its recommendation on a first run only
            GarudaSplash.SetStatus(T("splash_gpu"));
            _sys = CoreServices.ProbeSystem(_cfg.RunnerPath);
            GarudaSplash.SetStatus(T("splash_rt"));
            _runtimes = RuntimeManager.InspectAll(_cfg);
            _runtimesChecked = true;
            _bindings = BindingsStore.CreateDefaults();
            BindingsStore.Load(_bindings, out _sensitivity);
            if (string.IsNullOrEmpty(shotDir)) CachePrefetch.StartBackground(CoreServices.GetCacheDir(_cfg));
            RefreshShaderCacheInfoAsync();
            DriverCacheSync.Finished += OnDriverCacheSyncFinished;
            if (string.IsNullOrEmpty(shotDir)) DriverCacheSync.StartBackground(_cfg.RunnerPath);   // the GPU may have changed identity since the last start
            StartAutoTune(!string.IsNullOrEmpty(shotDir), freshInstall);
            StartUpdateCheck(!string.IsNullOrEmpty(shotDir));   // GitHub releases: check, and install in the release package   // anti-stutter checks + automatic fix (Auto Setting page)

            // Synchronous frame-0 game controller probe & mode resolution before BuildShell / SwitchTab
            GamepadBridge.ProbeInitial();
            _padLayout = GamepadLayoutConfig.Load();
            _lastPad = GamepadBridge.Poll(_padLayout);
            _effectiveUiMode = GamepadBridge.ResolveEffectiveUiMode(_cfg, _lastPad);
            _effectiveGlyphStyle = GamepadBridge.ResolveEffectiveGlyphStyle(_cfg, _padLayout, _lastPad);

            string customHome = Environment.GetEnvironmentVariable("GARUDA_LAUNCHER_HOME");
            string profileSuffix = "";
            if (!string.IsNullOrWhiteSpace(customHome))
            {
                string leaf = System.IO.Path.GetFileName(customHome.Trim().Trim('"').TrimEnd('\\', '/'));
                if (!string.IsNullOrWhiteSpace(leaf)) profileSuffix = " [" + leaf + "]";
            }
            Title = Program.LauncherName + " v" + Updater.Version + profileSuffix + " | " + Program.Publisher;
            var work = SystemParameters.WorkArea;
            Width = Math.Min(1320, Math.Max(980, work.Width * 0.90));
            Height = Math.Min(840, Math.Max(620, work.Height * 0.90));
            MinWidth = 940;
            MinHeight = 600;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = false;
            ResizeMode = ResizeMode.CanResizeWithGrip;
            Background = Theme.BgDeep;
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI, Arial");
            UseLayoutRounding = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

            string ico = System.IO.Path.Combine(Paths.AssetsDir, "garuda-launcher.ico");
            if (File.Exists(ico))
            {
                try { Icon = Theme.LoadLauncherBitmap(ico); } catch { }
            }

            GarudaSplash.SetStatus(T("splash_ui"));
            Content = BuildShell();
            ContentRendered += delegate
            {
                GarudaSplash.Close();
                try { Activate(); } catch { }
                if (string.IsNullOrEmpty(_shotDir)) ShowInstalledUpdateNotes();
            };
            PreviewKeyDown += OnGlobalKeyDown;
            PreviewMouseDown += OnGlobalMouseDown;
            PreviewMouseWheel += OnGlobalMouseWheel;
            Closed += OnWindowClosed;

            _padTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            _padTimer.Tick += OnPadTick;
            _padTimer.Start();

            _statusTickTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _statusTickTimer.Tick += delegate
            {
                if (_activeTab == "diagnostics" || IsProcessRunning()) SampleLiveVramTick();
                if (IsProcessRunning() && _activeKind == "shaders") UpdatePrecompileUiLive();
                UpdateBottomActionBar();
            };
            _statusTickTimer.Start();

            SwitchTab("home");
            UpdateInputShellChrome();
            UpdateBottomActionBar();

            if (!string.IsNullOrEmpty(_shotDir))
            {
                Loaded += delegate { CaptureScreenshotsAndExit(); };
            }
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            try
            {
                var helper = new WindowInteropHelper(this);
                IntPtr hwnd = helper.Handle;
                if (hwnd != IntPtr.Zero)
                {
                    _hwndSource = HwndSource.FromHwnd(hwnd);
                    if (_hwndSource != null) _hwndSource.AddHook(WndProc);

                    var filter = new DEV_BROADCAST_DEVICEINTERFACE();
                    filter.dbcc_size = Marshal.SizeOf(typeof(DEV_BROADCAST_DEVICEINTERFACE));
                    filter.dbcc_devicetype = DBT_DEVTYP_DEVICEINTERFACE;
                    filter.dbcc_classguid = GUID_DEVINTERFACE_HID;

                    IntPtr ptr = Marshal.AllocHGlobal(filter.dbcc_size);
                    try
                    {
                        Marshal.StructureToPtr(filter, ptr, false);
                        _devNotifyHandle = RegisterDeviceNotification(hwnd, ptr, DEVICE_NOTIFY_WINDOW_HANDLE);
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(ptr);
                    }
                }
            }
            catch { }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_DEVICECHANGE)
            {
                int wp = wParam.ToInt32();
                if (wp == DBT_DEVICEARRIVAL || wp == DBT_DEVICEREMOVECOMPLETE || wp == DBT_DEVNODES_CHANGED)
                {
                    GamepadBridge.InvalidateDeviceCache();
                    Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate
                    {
                        PollAndApplyHotplug(false);
                    }));
                }
            }
            return IntPtr.Zero;
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (_updateState == "installing")
            {
                e.Cancel = true;
                SetStatus(T("upd_installing"), Theme.AccentCyan);
            }
            base.OnClosing(e);
        }

        private void OnWindowClosed(object sender, EventArgs e)
        {
            if (_padTimer != null)
            {
                try { _padTimer.Stop(); } catch { }
            }
            if (_statusTickTimer != null)
            {
                try { _statusTickTimer.Stop(); } catch { }
            }
            if (_devNotifyHandle != IntPtr.Zero)
            {
                try { UnregisterDeviceNotification(_devNotifyHandle); } catch { }
                _devNotifyHandle = IntPtr.Zero;
            }
            if (_hwndSource != null)
            {
                try { _hwndSource.RemoveHook(WndProc); } catch { }
                _hwndSource = null;
            }
            GamepadBridge.Shutdown();
        }

        private bool IsControlsPageActive()
        {
            return _activeTab == "settings" && _settingsSubTab == "controls";
        }

        private int GetMissingRuntimeCount()
        {
            int missing = 0;
            if (_runtimes != null)
            {
                for (int i = 0; i < _runtimes.Count; i++)
                {
                    if (_runtimes[i].State == RuntimeState.Missing) missing++;
                }
            }
            return missing;
        }

        private int GetVerifiedRuntimeCount()
        {
            int ok = 0;
            if (_runtimes != null)
            {
                for (int i = 0; i < _runtimes.Count; i++)
                {
                    if (_runtimes[i].State != RuntimeState.Missing) ok++;
                }
            }
            return ok;
        }

        private bool IsProcessRunning()
        {
            if (_activeProcess == null) return false;
            try { return !_activeProcess.HasExited; }
            catch { return false; }
        }

        private void RefreshRuntimesReadOnly(bool rebuildUi)
        {
            _runtimes = RuntimeManager.InspectAll(_cfg);
            _runtimesChecked = true;
            _sys = CoreServices.ProbeSystem(_cfg.RunnerPath);
            RebuildNav();
            UpdateBottomActionBar();
            if (rebuildUi) SwitchTab(_activeTab);
        }

        private string T(string k) { return Strings.Get(_cfg.Language, k); }
        private string TF(string k, params object[] a) { return Strings.Fmt(_cfg.Language, k, a); }
        private bool IsGamepadUi() { return _effectiveUiMode == "gamepad"; }
        private string G(string key) { return GamepadBridge.GetGlyph(_effectiveGlyphStyle, key); }

        private string ActionLbl(string padKey, string text)
        {
            return IsGamepadUi() ? ("[" + G(padKey) + "]  " + text) : text;
        }

        private void SetStatus(string text, SolidColorBrush color)
        {
            if (_statusBarTxt == null) return;
            _statusBarTxt.Text = text;
            _statusBarTxt.Foreground = color ?? Theme.TextSec;
        }

        private string FormatStatusBarLeft()
        {
            string consoleName = (_cfg.Console == "series-s") ? "Xbox Series S" : (_cfg.Ps5Pro ? "PS5 Pro" : "Xbox Series X");
            string padPart;
            if (_lastPad != null && _lastPad.Connected)
                padPart = "🎮 " + _lastPad.DeviceName;
            else if (IsGamepadUi())
                padPart = "🎮 " + GetInputModeBadgeText();
            else
                padPart = "⌨ " + T("pad_km_mode");

            if (IsProcessRunning())
            {
                TimeSpan el = DateTime.UtcNow - _activeStartUtc;
                string dur = string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", (int)el.TotalMinutes, el.Seconds);
                if (_activeKind == "shaders")
                {
                    if (_precompileTotal > 0)
                    {
                        double pct = Math.Min(100.0, (_precompileDone * 100.0) / Math.Max(1, _precompileTotal));
                        return TF("st_bar_preloading_pct", pct, _precompileDone, _precompileTotal, dur);
                    }
                    return TF("st_bar_preloading", dur);
                }
                return TF("st_bar_running", dur);
            }
            if (_runtimeBusy) return T("st_bar_installing");
            if (_updateState == "installing") return T("upd_installing");
            if (_lastRunFailed) return T("st_bar_failed");

            bool gameOk = File.Exists(System.IO.Path.Combine(_cfg.GameDir ?? "", "game_scarlett_master.exe"));
            if (!gameOk) return T("st_bar_no_game") + "   •   " + consoleName + "   |   " + padPart;

            int missing = GetMissingRuntimeCount();
            string readyStr = (missing > 0) ? TF("st_bar_setup_missing", missing) : T("st_bar_ready");
            return readyStr + "   •   " + consoleName + " " + _cfg.GetShortResLabel() + "   |   " + padPart;
        }

        private void UpdateBottomActionBar()
        {
            bool running = IsProcessRunning();
            bool gameOk = File.Exists(System.IO.Path.Combine(_cfg.GameDir ?? "", "game_scarlett_master.exe"));
            int missing = GetMissingRuntimeCount();

            if (_bottomStatusDot != null)
            {
                if (running || _runtimeBusy) _bottomStatusDot.Fill = Theme.AccentCyan;
                else if (_lastRunFailed) _bottomStatusDot.Fill = Theme.AccentRed;
                else if (!gameOk || missing > 0) _bottomStatusDot.Fill = Theme.AccentAmber;
                else _bottomStatusDot.Fill = Theme.AccentGreen;
            }
            if (_statusBarTxt != null)
            {
                UiIcons.SetText(_statusBarTxt, FormatStatusBarLeft());
                _statusBarTxt.Foreground = running ? Theme.AccentCyan : (_lastRunFailed ? Theme.AccentRed : Theme.TextSec);
            }
            if (_bottomDiagPill != null)
            {
                _bottomDiagPill.Visibility = HasActiveDiagnostics() ? Visibility.Visible : Visibility.Collapsed;
            }
            if (_bottomShadersBtn != null)
            {
                bool isShaders = running && _activeKind == "shaders";
                _bottomShadersBtn.Content = UiIcons.Content(isShaders ? ("■  " + T("btn_cancel")) : ("◈  " + T("btn_prepare_shaders")));
                _bottomShadersBtn.IsEnabled = (!_runtimeBusy && _updateState != "installing" && (!running || isShaders));
            }
            if (_bottomPlayBtn != null)
            {
                bool isPlay = running && _activeKind == "play";
                if (running)
                {
                    _bottomPlayBtn.Content = UiIcons.Content("■  " + (isPlay ? T("btn_stop") : T("btn_cancel")));
                    _bottomPlayBtn.Background = new SolidColorBrush(Theme.C("#FFDC2626"));
                }
                else
                {
                    _bottomPlayBtn.Content = UiIcons.Content(ActionLbl("Y", "▶  " + T("btn_play")));
                    _bottomPlayBtn.Background = Theme.PlayGrad();
                }
                _bottomPlayBtn.IsEnabled = !_runtimeBusy && _updateState != "installing";
            }
        }

        private void AppendConsoleLog(string source, string text)
        {
            if (text == null) return;
            string low = text.ToLowerInvariant();
            string level = "info";
            if (source == "stderr" || low.IndexOf("[err]") >= 0 || low.IndexOf("error:") >= 0 ||
                low.IndexOf("fatal") >= 0 || low.IndexOf("panic") >= 0 || low.IndexOf("failed") >= 0)
                level = "error";
            else if (low.IndexOf("warn") >= 0 || low.IndexOf("missing") >= 0 || low.IndexOf("mismatch") >= 0 ||
                low.IndexOf("0x887a") >= 0)
                level = "warn";

            var entry = new ConsoleLogEntry
            {
                Timestamp = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
                Level = level,
                Source = (source == "stderr") ? "ERR" : ((source == "sys") ? "SYS" : "OUT"),
                Text = text
            };

            lock (_logLock)
            {
                _consoleLogs.Add(entry);
                if (_consoleLogs.Count > MaxConsoleLogs)
                    _consoleLogs.RemoveRange(0, _consoleLogs.Count - MaxConsoleLogs);
            }

            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate
            {
                if (_activeTab == "console" && _consoleOutputPanel != null)
                {
                    if (MatchesConsoleFilter(entry))
                    {
                        if (_consoleOutputPanel.Children.Count == 1 && _consoleOutputPanel.Children[0] is TextBlock &&
                            object.Equals(((TextBlock)_consoleOutputPanel.Children[0]).Tag, "empty"))
                        {
                            _consoleOutputPanel.Children.Clear();
                        }
                        _consoleOutputPanel.Children.Add(MakeConsoleRowElement(entry));
                        while (_consoleOutputPanel.Children.Count > MaxConsoleLogs)
                            _consoleOutputPanel.Children.RemoveAt(0);
                        if (_consoleAutoScroll && _consoleScroll != null)
                            _consoleScroll.ScrollToEnd();
                    }
                    UpdateConsoleCountLabels();
                }
            }));
        }

        private string GetInputModeBadgeText()
        {
            if (!IsGamepadUi()) return T("input_mode_km");
            if (_effectiveGlyphStyle == "playstation") return T("input_mode_ps");
            if (_effectiveGlyphStyle == "nintendo") return T("input_mode_nintendo");
            return T("input_mode_xbox");
        }

        private void UpdateInputShellChrome()
        {
            bool padUi = IsGamepadUi();
            bool padConnected = (_lastPad != null && _lastPad.Connected);

            if (_sidebarInputBadge != null && _sidebarInputText != null)
            {
                if (padUi)
                {
                    SolidColorBrush accent = (_effectiveGlyphStyle == "playstation")
                        ? Theme.AccentCyan
                        : ((_effectiveGlyphStyle == "nintendo") ? Theme.AccentPink : Theme.AccentGreen);
                    _sidebarInputBadge.BorderBrush = accent;
                    _sidebarInputBadge.Background = Theme.B(_effectiveGlyphStyle == "playstation" ? "#1E38BDF8" : (_effectiveGlyphStyle == "nintendo" ? "#1EF43F5E" : "#1E22C55E"));
                    UiIcons.SetText(_sidebarInputText, "🎮  " + GetInputModeBadgeText());
                    _sidebarInputText.Foreground = accent;
                }
                else
                {
                    _sidebarInputBadge.BorderBrush = Theme.BorderCard;
                    _sidebarInputBadge.Background = Theme.BgInput;
                    UiIcons.SetText(_sidebarInputText, "⌨  " + T("input_mode_km"));
                    _sidebarInputText.Foreground = Theme.TextSec;
                }
            }

            if (_sidebarDeviceSub != null)
            {
                if (padConnected)
                {
                    _sidebarDeviceSub.Text = TF("pad_connected_fmt", _lastPad.DeviceName, _lastPad.Backend);
                    _sidebarDeviceSub.Visibility = Visibility.Visible;
                }
                else
                {
                    _sidebarDeviceSub.Text = "";
                    _sidebarDeviceSub.Visibility = Visibility.Collapsed;
                }
            }

            if (_sidebarGlyphBox != null && _sidebarGlyphCombo != null)
            {
                _sidebarGlyphBox.Visibility = (padConnected || padUi) ? Visibility.Visible : Visibility.Collapsed;
                if (_sidebarGlyphLbl != null) _sidebarGlyphLbl.Text = T("sidebar_glyph_lbl");
                _suppressEvents = true;
                SelectCombo(_sidebarGlyphCombo, _padLayout.GlyphStyleMode);
                _suppressEvents = false;
            }

            if (_sidebarNavHint != null)
            {
                if (padUi)
                {
                    UiIcons.SetText(_sidebarNavHint, TF("nav_hint_pad", G("LB"), G("RB"), G("A"), G("B")));
                    _sidebarNavHint.Foreground = Theme.AccentCyan;
                }
                else
                {
                    UiIcons.SetText(_sidebarNavHint, T("nav_hint_km"));
                    _sidebarNavHint.Foreground = Theme.TextMuted;
                }
            }

            if (_statusBarTxt != null)
            {
                UiIcons.SetText(_statusBarTxt, FormatStatusBarLeft());
                _statusBarTxt.Foreground = Theme.TextSec;
            }

            if (_statusHintTxt != null)
            {
                if (padUi)
                {
                    UiIcons.SetText(_statusHintTxt, TF("status_hint_pad", G("LB"), G("RB"), G("Y"), G("X"), G("LT") + "/" + G("RT")));
                    _statusHintTxt.Foreground = Theme.AccentCyan;
                }
                else
                {
                    _statusHintTxt.Text = T("status_hint_km");
                    _statusHintTxt.Foreground = Theme.TextMuted;
                }
            }
            UpdateBottomActionBar();
        }

        private UIElement BuildShell()
        {
            // VODKA-style frame (title bar / rail / footer share one dark frame colour) around a lighter,
            // rounded page; GARUDA colours (navy + pink/purple/cyan neon) are kept.
            bool glass = ThemePalette.IsGlass;
            var root = new Grid { Background = glass ? (Brush)Theme.Raw("#FF0B0709") : Theme.BgFrame };
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(2) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(34) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(56) });
            string banner = System.IO.Path.Combine(Paths.AssetsDir, "garuda-launcher-banner.jpg");

            if (glass)
            {
                // Merah Garuda liquid glass: the banner and two light pools sit behind the WHOLE window, and the rail,
                // title bar, footer, page and cards are see-through panes over it. Static brushes only (no blur
                // effect), so the window costs no more to draw than before.
                var backdrop = new Grid { IsHitTestVisible = false };
                Grid.SetRowSpan(backdrop, 4);
                if (File.Exists(banner))
                {
                    try
                    {
                        var bimg = Theme.LoadLauncherBitmap(banner);
                        backdrop.Children.Add(new Image { Source = bimg, Stretch = Stretch.UniformToFill, Opacity = 0.62 });
                    }
                    catch { }
                }
                var shade = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
                shade.GradientStops.Add(new GradientStop(Theme.RawC("#C40B0709"), 0.0));
                shade.GradientStops.Add(new GradientStop(Theme.RawC("#A3120A0D"), 0.55));
                shade.GradientStops.Add(new GradientStop(Theme.RawC("#C00B0709"), 1.0));
                shade.Freeze();
                backdrop.Children.Add(new Border { Background = shade });
                var glowA = new RadialGradientBrush(Theme.RawC("#73E0283E"), Theme.RawC("#00E0283E"))
                { Center = new Point(0.88, 0.06), GradientOrigin = new Point(0.88, 0.06), RadiusX = 0.55, RadiusY = 0.7 };
                glowA.Freeze();
                var glowB = new RadialGradientBrush(Theme.RawC("#40E9B949"), Theme.RawC("#00E9B949"))
                { Center = new Point(0.12, 0.96), GradientOrigin = new Point(0.12, 0.96), RadiusX = 0.5, RadiusY = 0.6 };
                glowB.Freeze();
                var glowC = new RadialGradientBrush(Theme.RawC("#38B3122A"), Theme.RawC("#00B3122A"))
                { Center = new Point(0.45, 0.55), GradientOrigin = new Point(0.45, 0.55), RadiusX = 0.4, RadiusY = 0.45 };
                glowC.Freeze();
                backdrop.Children.Add(new Border { Background = glowA });
                backdrop.Children.Add(new Border { Background = glowB });
                backdrop.Children.Add(new Border { Background = glowC });
                root.Children.Add(backdrop);
            }

            // Neon stripe (GARUDA identity) across the very top of the frame
            var stripe = new Border { Background = Theme.NeonStripe() };
            Grid.SetRow(stripe, 0);
            root.Children.Add(stripe);

            // Main area: rail + page
            var body = new Grid();
            Grid.SetRow(body, 2);
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(212) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var pageFrame = new Border
            {
                Background = glass ? (Brush)Theme.Raw("#26140C0F") : Theme.BgPage, CornerRadius = new CornerRadius(14, 0, 0, 0),
                BorderBrush = glass ? (Brush)Theme.Raw("#2EFFFFFF") : Theme.LineFrame, BorderThickness = new Thickness(1, 1, 0, 0), ClipToBounds = true
            };
            Grid.SetColumn(pageFrame, 1);
            var pageGrid = new Grid();
            pageFrame.Child = pageGrid;

            if (!glass && File.Exists(banner))
            {
                try
                {
                    var bi = Theme.LoadLauncherBitmap(banner);
                    pageGrid.Children.Add(new Image { Source = bi, Stretch = Stretch.UniformToFill, Opacity = 0.10, IsHitTestVisible = false });
                    pageGrid.Children.Add(new Border
                    {
                        IsHitTestVisible = false,
                        Background = new LinearGradientBrush(Theme.C("#E00F1727"), Theme.C("#B8111B2E"), new Point(0, 0), new Point(1, 1))
                    });
                }
                catch { }
            }

            // Title bar: drag area + window buttons only (brand lives in the rail)
            var titleBar = new Grid { Background = glass ? (Brush)Theme.Raw("#8C0A0708") : Theme.BgFrame };
            Grid.SetRow(titleBar, 1);
            titleBar.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ClickCount == 2) ToggleMax();
                else try { DragMove(); } catch { }
            };
            titleBar.Children.Add(new TextBlock
            {
                Text = Program.LauncherName + " v" + Updater.Version + "  \u00B7  " + Program.Publisher, Foreground = Theme.TextMuted, FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(226, 0, 0, 0),
                TextTrimming = TextTrimming.CharacterEllipsis, IsHitTestVisible = false
            });
            var tRight = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            tRight.Children.Add(MakeWinBtn(UiIcons.ChromeMinimize, false, delegate { WindowState = WindowState.Minimized; }));
            _maxBtn = MakeWinBtn(WindowState == WindowState.Maximized ? UiIcons.ChromeRestore : UiIcons.ChromeMaximize, false, delegate { ToggleMax(); });
            tRight.Children.Add(_maxBtn);
            tRight.Children.Add(MakeWinBtn(UiIcons.ChromeClose, true, delegate { Close(); }));
            titleBar.Children.Add(tRight);
            root.Children.Add(titleBar);

            // Rail
            var sbBorder = new Border { Background = glass ? (Brush)Theme.Raw("#990A0708") : Theme.BgFrame };
            Grid.SetColumn(sbBorder, 0);
            var sbGrid = new Grid();
            sbGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            sbGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            sbGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var hdr = new StackPanel { Margin = new Thickness(22, 2, 14, 18) };
            string logoPath = System.IO.Path.Combine(Paths.AssetsDir, "garuda-launcher-logo.png");
            var brandRow = new StackPanel { Orientation = Orientation.Horizontal };
            if (File.Exists(logoPath))
            {
                try
                {
                    var tile = new Border
                    {
                        Width = 44, Height = 44, CornerRadius = new CornerRadius(9), ClipToBounds = true,
                        BorderBrush = Theme.BrandStripe(), BorderThickness = new Thickness(1.5),
                        Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center,
                        Background = new ImageBrush(Theme.LoadLauncherBitmap(logoPath)) { Stretch = Stretch.UniformToFill }
                    };
                    brandRow.Children.Add(tile);
                }
                catch { }
            }
            var wm = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            wm.Children.Add(new TextBlock
            {
                Text = "GARUDA", Foreground = Theme.TextPri, FontSize = 27, FontWeight = FontWeights.Black,
                FontStyle = FontStyles.Italic, FontStretch = FontStretches.Expanded, LineHeight = 26,
                LineStackingStrategy = LineStackingStrategy.BlockLineHeight
            });
            wm.Children.Add(new Border
            {
                Background = Theme.BrandGrad(), CornerRadius = new CornerRadius(4), Padding = new Thickness(6, 1, 7, 1),
                HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(1, 5, 0, 0),
                Child = new TextBlock { Text = Program.Publisher, Foreground = Brushes.White, FontSize = 10.5, FontWeight = FontWeights.ExtraBold }
            });
            brandRow.Children.Add(wm);
            hdr.Children.Add(brandRow);
            _subTitleLbl = new TextBlock
            {
                Text = T("app_sub"), Foreground = Theme.AccentCyan, FontSize = 10.3, Margin = new Thickness(0, 10, 0, 0),
                TextWrapping = TextWrapping.Wrap
            };
            hdr.Children.Add(_subTitleLbl);

            // Live Input Mode badge in sidebar
            var badgeStack = new StackPanel();
            _sidebarInputText = new TextBlock
            {
                FontSize = 11.0, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis
            };
            _sidebarDeviceSub = new TextBlock
            {
                FontSize = 9.5, Foreground = Theme.TextSec, TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 2, 0, 0), Visibility = Visibility.Collapsed
            };
            badgeStack.Children.Add(_sidebarInputText);
            badgeStack.Children.Add(_sidebarDeviceSub);
            _sidebarInputBadge = new Border
            {
                CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1),
                Padding = new Thickness(9, 6, 9, 6), Margin = new Thickness(0, 10, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Child = badgeStack
            };
            hdr.Children.Add(_sidebarInputBadge);
            sbGrid.Children.Add(hdr);

            // Nav items inside ScrollViewer
            var navScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
            Grid.SetRow(navScroll, 1);
            _navPanel = new StackPanel { Margin = new Thickness(12, 0, 12, 4) };
            RebuildNav();
            navScroll.Content = _navPanel;
            sbGrid.Children.Add(navScroll);

            // Footer: glyph toggle (when pad active) + nav hint + language picker
            var foot = new StackPanel { Margin = new Thickness(14, 6, 14, 12) };
            Grid.SetRow(foot, 2);

            _sidebarGlyphBox = new StackPanel { Margin = new Thickness(0, 0, 0, 8), Visibility = Visibility.Collapsed };
            _sidebarGlyphLbl = new TextBlock
            {
                Text = T("sidebar_glyph_lbl"), Foreground = Theme.TextMuted, FontSize = 10.2, Margin = new Thickness(2, 0, 0, 4)
            };
            _sidebarGlyphBox.Children.Add(_sidebarGlyphLbl);
            _sidebarGlyphCombo = new ComboBox { Height = 30 };
            _sidebarGlyphCombo.Items.Add(new ComboOpt("auto", T("glyph_auto")));
            _sidebarGlyphCombo.Items.Add(new ComboOpt("playstation", T("glyph_ps")));
            _sidebarGlyphCombo.Items.Add(new ComboOpt("xbox", T("glyph_xbox")));
            _sidebarGlyphCombo.Items.Add(new ComboOpt("nintendo", T("glyph_nintendo")));
            SelectCombo(_sidebarGlyphCombo, _padLayout.GlyphStyleMode);
            _sidebarGlyphCombo.SelectionChanged += delegate
            {
                if (_suppressEvents) return;
                var opt = _sidebarGlyphCombo.SelectedItem as ComboOpt;
                if (opt == null) return;
                ApplyGlyphStyleSelection(opt.Value);
            };
            _sidebarGlyphCombo.DropDownClosed += delegate
            {
                if (_openCombo == _sidebarGlyphCombo) _openCombo = null;
                if (_pendingUiRebuild && !IsUserBusyInUi())
                {
                    _pendingUiRebuild = false;
                    SwitchTab(_activeTab);
                }
            };
            _sidebarGlyphBox.Children.Add(_sidebarGlyphCombo);
            foot.Children.Add(_sidebarGlyphBox);

            _sidebarNavHint = new TextBlock
            {
                FontSize = 9.8, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, 0, 2, 8)
            };
            foot.Children.Add(_sidebarNavHint);

            _langFooterLbl = new TextBlock
            {
                Text = T("lang_footer"), Foreground = Theme.TextMuted, FontSize = 10.5,
                Margin = new Thickness(2, 0, 0, 4)
            };
            foot.Children.Add(_langFooterLbl);
            _langCombo = new ComboBox { Height = 32 };
            _langCombo.Items.Add(new ComboOpt("id", "Bahasa Indonesia (ID)"));
            _langCombo.Items.Add(new ComboOpt("en", "English (EN)"));
            SelectCombo(_langCombo, _cfg.Language);
            _langCombo.SelectionChanged += delegate
            {
                if (_suppressEvents) return;
                var opt = _langCombo.SelectedItem as ComboOpt;
                if (opt == null || opt.Value == _cfg.Language) return;
                _cfg.Language = opt.Value;
                CoreServices.WriteSettingsKeys(new Dictionary<string, string> { { "GARUDA_MENU_LANGUAGE", _cfg.Language } });
                RebuildLanguageDependentShell();
                UpdateInputShellChrome();
                if (IsUserBusyInUi()) _pendingUiRebuild = true;
                else SwitchTab(_activeTab);
                SetStatus(T("msg_saved"), Theme.AccentCyan);
            };
            _langCombo.DropDownClosed += delegate
            {
                if (_openCombo == _langCombo) _openCombo = null;
                if (_pendingUiRebuild && !IsUserBusyInUi())
                {
                    _pendingUiRebuild = false;
                    SwitchTab(_activeTab);
                }
            };
            foot.Children.Add(_langCombo);
            sbGrid.Children.Add(foot);
            sbBorder.Child = sbGrid;
            body.Children.Add(sbBorder);

            _pageHost = new ContentControl { Margin = new Thickness(0) };
            var adornerDeco = new AdornerDecorator { Child = _pageHost };
            pageGrid.Children.Add(adornerDeco);
            body.Children.Add(pageFrame);
            root.Children.Add(body);

            // Persistent Bottom Action Bar (Vodka-style Garuda footer)
            _statusBar = new Border
            {
                Background = ThemePalette.IsGlass ? (Brush)Theme.Raw("#A60A0708") : Theme.BgFrame,
                BorderBrush = ThemePalette.IsGlass ? (Brush)Theme.Raw("#24FFFFFF") : Theme.LineFrame,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(24, 0, 18, 0)
            };
            Grid.SetRow(_statusBar, 3);
            var sbDock = new Grid();
            sbDock.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            sbDock.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var leftInfo = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _bottomStatusDot = new System.Windows.Shapes.Ellipse
            {
                Width = 9, Height = 9, Fill = Theme.AccentGreen,
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 9, 0)
            };
            leftInfo.Children.Add(_bottomStatusDot);
            var txtStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            _statusBarTxt = new TextBlock
            {
                Text = FormatStatusBarLeft(),
                Foreground = Theme.TextSec, FontSize = 11.4, FontWeight = FontWeights.Medium,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            _statusHintTxt = new TextBlock
            {
                Foreground = Theme.TextMuted, FontSize = 10.0, Margin = new Thickness(0, 1, 0, 0),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            txtStack.Children.Add(_statusBarTxt);
            txtStack.Children.Add(_statusHintTxt);
            leftInfo.Children.Add(txtStack);
            sbDock.Children.Add(leftInfo);

            var rightActions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
            _bottomDiagPill = MakePill("⚠  " + T("diag_active_pill"), Theme.AccentAmber, "#22F59E0B");
            _bottomDiagPill.Margin = new Thickness(0, 0, 8, 0);
            _bottomDiagPill.Cursor = Cursors.Hand;
            _bottomDiagPill.Visibility = HasActiveDiagnostics() ? Visibility.Visible : Visibility.Collapsed;
            _bottomDiagPill.MouseLeftButtonUp += delegate { _diagSubTab = "gfx_diag"; SwitchTab("diagnostics"); };
            rightActions.Children.Add(_bottomDiagPill);

            _bottomShadersBtn = MakeGhostBtn("◈  " + T("btn_prepare_shaders"), 34, delegate
            {
                if (IsProcessRunning() && _activeKind == "shaders") StopActiveProcess();
                else StartPrepareShaders();
            });
            _bottomShadersBtn.Margin = new Thickness(0, 0, 8, 0);
            rightActions.Children.Add(_bottomShadersBtn);

            _bottomPlayBtn = MakeAccentBtn(ActionLbl("Y", "▶  " + T("btn_play")), Theme.PlayGrad(), "#FFFB7185", 34, delegate
            {
                DoLaunchOrStop();
            });
            _bottomPlayBtn.FontWeight = FontWeights.Bold;
            _bottomPlayBtn.Padding = new Thickness(26, 0, 26, 0);
            _bottomPlayBtn.Height = 38;
            _bottomPlayBtn.FontSize = 13.5;
            rightActions.Children.Add(_bottomPlayBtn);

            Grid.SetColumn(rightActions, 1);
            sbDock.Children.Add(rightActions);
            _statusBar.Child = sbDock;
            root.Children.Add(_statusBar);

            return root;
        }

        private void RebuildLanguageDependentShell()
        {
            _subTitleLbl.Text = T("app_sub");
            _langFooterLbl.Text = T("lang_footer");
            if (_sidebarGlyphCombo != null)
            {
                _suppressEvents = true;
                string cur = _padLayout.GlyphStyleMode;
                _sidebarGlyphCombo.Items.Clear();
                _sidebarGlyphCombo.Items.Add(new ComboOpt("auto", T("glyph_auto")));
                _sidebarGlyphCombo.Items.Add(new ComboOpt("playstation", T("glyph_ps")));
                _sidebarGlyphCombo.Items.Add(new ComboOpt("xbox", T("glyph_xbox")));
                _sidebarGlyphCombo.Items.Add(new ComboOpt("nintendo", T("glyph_nintendo")));
                SelectCombo(_sidebarGlyphCombo, cur);
                _suppressEvents = false;
            }
            RebuildNav();
        }

        private void ApplyGlyphStyleSelection(string mode)
        {
            _padLayout.GlyphStyleMode = mode;
            if (mode == "playstation" || mode == "xbox" || mode == "nintendo")
                _padLayout.GlyphStyle = mode;
            _padLayout.Save();
            _effectiveGlyphStyle = GamepadBridge.ResolveEffectiveGlyphStyle(_cfg, _padLayout, _lastPad);
            UpdateInputShellChrome();
            if (IsUserBusyInUi())
                _pendingUiRebuild = true;
            else
                SwitchTab(_activeTab);
            SetStatus(TF("msg_layout_saved", GamepadLayoutConfig.LayoutFilePath), Theme.AccentCyan);
        }

        private Button _maxBtn;

        private void ToggleMax()
        {
            WindowState = (WindowState == WindowState.Maximized) ? WindowState.Normal : WindowState.Maximized;
        }

        protected override void OnStateChanged(EventArgs e)
        {
            base.OnStateChanged(e);
            // The caption button shows what a click will do: restore when maximised, maximise otherwise.
            if (_maxBtn != null) _maxBtn.Content = (WindowState == WindowState.Maximized) ? UiIcons.ChromeRestore : UiIcons.ChromeMaximize;
        }

        private Button MakeWinBtn(string glyph, bool isClose, Action onClick)
        {
            var b = new Button
            {
                Content = glyph, Width = 46, Height = 38, Background = Brushes.Transparent,
                Foreground = Theme.TextSec, BorderThickness = new Thickness(0),
                FontFamily = UiIcons.Font, FontSize = 10, Cursor = Cursors.Hand,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            b.Template = BuildFlatBtnTemplate(isClose ? "#FFE11D48" : "#FF1E293B", 0);
            b.Click += delegate { onClick(); };
            return b;
        }

        private static ControlTemplate BuildFlatBtnTemplate(string hoverHex, double radius)
        {
            // Hover colour through the palette; the hover text turns white only on a dark hover (Parchment's light
            // hovers keep the dark ink).
            Color hc = Theme.C(hoverHex);
            string hoverFg = ThemePalette.Luma(hc) > 0.55 ? Theme.Hex("#FFF1F5F9") : "#FFFFFFFF";
            hoverHex = ThemePalette.Hex(hc);
            string x = string.Format(CultureInfo.InvariantCulture,
                "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>" +
                "<Border x:Name='bd' CornerRadius='{0}' Background='{{TemplateBinding Background}}' BorderBrush='{{TemplateBinding BorderBrush}}' BorderThickness='{{TemplateBinding BorderThickness}}' Padding='{{TemplateBinding Padding}}'>" +
                "<ContentPresenter HorizontalAlignment='{{TemplateBinding HorizontalContentAlignment}}' VerticalAlignment='{{TemplateBinding VerticalContentAlignment}}'/>" +
                "</Border><ControlTemplate.Triggers>" +
                "<Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bd' Property='Background' Value='{1}'/><Setter Property='Foreground' Value='{2}'/></Trigger>" +
                "<Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='bd' Property='BorderBrush' Value='{3}'/></Trigger>" +
                "</ControlTemplate.Triggers></ControlTemplate>",
                radius, hoverHex, hoverFg, Theme.Hex("#FF38BDF8"));
            return (ControlTemplate)XamlReader.Parse(x);
        }

        private Button MakeAccentBtn(string text, Brush bg, string hoverHex, double h, Action onClick)
        {
            var b = new Button
            {
                Content = UiIcons.Content(text), Height = h, Padding = new Thickness(18, 0, 18, 0),
                Background = bg, Foreground = Brushes.White, BorderThickness = new Thickness(0),
                FontSize = 12.5, FontWeight = FontWeights.SemiBold, Cursor = Cursors.Hand,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            b.Template = BuildFlatBtnTemplate(hoverHex, 8);
            b.Click += delegate { onClick(); };
            return b;
        }

        private Button MakeGhostBtn(string text, double h, Action onClick)
        {
            var b = new Button
            {
                Content = UiIcons.Content(text), Height = h, Padding = new Thickness(14, 0, 14, 0),
                Background = Theme.B("#FF1E293B"), Foreground = Theme.TextPri,
                BorderBrush = Theme.B("#FF334155"), BorderThickness = new Thickness(1),
                FontSize = 12, FontWeight = FontWeights.Medium, Cursor = Cursors.Hand,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            b.Template = BuildFlatBtnTemplate("#FF2E3F5B", 7);
            b.Click += delegate { onClick(); };
            return b;
        }

        private void RebuildNav()
        {
            _navPanel.Children.Clear();
            string[,] items = new string[,]
            {
                { "home", UiIcons.Home, "nav_home" },
                { "settings", UiIcons.Settings, "nav_settings" },
                { "mods", UiIcons.Puzzle, "nav_mods" },
                { "runtimes", UiIcons.Package, "nav_runtimes" },
                { "console", UiIcons.CommandPrompt, "nav_console" },
                { "diagnostics", UiIcons.Diagnostic, "nav_diag" },
                { "saves", UiIcons.Save, "nav_saves" },
                { "autotune", UiIcons.Speed, "nav_autotune" },
                { "tools", UiIcons.Repair, "nav_tools" },
                { "appearance", UiIcons.Color, "nav_appearance" }
            };
            int missingRuntimes = GetMissingRuntimeCount();
            bool procRunning = IsProcessRunning();

            for (int i = 0; i < items.GetLength(0); i++)
            {
                string id = items[i, 0];
                string icon = items[i, 1];
                string lbl = T(items[i, 2]);
                bool active = (id == _activeTab);

                var row = new Grid { Height = 42, Margin = new Thickness(0, 1.5, 0, 1.5), Cursor = Cursors.Hand, Focusable = true };
                var bg = new Border
                {
                    CornerRadius = new CornerRadius(8),
                    Background = active ? Theme.NavActiveBg() : Brushes.Transparent
                };
                row.Children.Add(bg);

                if (active)
                {
                    row.Children.Add(new Border
                    {
                        Width = ThemePalette.IsClassic ? 3 : 2, Height = ThemePalette.IsClassic ? 18 : 22, CornerRadius = new CornerRadius(2),
                        Background = Theme.NeonStripe(), HorizontalAlignment = HorizontalAlignment.Left,
                        VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 0)
                    });
                }

                var dock = new Grid { Margin = new Thickness(12, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
                dock.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
                dock.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                dock.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var icoTxt = new TextBlock
                {
                    Text = icon, FontFamily = UiIcons.Font, FontSize = 16,
                    VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left,
                    Foreground = active ? Theme.AccentCyan : Theme.TextSec
                };
                dock.Children.Add(icoTxt);

                var lblTxt = new TextBlock
                {
                    Text = lbl, FontSize = 14, VerticalAlignment = VerticalAlignment.Center,
                    FontWeight = active ? FontWeights.Bold : FontWeights.SemiBold,
                    Foreground = active ? Theme.TextPri : Theme.TextSec,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                Grid.SetColumn(lblTxt, 1);
                dock.Children.Add(lblTxt);

                if (id == "runtimes" && _runtimesChecked && missingRuntimes > 0)
                {
                    var badge = new Border
                    {
                        Background = Theme.B("#FFF59E0B"), CornerRadius = new CornerRadius(9),
                        Padding = new Thickness(6, 1, 6, 1), VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(6, 0, 0, 0),
                        Child = new TextBlock
                        {
                            Text = missingRuntimes.ToString(CultureInfo.InvariantCulture),
                            Foreground = Theme.B("#FF0B111E"), FontSize = 10, FontWeight = FontWeights.Bold
                        }
                    };
                    Grid.SetColumn(badge, 2);
                    dock.Children.Add(badge);
                }
                else if (id == "console" && (procRunning || _runtimeBusy))
                {
                    var liveDot = new System.Windows.Shapes.Ellipse
                    {
                        Width = 8, Height = 8, Fill = Theme.AccentGreen,
                        VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0)
                    };
                    Grid.SetColumn(liveDot, 2);
                    dock.Children.Add(liveDot);
                }

                row.Children.Add(dock);
                row.MouseEnter += delegate { if (id != _activeTab) bg.Background = Theme.B("#0AF1F5F9"); };
                row.MouseLeave += delegate { if (id != _activeTab) bg.Background = Brushes.Transparent; };
                row.MouseLeftButtonUp += delegate { SwitchTab(id); };
                row.KeyDown += delegate(object s, KeyEventArgs ke) { if (ke.Key == Key.Enter || ke.Key == Key.Space) SwitchTab(id); };
                _navPanel.Children.Add(row);
            }
        }

        private void ClearNavFocusVisual()
        {
            if (_focusAdorner != null && _adornedElement != null)
            {
                try
                {
                    AdornerLayer layer = AdornerLayer.GetAdornerLayer(_adornedElement);
                    if (layer != null) layer.Remove(_focusAdorner);
                }
                catch { }
            }
            _focusAdorner = null;
            _adornedElement = null;
        }

        private void ApplyNavFocusVisual()
        {
            ClearNavFocusVisual();
            if (!IsGamepadUi() || _navIndex < 0 || _navIndex >= _navTargets.Count) return;
            FrameworkElement el = _navTargets[_navIndex].Element;
            if (el == null) return;
            _savedNavKey = _navTargets[_navIndex].Key;
            try { el.BringIntoView(); } catch { }
            AdornerLayer layer = AdornerLayer.GetAdornerLayer(el);
            if (layer != null)
            {
                _focusAdorner = new FocusRingAdorner(el);
                _adornedElement = el;
                layer.Add(_focusAdorner);
            }
        }

        private void RegisterNav(string key, FrameworkElement el, Action activate)
        {
            if (el == null) return;
            _navTargets.Add(new NavTarget { Key = key, Element = el, Activate = activate });
        }

        private void RegisterNavButton(string key, Button btn, Action activate)
        {
            RegisterNav(key, btn, activate);
        }

        private void RegisterNavCheck(string key, CheckBox cb)
        {
            RegisterNav(key, cb, delegate { cb.IsChecked = !(cb.IsChecked == true); });
        }

        private void RegisterNavCombo(string key, ComboBox cb)
        {
            _tabCombos.Add(cb);
            RegisterNav(key, cb, delegate
            {
                cb.IsDropDownOpen = !cb.IsDropDownOpen;
                _openCombo = cb.IsDropDownOpen ? cb : null;
            });
        }

        private void SwitchTab(string id)
        {
            if (id == "xbox") { id = "settings"; _settingsSubTab = "graphics"; }
            else if (id == "gfx") { id = "settings"; _settingsSubTab = "upscaling"; }
            else if (id == "perf") { id = "settings"; _settingsSubTab = "advanced"; }

            string prevKey = (_navIndex >= 0 && _navIndex < _navTargets.Count) ? _navTargets[_navIndex].Key : _savedNavKey;
            bool sameTab = (id == _activeTab);
            double runtimeScroll = sameTab && id == "runtimes" && _activeScroll != null ? _activeScroll.VerticalOffset : 0;

            ClearNavFocusVisual();
            _listeningItem = null;
            _padCaptureSlot = -1;
            _openCombo = null;
            _navTargets.Clear();
            _tabCombos.Clear();
            _activeTab = id;
            _controllerCanvas = null;
            _padCaptureBanner = null;
            _padEnvPreview = null;
            _padSlotBorders.Clear();
            _padSlotTexts.Clear();
            _consoleOutputPanel = null;
            _consoleScroll = null;
            _consoleCountAll = null;
            _consoleCountInfo = null;
            _consoleCountWarn = null;
            _consoleCountError = null;
            _dashUi = null;
            _runtimePhaseText = null;
            _updateProgressPanel = null;
            _updateLine = null;
            _updateProgressBar = null;
            _homeUpdateButton = null;

            RebuildNav();
            UIElement page;
            switch (id)
            {
                case "settings": page = BuildSettingsPage(); break;
                case "mods": page = BuildModsPage(); break;
                case "runtimes": page = BuildRuntimesPage(); break;
                case "console": page = BuildConsolePage(); break;
                case "diagnostics": page = BuildDiagnosticsPage(); break;
                case "saves": page = BuildSavesPage(); break;
                case "autotune": page = BuildAutoTunePage(); break;
                case "tools": page = BuildToolsPage(); break;
                case "appearance": page = BuildAppearancePage(); break;
                default: page = BuildHomePage(); break;
            }
            var sc = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(24, 18, 22, 24),
                Content = page
            };
            _activeScroll = sc;
            _pageHost.Content = sc;
            if (runtimeScroll > 0) sc.ScrollToVerticalOffset(runtimeScroll);
            // Every symbol mark still in the page (card titles, banners, rows) is drawn as a Fluent icon, never as emoji.
            UiIcons.ApplyTree(page);

            // Restore logical focus index across rebuilds
            _navIndex = -1;
            if (sameTab && !string.IsNullOrEmpty(prevKey))
            {
                for (int i = 0; i < _navTargets.Count; i++)
                {
                    if (_navTargets[i].Key == prevKey) { _navIndex = i; break; }
                }
            }
            if (_navIndex < 0 && IsGamepadUi() && _navTargets.Count > 0)
            {
                _navIndex = 0;
            }
            if (IsGamepadUi() && _navIndex >= 0)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(delegate
                {
                    ApplyNavFocusVisual();
                }));
            }
        }

        private Border MakeCard(UIElement child, double pad = 16, double bottom = 14)
        {
            if (ThemePalette.IsGlass)
            {
                return new Border
                {
                    Background = Theme.GlassFill(),
                    BorderBrush = Theme.GlassRim(),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(14),
                    Padding = new Thickness(pad),
                    Margin = new Thickness(0, 0, 0, bottom),
                    Child = child
                };
            }
            return new Border
            {
                Background = Theme.BgCard,
                BorderBrush = Theme.BorderCard,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(pad),
                Margin = new Thickness(0, 0, 0, bottom),
                Child = child
            };
        }

        private TextBlock PageTitle(string text)
        {
            return new TextBlock { Text = text, Foreground = Theme.TextPri, FontSize = 29, FontWeight = FontWeights.ExtraBold, Margin = new Thickness(0, 0, 0, 6), TextWrapping = TextWrapping.Wrap };
        }

        private TextBlock PageSub(string text)
        {
            return new TextBlock { Text = text, Foreground = Theme.TextSec, FontSize = 13.2, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 18) };
        }

        private TextBlock CardTitle(string text)
        {
            return UiIcons.Apply(new TextBlock { Text = text, Foreground = Theme.TextPri, FontSize = 14.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 10), TextWrapping = TextWrapping.Wrap });
        }

        /// <summary>The frame-generation multipliers the engine takes: 5x/6x only on AMER (MVFG); the VODKA-based
        /// engines stop at 4x.</summary>
        private ComboOpt[] FgModeOptions()
        {
            var l = new List<ComboOpt> {
                new ComboOpt("0", "Off (Pure RAW)"),
                new ComboOpt("2", "2x (FSR 3.1 / XeSS / DLSS-G)")
            };
            bool vodka = AmerBackend.HasXess(_cfg.RunnerPath);
            // 3x/4x: AMER (MVFG, any card), Intel Arc XeSS, or DLSS multi-frame (RTX 40+ with the unlocker / RTX 50).
            if (!vodka || !AmerBackend.IsPreAdaNvidia())
            {
                l.Add(new ComboOpt("3", "3x (Multi-Frame Gen)"));
                l.Add(new ComboOpt("4", "4x (Multi-Frame Gen)"));
            }
            if (!vodka)
            {
                l.Add(new ComboOpt("5", "5x (Multi-Frame Gen)"));
                l.Add(new ComboOpt("6", "6x (Max MFG)"));
            }
            return l.ToArray();
        }

        private static void SelectCombo(ComboBox cb, string val)
        {
            for (int i = 0; i < cb.Items.Count; i++)
            {
                var o = cb.Items[i] as ComboOpt;
                if (o != null && string.Equals(o.Value, val, StringComparison.OrdinalIgnoreCase))
                { cb.SelectedIndex = i; return; }
            }
            if (cb.Items.Count > 0) cb.SelectedIndex = 0;
        }

        private Grid MakeSettingRow(string label, string hint, UIElement control)
        {
            var g = new Grid { Margin = new Thickness(0, 6, 0, 6) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
            left.Children.Add(new TextBlock { Text = label, Foreground = Theme.TextPri, FontSize = 12.5, FontWeight = FontWeights.Medium, TextWrapping = TextWrapping.Wrap });
            if (!string.IsNullOrEmpty(hint))
                left.Children.Add(new TextBlock { Text = hint, Foreground = Theme.TextSec, FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
            g.Children.Add(left);
            Grid.SetColumn(control, 1);
            g.Children.Add(control);
            return g;
        }

        private CheckBox MakeToggle(bool value, Action<bool> onChanged)
        {
            var cb = new CheckBox { Style = (Style)FindResource("DarkToggle"), IsChecked = value };
            cb.Checked += delegate { onChanged(true); UpdateBottomActionBar(); };
            cb.Unchecked += delegate { onChanged(false); UpdateBottomActionBar(); };
            return cb;
        }

        private ComboBox MakeCombo(double width, ComboOpt[] opts, string current, Action<string> onChanged)
        {
            var cb = new ComboBox { Width = width, Height = 32 };
            for (int i = 0; i < opts.Length; i++) cb.Items.Add(opts[i]);
            SelectCombo(cb, current);
            cb.SelectionChanged += delegate
            {
                if (_suppressEvents) return;
                var o = cb.SelectedItem as ComboOpt;
                if (o != null) { onChanged(o.Value); UpdateBottomActionBar(); }
            };
            cb.DropDownClosed += delegate
            {
                if (_openCombo == cb) _openCombo = null;
                if (_pendingUiRebuild && !IsUserBusyInUi())
                {
                    _pendingUiRebuild = false;
                    SwitchTab(_activeTab);
                }
            };
            return cb;
        }

        private Border MakePill(string text, SolidColorBrush fg, string bgHex)
        {
            return new Border
            {
                Background = Theme.B(bgHex), BorderBrush = fg, BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10), Padding = new Thickness(9, 2, 9, 2),
                VerticalAlignment = VerticalAlignment.Center,
                Child = UiIcons.Apply(new TextBlock { Text = text, Foreground = ThemePalette.IsGlass ? Theme.Lighten(fg, 0.5) : fg, FontSize = 10.5, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis })
            };
        }

        private void DoLaunch()
        {
            DoLaunchOrStop();
        }

        private void StopActiveProcess()
        {
            Process p = _activeProcess;
            if (p != null)
            {
                AppendConsoleLog("sys", "Stopping active process (PID=" + p.Id + ")...");
                // Close the game the way its own window close does first, so a save being written
                // finishes (a hard kill mid-write can damage it); force only if it does not exit.
                int pid = p.Id;
                bool isGame = _activeKind != "shaders";
                System.Threading.ThreadPool.QueueUserWorkItem(delegate
                {
                    bool closed = false;
                    try
                    {
                        if (isGame && !p.HasExited && p.CloseMainWindow())
                            closed = p.WaitForExit(20000);
                    }
                    catch { }
                    if (!closed)
                    {
                        try { CoreServices.KillProcessTree(pid); } catch { }
                    }
                });
            }
            _activeProcess = null;
            _activeKind = "";
            RebuildNav();
            UpdateBottomActionBar();
        }

        /// <summary>Before a start: the engine's NVIDIA shader heap bit must be in its driver profile, or the driver
        /// recompiles every pipeline for hours (CoreServices.HasVodkaNvProfile). A plain check first; when the bit is
        /// missing, one UAC prompt writes it. False = the user chose not to start without it.</summary>
        private bool EnsureNvShaderHeapBeforeStart()
        {
            string runner = _cfg.RunnerPath;
            if (!CoreServices.HasVodkaNvProfile(runner)) return true;
            string text;
            int code = CoreServices.NvProfileExitCode(runner, 8000, out text);
            if (code != 2) return true;   // 0 set, 3 not NVIDIA, 1/-1 could not tell: never block the start on those
            AppendConsoleLog("sys", T("nvheap_missing_log") + (string.IsNullOrEmpty(text) ? "" : " [" + text + "]"));
            SetStatus(T("nvheap_fixing"), Theme.AccentAmber);
            code = CoreServices.RunNvProfileElevated(runner, 60000);
            if (code == 0)
            {
                AppendConsoleLog("sys", T("nvheap_fixed"));
                if (_sys != null) _sys.NvHeapText = "0x40000000 (Active)";
                return true;
            }
            var answer = MessageBox.Show(this, T("nvheap_still_missing"), "Garuda Launcher", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (answer == MessageBoxResult.Yes) { AppendConsoleLog("sys", T("nvheap_started_anyway")); return true; }
            SetStatus(T("nvheap_cancelled"), Theme.AccentRed);
            return false;
        }

        private bool _launchAfterSync;

        /// <summary>True = the start waits for a DriverCacheSync pass (one runs at launcher start; if none has run this
        /// session with the game closed, one starts now). OnDriverCacheSyncFinished starts the game afterwards.</summary>
        private bool WaitForDriverCacheSync()
        {
            if (!AmerBackend.IsAmer(_cfg.RunnerPath)) return false;
            if (!DriverCacheSync.IsRunning && DriverCacheSync.DoneThisSession) return false;
            _launchAfterSync = true;
            SetStatus(T("dcs_wait"), Theme.AccentAmber);
            AppendConsoleLog("sys", T("dcs_wait"));
            if (!DriverCacheSync.IsRunning) DriverCacheSync.StartBackground(_cfg.RunnerPath);
            return true;
        }

        private void OnDriverCacheSyncFinished(string result)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(delegate
            {
                AppendConsoleLog("sys", T("dcs_log") + result);
                if (!_launchAfterSync) return;
                _launchAfterSync = false;
                if (result.StartsWith("skip: game running", StringComparison.Ordinal))
                {
                    SetStatus(T("dcs_game_running"), Theme.AccentRed);   // never loop: the user starts again when it is closed
                    return;
                }
                DoLaunchOrStop();
            }));
        }

        private void DoLaunchOrStop()
        {
            if (IsProcessRunning())
            {
                StopActiveProcess();
                return;
            }
            if (_runtimeBusy || _updateState == "installing")
            {
                SetStatus(T("rt_busy_warn"), Theme.AccentAmber);
                return;
            }

            if (WaitForDriverCacheSync()) return;
            if (!EnsureCacheNotOnHdd(true)) return;
            if (!EnsureNvShaderHeapBeforeStart()) return;

            _lastRunFailed = false;
            AppendConsoleLog("sys", "Launching: \"" + _cfg.RunnerPath + "\" " + CoreServices.BuildArgsString(_cfg, _padLayout));

            // Release launcher Bluetooth/HID/XInput handles while the game runs so
            // Garuda-Launcher never competes with the game over the Bluetooth link.
            if (_padTimer != null) { try { _padTimer.Stop(); } catch { } }
            GamepadBridge.PauseForGame();

            Process proc;
            string err = CoreServices.LaunchGameWithCapture(
                _cfg,
                _sys,
                _padLayout,
                delegate(string src, string line) { AppendConsoleLog(src, line); },
                delegate(int exitCode)
                {
                    Dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(delegate
                    {
                        _activeProcess = null;
                        _activeKind = "";
                        _lastRunFailed = (exitCode != 0);
                        AppendConsoleLog("sys", "Process exited with code " + exitCode.ToString(CultureInfo.InvariantCulture));
                        GamepadBridge.ResumeAfterGame();
                        if (_padTimer != null) { try { _padTimer.Start(); } catch { } }
                        SyncPictureFromGame();
                        RebuildNav();
                        UpdateBottomActionBar();
                    }));
                },
                out proc);

            if (!string.IsNullOrEmpty(err))
            {
                _lastRunFailed = true;
                GamepadBridge.ResumeAfterGame();
                if (_padTimer != null) { try { _padTimer.Start(); } catch { } }
                AppendConsoleLog("stderr", err);
                SetStatus(err, Theme.AccentRed);
                UpdateBottomActionBar();
                MessageBox.Show(this, err, "Garuda Launcher", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            else
            {
                _activeProcess = proc;
                _activeKind = "play";
                _activeStartUtc = DateTime.UtcNow;
                RebuildNav();
                UpdateBottomActionBar();
                SetStatus(T("msg_launching"), Theme.AccentGreen);
                if (_cfg.AutoMinimizeOnPlay)
                    WindowState = WindowState.Minimized;
            }
        }

        // After a game: what F10 changed in [picture] (FPS cap, DLSS mode, frame generation, texture detail...) becomes
        // the launcher's setting too, so the launcher and the in-game menu show and start with the same values.
        private void SyncPictureFromGame()
        {
            try
            {
                string before = _cfg.FpsCap + "|" + _cfg.ResMode + "|" + _cfg.DlssMode + "|" + _cfg.Upscaler + "|" + _cfg.FgMode + "|" + _cfg.FgType + "|" + _cfg.AmerTextureDetail;
                TitleSettingsIni.LoadInto(_cfg);
                _cfg.NormalizeState();
                string after = _cfg.FpsCap + "|" + _cfg.ResMode + "|" + _cfg.DlssMode + "|" + _cfg.Upscaler + "|" + _cfg.FgMode + "|" + _cfg.FgType + "|" + _cfg.AmerTextureDetail;
                if (before == after) return;
                CoreServices.SaveConfig(_cfg, _padLayout);
                AppendConsoleLog("sys", "Picture settings changed in game (F10) taken over: " + after);
                if (_activeTab != "console") SwitchTab(_activeTab);
            }
            catch (Exception ex) { AppendConsoleLog("stderr", "F10 sync: " + ex.Message); }
        }

        private void RefreshShaderCacheInfoAsync()
        {
            string dir = CoreServices.GetCacheDir(_cfg);
            var th = new System.Threading.Thread(delegate()
            {
                var info = StorageProbe.InspectShaderCache(dir);
                Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate
                {
                    _cacheInfo = info;
                    if (_activeTab == "home" || (_activeTab == "settings" && _settingsSubTab == "paths"))
                        SwitchTab(_activeTab);
                }));
            });
            th.IsBackground = true;
            th.Name = "garuda-cache-inspect";
            th.Start();
        }

        private bool _larpInstalling = false;

        private string FormatCacheShaderBadge(ShaderCacheInfo info)
        {
            if (info == null) return T("cache_shaders_empty");
            bool isLarp = _cfg.EngineChoice == "larp" || AmerBackend.IsLarpEngine(_cfg.RunnerPath);
            if (isLarp && info.LarpPackOrCatalogCount > 0)
                return TF("cache_larp_pack_compiled", info.CompiledShaderCount, info.LarpPackOrCatalogCount);
            if (info.CompiledShaderCount > 0)
                return TF("cache_shaders_compiled", info.CompiledShaderCount);
            return T("cache_shaders_empty");
        }

        private void ApplyEngineChoice(string choice)
        {
            choice = (choice == "larp") ? "larp" : "garuda";
            _cfg.EngineChoice = choice;
            if (choice == "larp")
            {
                string larp = AmerBackend.FindLarpRunner(_cfg.LarpRunnerPath);
                if (!string.IsNullOrEmpty(larp) && File.Exists(larp))
                {
                    _cfg.LarpRunnerPath = larp;
                    _cfg.RunnerPath = larp;
                }
            }
            else
            {
                _cfg.RunnerPath = AmerBackend.FindPerformanceRunner() ?? CoreServices.DefaultReleaseRunner();
            }
            _sys = CoreServices.ProbeSystem(_cfg.RunnerPath);
            int syncedMods = AmerBackend.SyncModsAcrossEngines(_cfg);
            CoreServices.SaveConfig(_cfg, _padLayout);
            _cacheInfo = StorageProbe.InspectShaderCache(CoreServices.GetCacheDir(_cfg));
            CachePrefetch.StartBackground(CoreServices.GetCacheDir(_cfg));
            SwitchTab(_activeTab);
            UpdateBottomActionBar();
            string syncSuffix = syncedMods > 0 ? (" • " + TF("eng_mods_synced", syncedMods)) : "";
            SetStatus(AmerBackend.EngineDisplayName(_cfg.RunnerPath) + " • " + CoreServices.GetCacheDir(_cfg) + syncSuffix, Theme.AccentCyan);
        }

        private void BrowseLarpExeInteractive()
        {
            using (var dlg = new System.Windows.Forms.OpenFileDialog())
            {
                dlg.Title = T("eng_larp_btn_browse");
                dlg.Filter = "LARP Engine (larp*.exe)|larp*.exe|Executable (*.exe)|*.exe";
                if (!string.IsNullOrEmpty(_cfg.LarpRunnerPath) && File.Exists(_cfg.LarpRunnerPath))
                    dlg.InitialDirectory = Path.GetDirectoryName(_cfg.LarpRunnerPath);
                if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                _cfg.LarpRunnerPath = dlg.FileName;
                ApplyEngineChoice("larp");
            }
        }

        private void StartDownloadLarpEngine()
        {
            if (_larpInstalling) return;
            _larpInstalling = true;
            SetStatus(TF("eng_larp_downloading", "0%"), Theme.AccentCyan);
            string garudaRunner = AmerBackend.FindPerformanceRunner() ?? _cfg.RunnerPath;
            var th = new System.Threading.Thread(delegate()
            {
                string err;
                string exe = AmerBackend.DownloadAndInstallLarp(garudaRunner, delegate(string pct)
                {
                    Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate
                    {
                        SetStatus(TF("eng_larp_downloading", pct), Theme.AccentCyan);
                    }));
                }, out err);
                Dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(delegate
                {
                    _larpInstalling = false;
                    if (!string.IsNullOrEmpty(exe))
                    {
                        _cfg.LarpRunnerPath = exe;
                        ApplyEngineChoice("larp");
                        SetStatus(TF("eng_larp_installed", exe), Theme.AccentGreen);
                        MessageBox.Show(this, TF("eng_larp_installed", exe), "Garuda Launcher", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        SetStatus(TF("eng_larp_err", err), Theme.AccentRed);
                        MessageBox.Show(this, TF("eng_larp_err", err), "Garuda Launcher", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }));
            });
            th.IsBackground = true;
            th.Name = "garuda-larp-download";
            th.Start();
        }

        private bool SwitchCacheToRecommendedSsd()
        {
            bool isLarp = _cfg.EngineChoice == "larp" || AmerBackend.IsLarpEngine(_cfg.RunnerPath);
            string ssdDir = StorageProbe.RecommendedSsdCacheDir(CoreServices.GetCacheDir(_cfg), isLarp);
            if (string.IsNullOrEmpty(ssdDir)) return false;
            try { Directory.CreateDirectory(ssdDir); } catch { }
            CoreServices.SetCustomCacheDirForActiveEngine(_cfg, ssdDir);
            CoreServices.SaveConfig(_cfg, _padLayout);
            _cacheInfo = StorageProbe.InspectShaderCache(ssdDir);
            SetStatus(TF("cache_switched_ssd", ssdDir), Theme.AccentGreen);
            SwitchTab(_activeTab);
            return true;
        }

        private bool EnsureCacheNotOnHdd(bool interactive)
        {
            string dir = CoreServices.GetCacheDir(_cfg);
            string bus;
            var media = StorageProbe.DetectDriveMedia(dir, out bus);
            if (media != DriveMediaKind.Hdd) return true;
            var ssds = StorageProbe.ListSsdDrives();
            if (!interactive) return ssds.Count == 0;
            if (ssds.Count == 0)
            {
                MessageBox.Show(this, TF("cache_hdd_reject_nossd", dir), "Garuda Launcher", MessageBoxButton.OK, MessageBoxImage.Warning);
                return true;
            }
            string rec = StorageProbe.RecommendedSsdCacheDir(dir, _cfg.EngineChoice == "larp" || AmerBackend.IsLarpEngine(_cfg.RunnerPath));
            var ans = MessageBox.Show(this, TF("cache_hdd_gate_prompt", dir, rec), "Garuda Launcher", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (ans == MessageBoxResult.Yes)
                return SwitchCacheToRecommendedSsd();
            _settingsSubTab = "paths";
            SwitchTab("settings");
            return false;
        }

        private void PickCacheFolderInteractive()
        {
            string current = CoreServices.GetCacheDir(_cfg);
            using (var dlg = new System.Windows.Forms.FolderBrowserDialog())
            {
                dlg.Description = T("cache_folder_title");
                dlg.SelectedPath = Directory.Exists(current) ? current : (StorageProbe.ListSsdDrives().Select(d => d.Root).FirstOrDefault() ?? @"C:\");
                if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                string chosen = dlg.SelectedPath.Trim();
                string bus;
                var media = StorageProbe.DetectDriveMedia(chosen, out bus);
                if (media == DriveMediaKind.Hdd)
                {
                    var ssds = StorageProbe.ListSsdDrives();
                    if (ssds.Count > 0)
                    {
                        string ssdList = string.Join("\n", ssds.Select(d => string.Format(CultureInfo.InvariantCulture, "  • {0} ({1}, {2:0.0} GB free)", d.Root, d.Bus, d.FreeGb)).ToArray());
                        string rec = StorageProbe.RecommendedSsdCacheDir(chosen, _cfg.EngineChoice == "larp" || AmerBackend.IsLarpEngine(_cfg.RunnerPath));
                        var res = MessageBox.Show(this, TF("cache_hdd_reject", chosen, ssdList, rec), "Garuda Launcher", MessageBoxButton.OKCancel, MessageBoxImage.Warning);
                        if (res == MessageBoxResult.OK)
                            SwitchCacheToRecommendedSsd();
                        return;
                    }
                    MessageBox.Show(this, TF("cache_hdd_reject_nossd", chosen), "Garuda Launcher", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                try { Directory.CreateDirectory(chosen); } catch { }
                CoreServices.SetCustomCacheDirForActiveEngine(_cfg, chosen);
                CoreServices.SaveConfig(_cfg, _padLayout);
                _cacheInfo = StorageProbe.InspectShaderCache(chosen);
                SetStatus(TF("cache_switched_ssd", chosen), Theme.AccentGreen);
                SwitchTab(_activeTab);
            }
        }

        private void ParsePrecompileOutput(string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            var mScan = System.Text.RegularExpressions.Regex.Match(line, @"files scanned:\s*(\d+),\s*unique shaders:\s*(\d+),\s*processed:\s*(\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (mScan.Success)
            {
                int f, u, pr;
                int.TryParse(mScan.Groups[1].Value, out f);
                int.TryParse(mScan.Groups[2].Value, out u);
                int.TryParse(mScan.Groups[3].Value, out pr);
                _precompileFilesScanned = f;
                _precompileUniqueFound = u;
                _precompileDone = pr;
                _precompilePhaseText = TF("prep_phase_scan", f, u, pr);
                Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(UpdatePrecompileUiLive));
                return;
            }
            var mProg = System.Text.RegularExpressions.Regex.Match(line, @"^PROGRESS\s+(\d+)\s*/\s*(\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (mProg.Success)
            {
                int done, total;
                int.TryParse(mProg.Groups[1].Value, out done);
                int.TryParse(mProg.Groups[2].Value, out total);
                _precompileDone = done;
                _precompileTotal = total;
                Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(UpdatePrecompileUiLive));
                return;
            }
            var mPipes = System.Text.RegularExpressions.Regex.Match(line, @"^pipelines\s+(\d+)\s+reused,\s*(\d+)\s+created", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (mPipes.Success)
            {
                int.TryParse(mPipes.Groups[1].Value, out _precompilePipesReused);
                int.TryParse(mPipes.Groups[2].Value, out _precompilePipesCreated);
                return;
            }
            var mDone = System.Text.RegularExpressions.Regex.Match(line, @"^prepared\s+(\d+)/(\d+)\s+shaders\s+\((\d+)\s+cached,\s*(\d+)\s+newly translated,\s*(\d+)\s+pipelines", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (mDone.Success)
            {
                int okCount, tot, hits, misses, pipes;
                int.TryParse(mDone.Groups[1].Value, out okCount);
                int.TryParse(mDone.Groups[2].Value, out tot);
                int.TryParse(mDone.Groups[3].Value, out hits);
                int.TryParse(mDone.Groups[4].Value, out misses);
                int.TryParse(mDone.Groups[5].Value, out pipes);
                _precompileDone = tot;
                _precompileTotal = tot;
                _precompileCachedHits = hits;
                _precompileNewTranslated = misses;
                if (misses == 0 && _precompilePipesCreated == 0)
                    _precompileSummaryText = TF("prep_done_uptodate", hits);
                else
                    _precompileSummaryText = TF("prep_done_compiled", misses, hits, pipes);
                Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(UpdatePrecompileUiLive));
            }
        }

        private void UpdatePrecompileUiLive()
        {
            bool running = IsProcessRunning() && _activeKind == "shaders";
            if (_precompileCard == null) return;
            _precompileCard.Visibility = (running || _precompileFinished) ? Visibility.Visible : Visibility.Collapsed;
            if (_precompileCpuTxt != null) _precompileCpuTxt.Text = _precompileCpuSummary ?? "";
            if (_precompileCancelBtn != null) _precompileCancelBtn.Visibility = running ? Visibility.Visible : Visibility.Collapsed;
            if (running)
            {
                TimeSpan el = DateTime.UtcNow - _activeStartUtc;
                string dur = string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", (int)el.TotalMinutes, el.Seconds);
                if (_precompileTotal > 0)
                {
                    double pct = Math.Min(100.0, (_precompileDone * 100.0) / Math.Max(1, _precompileTotal));
                    if (_precompileBar != null) { _precompileBar.IsIndeterminate = false; _precompileBar.Minimum = 0; _precompileBar.Maximum = 100; _precompileBar.Value = pct; }
                    if (_precompilePhaseTxt != null) _precompilePhaseTxt.Text = TF("prep_phase_compile", _precompileDone, _precompileTotal, pct, dur);
                }
                else
                {
                    if (_precompileBar != null) { _precompileBar.IsIndeterminate = true; }
                    if (_precompilePhaseTxt != null) _precompilePhaseTxt.Text = string.IsNullOrEmpty(_precompilePhaseText) ? T("prep_phase_init") : (_precompilePhaseText + " • " + dur);
                }
                if (_precompileDetailTxt != null && _cacheInfo != null)
                {
                    _precompileDetailTxt.Text = _cacheInfo.CompiledShaderCount > 0
                        ? TF("cache_shaders_compiled", _cacheInfo.CompiledShaderCount)
                        : T("cache_shaders_empty");
                }
            }
            else if (_precompileFinished)
            {
                if (_precompileBar != null)
                {
                    _precompileBar.IsIndeterminate = false;
                    _precompileBar.Minimum = 0; _precompileBar.Maximum = 100;
                    _precompileBar.Value = _precompileOk ? 100 : Math.Min(100.0, _precompileTotal > 0 ? (_precompileDone * 100.0) / _precompileTotal : 0);
                    _precompileBar.Foreground = _precompileOk ? Theme.AccentGreen : Theme.AccentRed;
                }
                if (_precompilePhaseTxt != null)
                {
                    _precompilePhaseTxt.Text = _precompileSummaryText;
                    _precompilePhaseTxt.Foreground = _precompileOk ? Theme.AccentGreen : Theme.AccentRed;
                }
            }
            UpdateBottomActionBar();
        }

        private UIElement BuildPrecompileProgressCard()
        {
            bool running = IsProcessRunning() && _activeKind == "shaders";
            var sp = new StackPanel();
            var head = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var titleStack = new StackPanel();
            titleStack.Children.Add(new TextBlock
            {
                Text = T("prep_card_title"), Foreground = Theme.AccentCyan,
                FontSize = 13.5, FontWeight = FontWeights.Bold
            });
            _precompileCpuTxt = new TextBlock
            {
                Text = _precompileCpuSummary ?? "", Foreground = Theme.TextSec, FontSize = 11.2, Margin = new Thickness(0, 2, 0, 0)
            };
            titleStack.Children.Add(_precompileCpuTxt);
            head.Children.Add(titleStack);

            _precompileCancelBtn = MakeGhostBtn("■  " + T("btn_cancel"), 28, delegate { StopActiveProcess(); });
            _precompileCancelBtn.Visibility = running ? Visibility.Visible : Visibility.Collapsed;
            Grid.SetColumn(_precompileCancelBtn, 1);
            head.Children.Add(_precompileCancelBtn);
            sp.Children.Add(head);

            _precompilePhaseTxt = new TextBlock
            {
                Text = running ? (string.IsNullOrEmpty(_precompilePhaseText) ? T("prep_phase_init") : _precompilePhaseText) : _precompileSummaryText,
                Foreground = (!running && _precompileFinished) ? (_precompileOk ? Theme.AccentGreen : Theme.AccentRed) : Theme.TextPri,
                FontSize = 12, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4)
            };
            sp.Children.Add(_precompilePhaseTxt);

            _precompileBar = MakeOperationProgressBar((!running && _precompileFinished && !_precompileOk) ? Theme.AccentRed : Theme.AccentCyan);
            _precompileBar.IsIndeterminate = running && _precompileTotal == 0;
            if (!running && _precompileFinished && _precompileOk) { _precompileBar.Value = 100; _precompileBar.Foreground = Theme.AccentGreen; }
            else if (_precompileTotal > 0) { _precompileBar.Value = Math.Min(100.0, (_precompileDone * 100.0) / Math.Max(1, _precompileTotal)); }
            sp.Children.Add(_precompileBar);

            _precompileDetailTxt = new TextBlock
            {
                Text = (_cacheInfo != null && _cacheInfo.CompiledShaderCount > 0) ? TF("cache_shaders_compiled", _cacheInfo.CompiledShaderCount) : T("cache_shaders_empty"),
                Foreground = Theme.TextMuted, FontSize = 11, Margin = new Thickness(0, 5, 0, 0), TextWrapping = TextWrapping.Wrap
            };
            sp.Children.Add(_precompileDetailTxt);

            _precompileCard = MakeCard(sp, 14, 12);
            _precompileCard.BorderBrush = new SolidColorBrush(Theme.C("#5538BDF8"));
            _precompileCard.Visibility = (running || _precompileFinished) ? Visibility.Visible : Visibility.Collapsed;
            return _precompileCard;
        }

        private UIElement BuildHddCacheWarningBanner()
        {
            string cacheDir = CoreServices.GetCacheDir(_cfg);
            string hddBus;
            DriveMediaKind media = (_cacheInfo != null && string.Equals(_cacheInfo.CacheDir, cacheDir, StringComparison.OrdinalIgnoreCase))
                ? _cacheInfo.DriveKind
                : StorageProbe.DetectDriveMedia(cacheDir, out hddBus);
            if (media != DriveMediaKind.Hdd) return new Border { Visibility = Visibility.Collapsed };

            var sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = "⚠  " + T("cache_hdd_banner_title"), Foreground = Theme.AccentRed,
                FontSize = 13.5, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap
            });
            sp.Children.Add(new TextBlock
            {
                Text = TF("cache_hdd_banner_body", cacheDir), Foreground = Theme.TextPri,
                FontSize = 11.8, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 10)
            });
            var row = new WrapPanel();
            string recSsd = StorageProbe.RecommendedSsdCacheDir(cacheDir, _cfg.EngineChoice == "larp" || AmerBackend.IsLarpEngine(_cfg.RunnerPath));
            if (!string.IsNullOrEmpty(recSsd))
            {
                var btnMove = MakeAccentBtn("⚡  " + TF("cache_btn_move_ssd", recSsd), Theme.PlayGrad(), "#FFFB7185", 32, delegate { SwitchCacheToRecommendedSsd(); });
                btnMove.Margin = new Thickness(0, 0, 8, 4);
                row.Children.Add(btnMove);
            }
            var btnPick = MakeGhostBtn("📂  " + T("cache_btn_pick"), 32, delegate { PickCacheFolderInteractive(); });
            btnPick.Margin = new Thickness(0, 0, 8, 4);
            row.Children.Add(btnPick);
            sp.Children.Add(row);

            var card = MakeCard(sp, 14, 12);
            card.Background = new SolidColorBrush(Theme.C("#2A7F1D1D"));
            card.BorderBrush = new SolidColorBrush(Theme.C("#AAEF4444"));
            return card;
        }

        private void StartPrepareShaders()
        {
            if (IsProcessRunning() || _runtimeBusy || _updateState == "installing")
            {
                SetStatus(T("rt_busy_warn"), Theme.AccentAmber);
                return;
            }
            if (!EnsureCacheNotOnHdd(true)) return;

            var cpuProf = CoreServices.DetectCpuPrecompileProfile(_cfg);
            _cacheInfo = StorageProbe.InspectShaderCache(CoreServices.GetCacheDir(_cfg));
            _precompileCpuSummary = TF("prep_cpu_fmt", string.IsNullOrEmpty(cpuProf.CpuName) ? "CPU" : cpuProf.CpuName, cpuProf.PhysicalCores, cpuProf.LogicalThreads, cpuProf.RecommendedJobs);
            _precompilePhaseText = T("prep_phase_init");
            _precompileSummaryText = "";
            _precompileFinished = false;
            _precompileOk = true;
            _precompileFilesScanned = 0;
            _precompileUniqueFound = 0;
            _precompileDone = 0;
            _precompileTotal = 0;
            _precompileCachedHits = 0;
            _precompileNewTranslated = 0;
            _precompilePipesReused = 0;
            _precompilePipesCreated = 0;

            _lastRunFailed = false;
            AppendConsoleLog("sys", "Preparing shaders (" + _precompileCpuSummary + "): \"" + _cfg.RunnerPath + "\" prepare-shaders \"" + _cfg.GameDir + "\" --jobs " + cpuProf.RecommendedJobs);

            Process proc = CoreServices.PreloadShadersWithCapture(
                _cfg,
                _sys,
                delegate(string src, string line)
                {
                    AppendConsoleLog(src, line);
                    ParsePrecompileOutput(line);
                },
                delegate(int exitCode)
                {
                    Dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(delegate
                    {
                        TimeSpan el = DateTime.UtcNow - _activeStartUtc;
                        string dur = string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", (int)el.TotalMinutes, el.Seconds);
                        _activeProcess = null;
                        _activeKind = "";
                        _lastRunFailed = (exitCode != 0);
                        _precompileFinished = true;
                        _precompileOk = (exitCode == 0);
                        if (!_precompileOk)
                            _precompileSummaryText = TF("prep_failed", exitCode);
                        else if (string.IsNullOrEmpty(_precompileSummaryText))
                            _precompileSummaryText = TF("prep_done_generic", dur);
                        AppendConsoleLog("sys", "Prepare Shaders finished with exit code " + exitCode.ToString(CultureInfo.InvariantCulture));
                        RefreshShaderCacheInfoAsync();
                        UpdatePrecompileUiLive();
                        RebuildNav();
                        UpdateBottomActionBar();
                        SetStatus(_precompileSummaryText, _precompileOk ? Theme.AccentGreen : Theme.AccentRed);
                    }));
                });

            if (proc == null)
            {
                _lastRunFailed = true;
                AppendConsoleLog("stderr", T("err_nogame"));
                UpdateBottomActionBar();
                MessageBox.Show(this, T("err_nogame"), "Garuda Launcher", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _activeProcess = proc;
            _activeKind = "shaders";
            _activeStartUtc = DateTime.UtcNow;
            if (_activeTab != "home" && _activeTab != "console")
                SwitchTab("home");
            else if (_activeTab == "home")
                SwitchTab("home");
            UpdatePrecompileUiLive();
            RebuildNav();
            UpdateBottomActionBar();
        }

        // ======================= TAB 1: HOME / QUICK PLAY =======================
        private UIElement BuildHomePage()
        {
            var wrap = new StackPanel();
            wrap.Children.Add(PageTitle(T("home_welcome")));
            wrap.Children.Add(PageSub(T("home_tagline")));

            // Hero status & action bar
            var hero = new StackPanel();
            string iR, oR, sT, cR;
            _cfg.GetResolutionInfo(out iR, out oR, out sT, out cR);

            // Whiskey hero head: eyebrow + "Ready to launch"
            bool heroRunning = IsProcessRunning();
            hero.Children.Add(new TextBlock
            {
                Text = EngineEyebrow(), Foreground = ThemePalette.IsGlass ? Theme.Lighten(Theme.AccentCyan, 0.35) : Theme.AccentCyan,
                FontSize = 10.5, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 3)
            });
            hero.Children.Add(new TextBlock
            {
                Text = heroRunning ? T("hero_running") : T("hero_ready"), Foreground = Theme.TextPri,
                FontSize = 23, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 10)
            });

            var pillRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
            Action<string, SolidColorBrush, string> addHeroPill = delegate(string txt, SolidColorBrush fg, string bgHex)
            {
                var p = MakePill(txt, fg, bgHex);
                p.Margin = new Thickness(0, 0, 8, 6);
                pillRow.Children.Add(p);
            };
            addHeroPill(AmerBackend.IsLarpEngine(_cfg.RunnerPath) ? "Engine: LARP More Better" : "Engine: Garuda",
                AmerBackend.IsLarpEngine(_cfg.RunnerPath) ? Theme.AccentAmber : Theme.AccentCyan,
                AmerBackend.IsLarpEngine(_cfg.RunnerPath) ? "#22F59E0B" : "#2238BDF8");
            addHeroPill(_cfg.Console == "series-s" ? "Xbox Series S" : (_cfg.Ps5Pro ? "PS5 Pro" : "Xbox Series X"), Theme.AccentCyan, "#2238BDF8");
            addHeroPill(_cfg.GetShortResLabel(), Theme.AccentPurple, "#22A855F7");
            addHeroPill("DLSS: " + _cfg.DlssMode.ToUpperInvariant() + (_cfg.DlssMode != "off" ? " (" + (string.IsNullOrEmpty(_cfg.DlssPreset) ? "Default" : _cfg.DlssPreset.ToUpperInvariant()) + ")" : ""),
                _cfg.DlssMode == "off" ? Theme.TextSec : Theme.AccentCyan, "#1E334155");
            if (!string.IsNullOrEmpty(_cfg.DlssInt8) && _cfg.DlssInt8 != "off" && (!AmerBackend.IsAmer(_cfg.RunnerPath) || AmerBackend.IsVodka(_cfg.RunnerPath)))
                addHeroPill("INT8: " + _cfg.DlssInt8.ToUpperInvariant(), Theme.AccentPurple, "#22A855F7");
            if (_cfg.FgMode != "0")
                addHeroPill("FG " + _cfg.FgMode + "x (" + _cfg.FgType.ToUpperInvariant() + ")", Theme.AccentPink, "#26F43F5E");
            addHeroPill("FPS: " + (_cfg.FpsCap == "1000" ? "Uncapped" : _cfg.FpsCap), Theme.AccentGreen, "#2222C55E");
            addHeroPill(_cfg.PerfMode == "auto" ? T("opt_engine_auto") : T("opt_custom_override"),
                _cfg.PerfMode == "auto" ? Theme.AccentGreen : Theme.AccentAmber,
                _cfg.PerfMode == "auto" ? "#1E22C55E" : "#22F59E0B");
            if (_cfg.FirstPerson)
                addHeroPill("FPV (F7)", Theme.AccentCyan, "#2238BDF8");
            if (_cfg.ModsDisabled)
                addHeroPill("NO MODS", Theme.AccentAmber, "#22F59E0B");
            hero.Children.Add(pillRow);

            hero.Children.Add(new TextBlock
            {
                Text = iR + "  ->  " + oR + "   (" + sT + ")",
                Foreground = Theme.TextSec, FontSize = 12, Margin = new Thickness(0, 0, 0, 12), TextWrapping = TextWrapping.Wrap
            });

            var btnRow = new WrapPanel();
            string playHeroLabel = IsProcessRunning() ? ("■  " + T("btn_stop")) : ("▶  " + T("btn_play"));
            var playBtn = MakeAccentBtn(ActionLbl("Y", playHeroLabel), Theme.PlayGrad(), "#FFFB7185", 42, DoLaunchOrStop);
            playBtn.FontSize = 13.5; playBtn.FontWeight = FontWeights.Bold;
            playBtn.Margin = new Thickness(0, 0, 10, 6);
            playBtn.Effect = new DropShadowEffect { Color = Theme.C("#FFF43F5E"), BlurRadius = 14, ShadowDepth = 0, Opacity = 0.38 };
            btnRow.Children.Add(playBtn);
            RegisterNavButton("home:play", playBtn, DoLaunchOrStop);

            Action saveAct = delegate
            {
                CoreServices.SaveConfig(_cfg, _padLayout);
                SetStatus(T("msg_saved"), Theme.AccentGreen);
            };
            var saveBtn = MakeAccentBtn(ActionLbl("X", "💾  " + T("btn_save_cfg")), Theme.BlueGrad(), "#FF38BDF8", 42, saveAct);
            saveBtn.Margin = new Thickness(0, 0, 10, 6);
            btnRow.Children.Add(saveBtn);
            RegisterNavButton("home:save", saveBtn, saveAct);

            Action refAct = delegate
            {
                _sys = CoreServices.ProbeSystem(_cfg.RunnerPath);
                GamepadBridge.InvalidateDeviceCache();
                PollAndApplyHotplug(true);
                SwitchTab("home");
            };
            var refBtn = MakeGhostBtn(ActionLbl("LS", "🔍  " + T("btn_check_sys")), 42, refAct);
            refBtn.Margin = new Thickness(0, 0, 8, 6);
            btnRow.Children.Add(refBtn);
            RegisterNavButton("home:refresh", refBtn, refAct);

            Action openRtAct = delegate { SwitchTab("runtimes"); };
            var bRt = MakeGhostBtn("📦  " + T("btn_open_runtimes"), 42, openRtAct);
            bRt.Margin = new Thickness(0, 0, 8, 6);
            btnRow.Children.Add(bRt);
            RegisterNavButton("home:runtimes", bRt, openRtAct);

            Action openConAct = delegate { SwitchTab("console"); };
            var bCon = MakeGhostBtn("🖥  " + T("btn_open_console"), 42, openConAct);
            bCon.Margin = new Thickness(0, 0, 8, 6);
            btnRow.Children.Add(bCon);
            RegisterNavButton("home:console", bCon, openConAct);

            // GitHub update: check here; when a newer release is known, the button installs it (release package)
            // or opens its page (developer install).
            bool updNewer = _update != null && Updater.IsNewer(_update);
            Action updAct;
            Button bUpd;
            if (updNewer)
            {
                UpdateInfo uu = _update;
                updAct = Updater.CanSelfUpdate
                    ? (Action)delegate { RunUpdate(true, 0); }
                    : delegate { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(uu.HtmlUrl) { UseShellExecute = true }); } catch { } };
                bUpd = MakeAccentBtn("⬇  " + TF("upd_home_available", uu.Version), Theme.PlayGrad(), "#FFFB7185", 42, updAct);
            }
            else
            {
                updAct = delegate { _updateManual = true; RunUpdate(false, 0); };
                bUpd = MakeGhostBtn("↻  " + (_updateState == "checking" ? T("upd_checking") : T("upd_btn_check")), 42, updAct);
            }
            bUpd.Margin = new Thickness(0, 0, 8, 6);
            _homeUpdateButton = bUpd;
            btnRow.Children.Add(bUpd);
            RegisterNavButton("home:update", bUpd, updAct);

            hero.Children.Add(btnRow);
            hero.Children.Add(BuildUpdateProgress(false));
            wrap.Children.Add(MakeCard(hero));
            wrap.Children.Add(BuildHddCacheWarningBanner());
            wrap.Children.Add(BuildPrecompileProgressCard());

            // Whiskey dashboard: stat tiles, then Quick Launch Options | Memory & Session Guards
            wrap.Children.Add(BuildDashTelemetryRow());
            wrap.Children.Add(BuildQuickLaunchAndGuards());

            // Vodka-style Quick Settings Card (clean dropdowns & toggles, zero rigid boxed wall)
            var qCard = new StackPanel();
            var qHead = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            qHead.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            qHead.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            qHead.Children.Add(new TextBlock
            {
                Text = T("quick_settings_hdr"), Foreground = Theme.TextPri,
                FontSize = 15.5, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center
            });
            Action allSetAct = delegate { _settingsSubTab = "graphics"; SwitchTab("settings"); };
            var bAllSet = MakeGhostBtn("⚙  " + T("btn_all_settings"), 30, allSetAct);
            Grid.SetColumn(bAllSet, 1);
            qHead.Children.Add(bAllSet);
            RegisterNavButton("home:all_settings", bAllSet, allSetAct);
            qCard.Children.Add(qHead);

            var cbEngineHome = MakeCombo(310, new[] {
                new ComboOpt("garuda", T("eng_opt_garuda")),
                new ComboOpt("larp", T("eng_opt_larp"))
            }, _cfg.EngineChoice, delegate(string eng)
            {
                if (eng == "larp" && string.IsNullOrEmpty(AmerBackend.FindLarpRunner(_cfg.LarpRunnerPath)))
                {
                    _cfg.EngineChoice = "larp";
                    _settingsSubTab = "paths";
                    SwitchTab("settings");
                    SetStatus(T("eng_larp_missing"), Theme.AccentAmber);
                    return;
                }
                ApplyEngineChoice(eng);
            });
            RegisterNavCombo("home:engine", cbEngineHome);
            qCard.Children.Add(MakeSettingRow(T("eng_pick_title"), T("eng_pick_help"), cbEngineHome));

            string activePresetId = DetectActiveQuickPresetId();
            var cbQuickPreset = MakeCombo(310, new[] {
                new ComboOpt("custom", T("opt_preset_custom")),
                new ComboOpt("ss_1080_nat", T("p_ss_1080_nat_t") + " (1080p Native)"),
                new ComboOpt("ss_1080_dlaa", T("p_ss_1080_dlaa_t")),
                new ComboOpt("ss_q", T("p_ss_q_t") + " (720p -> 1080p)"),
                new ComboOpt("ss_q_fg", T("p_ss_q_fg_t")),
                new ComboOpt("sx_native", T("p_sx_1080_nat_t")),
                new ComboOpt("sx_q_fg", T("p_sx_q_fg_t"))
            }, activePresetId, delegate(string v)
            {
                if (v != "custom")
                {
                    _cfg.ApplyQuickPreset(v);
                    if (IsUserBusyInUi()) _pendingUiRebuild = true;
                    else SwitchTab("home");
                }
            });
            RegisterNavCombo("home:quick_preset", cbQuickPreset);
            qCard.Children.Add(MakeSettingRow(T("lbl_quick_preset"), T("h_quick_preset"), cbQuickPreset));

            // Console profile and FPS cap moved to Quick Launch Options (segmented, Whiskey style) above.

            var homeResList = new List<ComboOpt>();
            bool isSub720Res = (_cfg.ResMode == "ss_626_dlss" || _cfg.ResMode == "ss_540_dlss" || _cfg.ResMode == "ss_360_dlss"
                || _cfg.ResMode == "sx_626_dlss" || _cfg.ResMode == "sx_540_dlss" || _cfg.ResMode == "sx_360_dlss");
            if (isSub720Res)
                homeResList.Add(new ComboOpt("__settings_sub720__", T("opt_sub720_in_settings")));
            if (_cfg.Console == "series-s")
            {
                homeResList.Add(new ComboOpt("ss_1080_nat", "1920x1080 Native 1:1 SDR"));
                homeResList.Add(new ComboOpt("ss_1080_dlaa", "1920x1080 DLAA"));
                homeResList.Add(new ComboOpt("ss_720_dlss", "1280x720 -> 1080p (DLSS Quality)"));
                homeResList.Add(new ComboOpt("ss_720_nat", "1280x720 Native"));
            }
            else
            {
                homeResList.Add(new ComboOpt("sx_1080_nat", "1920x1080 Native 1:1 SDR"));
                homeResList.Add(new ComboOpt("sx_1080_dlaa", "1920x1080 DLAA"));
                homeResList.Add(new ComboOpt("sx_720_dlss", "1280x720 -> 1080p (DLSS Quality)"));
                homeResList.Add(new ComboOpt("sx_1080_1440", "1080p -> 2560x1440 (QHD Upscale)"));
                homeResList.Add(new ComboOpt("sx_1440", "2560x1440 QHD"));
                homeResList.Add(new ComboOpt("sx_4k", "3840x2160 4K UHD"));
            }
            var cbHomeRes = MakeCombo(310, homeResList.ToArray(), isSub720Res ? "__settings_sub720__" : _cfg.ResMode, delegate(string v)
            {
                if (v == "__settings_sub720__") return;
                _cfg.SetResMode(v);
                UpdateInputShellChrome();
                if (IsUserBusyInUi()) _pendingUiRebuild = true;
                else SwitchTab("home");
            });
            RegisterNavCombo("home:res_pick", cbHomeRes);
            qCard.Children.Add(MakeSettingRow(T("lbl_res_scale"), T("h_res_scale"), cbHomeRes));

            var homeDlssList = new List<ComboOpt>();
            bool isSub720Dlss = (_cfg.DlssMode == "balanced" || _cfg.DlssMode == "performance" || _cfg.DlssMode == "ultraperformance");
            if (isSub720Dlss)
                homeDlssList.Add(new ComboOpt("__settings_sub720__", T("opt_sub720_in_settings")));
            homeDlssList.Add(new ComboOpt("off", "Off (Native / No DLSS)"));
            homeDlssList.Add(new ComboOpt("dlaa", "DLAA (100% Native AI AA)"));
            homeDlssList.Add(new ComboOpt("quality", "Quality (66.7% — 720p->1080p)"));
            var cbHomeDlss = MakeCombo(310, homeDlssList.ToArray(), isSub720Dlss ? "__settings_sub720__" : _cfg.DlssMode, delegate(string v)
            {
                if (v == "__settings_sub720__") return;
                _cfg.SetDlssMode(v);
                if (IsUserBusyInUi()) _pendingUiRebuild = true;
                else SwitchTab("home");
            });
            RegisterNavCombo("home:dlss_pick", cbHomeDlss);
            qCard.Children.Add(MakeSettingRow(T("lbl_quick_upscaler"), T("h_quick_upscaler"), cbHomeDlss));

            var cbHomeFg = MakeCombo(310, FgModeOptions(), _cfg.FgMode, delegate(string v)
            {
                _cfg.FgMode = v;
                if (IsUserBusyInUi()) _pendingUiRebuild = true;
                else SwitchTab("home");
            });
            RegisterNavCombo("home:fg_pick", cbHomeFg);
            qCard.Children.Add(MakeSettingRow(T("lbl_quick_fg"), T("h_quick_fg"), cbHomeFg));


            var chkHomeFpv = MakeToggle(_cfg.FirstPerson, delegate(bool b)
            {
                _cfg.FirstPerson = b;
                TitleSettingsIni.SaveFrom(_cfg);
                SetStatus(TF("msg_settings_ini_saved", Paths.TitleSettingsFile), Theme.AccentCyan);
            });
            RegisterNavCheck("home:fpv_toggle", chkHomeFpv);
            qCard.Children.Add(MakeSettingRow(T("lbl_quick_fpv"), T("h_quick_fpv"), chkHomeFpv));

            bool subReady = AmerBackend.SubtitlePackReady(_cfg.RunnerPath);
            var cbHomeSub = MakeCombo(310, new[] {
                new ComboOpt("en", T("sub_en")),
                new ComboOpt("id", T("sub_id"))
            }, _cfg.SubtitleLang, delegate(string v)
            {
                _cfg.SubtitleLang = v;
                AutoSaveConfig();
                SetStatus(T(v == "id" && !AmerBackend.SubtitlePackReady(_cfg.RunnerPath) ? "sub_unavailable" : "sub_saved"), Theme.AccentCyan);
            });
            cbHomeSub.IsEnabled = subReady || _cfg.SubtitleLang == "id";
            RegisterNavCombo("home:sub_pick", cbHomeSub);
            qCard.Children.Add(MakeSettingRow(T("lbl_quick_sub"), T(subReady ? "h_quick_sub" : "h_quick_sub_na"), cbHomeSub));

            var cbHomePrompts = MakeCombo(310, new[] {
                new ComboOpt("playstation", T("prompts_ps")),
                new ComboOpt("xbox", T("prompts_xbox")),
                new ComboOpt("auto", T("prompts_auto")),
                new ComboOpt("keys", T("prompts_keys"))
            }, _cfg.Prompts, delegate(string v)
            {
                _cfg.Prompts = v;
                AutoSaveConfig();
                SetStatus(T("prompts_saved"), Theme.AccentCyan);
            });
            RegisterNavCombo("home:prompts_pick", cbHomePrompts);
            qCard.Children.Add(MakeSettingRow(T("lbl_quick_prompts"), T("h_quick_prompts"), cbHomePrompts));

            wrap.Children.Add(MakeCard(qCard));

            // Vodka-style compact clickable Readiness Facts Bar (zero hardware specs, zero CLI box)
            var factsBar = new WrapPanel();
            Action<string, string, SolidColorBrush, string, Action> addFactBtn = delegate(string navKey, string text, SolidColorBrush fg, string bgHex, Action onClick)
            {
                var pill = MakePill(text, fg, bgHex);
                pill.Margin = new Thickness(0, 0, 10, 6);
                pill.Cursor = Cursors.Hand;
                pill.MouseLeftButtonUp += delegate { onClick(); };
                RegisterNav(navKey, pill, onClick);
                factsBar.Children.Add(pill);
            };

            bool gameOk = File.Exists(System.IO.Path.Combine(_cfg.GameDir ?? "", "game_scarlett_master.exe"));
            string gameShort = string.IsNullOrEmpty(_cfg.GameDir) ? "—" : _cfg.GameDir;
            addFactBtn("home:fact_game", "📂  " + T("hw_game") + ": " + gameShort,
                gameOk ? Theme.TextPri : Theme.AccentRed, gameOk ? "#1E293B" : "#22EF4444",
                delegate { _settingsSubTab = "paths"; SwitchTab("settings"); });

            int rtVerified = GetVerifiedRuntimeCount();
            int rtMissing = GetMissingRuntimeCount();
            int rtTotal = (_runtimes != null && _runtimes.Count > 0) ? _runtimes.Count : 8;
            string rtText = (rtMissing == 0) ? (rtVerified + "/" + rtTotal + " " + T("st_ok")) : (rtVerified + "/" + rtTotal + " · " + rtMissing + " " + T("st_miss"));
            addFactBtn("home:fact_rt", "📦  " + T("hw_runtimes") + ": " + rtText,
                rtMissing == 0 ? Theme.AccentGreen : Theme.AccentAmber, rtMissing == 0 ? "#2222C55E" : "#22F59E0B",
                delegate { SwitchTab("runtimes"); });

            bool padOk = (_lastPad != null && _lastPad.Connected);
            string padRowText = padOk ? TF("pad_connected_fmt", _lastPad.DeviceName, _lastPad.Backend) : T("pad_km_mode");
            addFactBtn("home:fact_pad", (padOk ? "🎮  " : "⌨  ") + padRowText,
                padOk ? Theme.AccentGreen : Theme.AccentCyan, padOk ? "#2222C55E" : "#1F38BDF8",
                delegate { _settingsSubTab = "controls"; SwitchTab("settings"); });

            string runnerName = string.IsNullOrEmpty(_cfg.RunnerPath) ? "—" : (AmerBackend.IsAmer(_cfg.RunnerPath) ? "Garuda Engine" : System.IO.Path.GetFileName(_cfg.RunnerPath));
            bool heapHigh = _sys.NvHeapText.IndexOf("1024") >= 0 || _sys.NvHeapText.IndexOf("2048") >= 0;
            addFactBtn("home:fact_tools", "⚙  " + runnerName + "  •  NV Heap: " + _sys.NvHeapText,
                heapHigh ? Theme.TextSec : Theme.AccentAmber, "#1E293B",
                delegate { SwitchTab("tools"); });

            wrap.Children.Add(MakeCard(factsBar, 14, 0));
            return wrap;
        }

        private string DetectActiveQuickPresetId()
        {
            if (_cfg.Console == "series-s" && _cfg.ResMode == "ss_1080_nat" && _cfg.FgMode == "0") return "ss_1080_nat";
            if (_cfg.Console == "series-s" && _cfg.ResMode == "ss_1080_dlaa" && _cfg.FgMode == "0") return "ss_1080_dlaa";
            if (_cfg.Console == "series-s" && _cfg.ResMode == "ss_720_dlss" && _cfg.FgMode == "0") return "ss_q";
            if (_cfg.Console == "series-s" && _cfg.ResMode == "ss_720_dlss" && _cfg.FgMode == "2") return "ss_q_fg";
            if (_cfg.Console == "series-x" && _cfg.ResMode == "sx_1080_nat" && _cfg.FgMode == "0") return "sx_native";
            if (_cfg.Console == "series-x" && _cfg.ResMode == "sx_720_dlss" && _cfg.FgMode == "2") return "sx_q_fg";
            return "custom";
        }

        private void AddStatusRow(StackPanel p, string k, string v, SolidColorBrush fg, string bgHex)
        {
            var g = new Grid { Margin = new Thickness(0, 3.5, 0, 3.5) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(128) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.Children.Add(new TextBlock { Text = k, Foreground = Theme.TextSec, FontSize = 11.8, VerticalAlignment = VerticalAlignment.Center });
            var pill = MakePill(v, fg, bgHex);
            pill.HorizontalAlignment = HorizontalAlignment.Left;
            Grid.SetColumn(pill, 1);
            g.Children.Add(pill);
            p.Children.Add(g);
        }

        // ======================= TAB 2: SETTINGS (VODKA-STYLE SUB-TABS) =======================
        private UIElement BuildSettingsPage()
        {
            var wrap = new StackPanel();

            var hdrGrid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            hdrGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hdrGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var titleStack = new StackPanel();
            titleStack.Children.Add(PageTitle(T("nav_settings")));
            hdrGrid.Children.Add(titleStack);

            var rightHdr = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            var syncPill = MakePill("✓  " + T("sync_autosaved"), Theme.AccentGreen, "#1E22C55E");
            syncPill.Margin = new Thickness(0, 0, 10, 0);
            syncPill.VerticalAlignment = VerticalAlignment.Center;
            rightHdr.Children.Add(syncPill);

            Action rstSubAct = delegate { ResetActiveSettingsSubTab(); };
            var bResetTab = MakeGhostBtn(ActionLbl("A", "↺  " + T("btn_reset_tab")), 30, rstSubAct);
            RegisterNavButton("settings:reset_tab", bResetTab, rstSubAct);
            rightHdr.Children.Add(bResetTab);
            Grid.SetColumn(rightHdr, 1);
            hdrGrid.Children.Add(rightHdr);
            wrap.Children.Add(hdrGrid);

            // Vodka-style horizontal underline sub-tab bar
            var tabStripBorder = new Border
            {
                BorderBrush = Theme.BorderCard, BorderThickness = new Thickness(0, 0, 0, 1),
                Margin = new Thickness(0, 0, 0, 14)
            };
            var tabStrip = new WrapPanel();
            string[,] subTabs = new string[,]
            {
                { "graphics", "stab_graphics" },
                { "upscaling", "stab_upscaling" },
                { "controls", "stab_controls" },
                { "paths", "stab_paths" },
                { "advanced", "stab_advanced" }
            };
            for (int i = 0; i < subTabs.GetLength(0); i++)
            {
                string stKey = subTabs[i, 0];
                string stLbl = T(subTabs[i, 1]);
                bool isSel = (_settingsSubTab == stKey);
                var stText = new TextBlock
                {
                    Text = stLbl,
                    Foreground = isSel ? Theme.TextPri : Theme.TextSec,
                    FontSize = 12.6,
                    FontWeight = isSel ? FontWeights.Bold : FontWeights.Medium
                };
                var stBd = new Border
                {
                    Background = isSel ? (Brush)Theme.B("#1A38BDF8") : Brushes.Transparent,
                    BorderBrush = isSel ? (Brush)Theme.AccentCyan : Brushes.Transparent,
                    BorderThickness = new Thickness(0, 0, 0, 2.5),
                    CornerRadius = new CornerRadius(6, 6, 0, 0),
                    Padding = new Thickness(14, 8, 14, 8),
                    Margin = new Thickness(0, 0, 4, -1),
                    Cursor = Cursors.Hand,
                    Child = stText
                };
                Action pickSub = delegate
                {
                    _settingsSubTab = stKey;
                    SwitchTab("settings");
                };
                stBd.MouseEnter += delegate { if (!isSel) { stText.Foreground = Theme.TextPri; stBd.Background = Theme.B("#1038BDF8"); } };
                stBd.MouseLeave += delegate { if (!isSel) { stText.Foreground = Theme.TextSec; stBd.Background = Brushes.Transparent; } };
                stBd.MouseLeftButtonUp += delegate { pickSub(); };
                RegisterNav("settings:sub:" + stKey, stBd, pickSub);
                tabStrip.Children.Add(stBd);
            }
            tabStripBorder.Child = tabStrip;
            wrap.Children.Add(tabStripBorder);

            switch (_settingsSubTab)
            {
                case "upscaling": wrap.Children.Add(BuildSettingsUpscalingTab()); break;
                case "controls": wrap.Children.Add(BuildSettingsControlsTab()); break;
                case "paths": wrap.Children.Add(BuildSettingsPathsTab()); break;
                case "advanced": wrap.Children.Add(BuildSettingsAdvancedTab()); break;
                default: wrap.Children.Add(BuildSettingsGraphicsTab()); break;
            }
            return wrap;
        }

        private void ResetActiveSettingsSubTab()
        {
            if (_settingsSubTab == "upscaling")
            {
                _cfg.SetDlssMode("off");
                _cfg.DlssPreset = "auto";
                _cfg.DlssInt8 = "off";
                _cfg.FgMode = "0";
                _cfg.FgType = "auto";
                _cfg.MfgUnlocker = false;
                _cfg.FgHudless = true;
                _cfg.SyncPresentFg = false;
                _cfg.FpsOverlayMode = "3";
                _cfg.ShowPanel = false;
            }
            else if (_settingsSubTab == "controls")
            {
                for (int i = 0; i < _bindings.Count; i++)
                    _bindings[i].Value = _bindings[i].DefaultValue;
                _sensitivity = 0.135;
                _cfg.ControlsMode = "auto";
                _cfg.MnkEnabled = true;
                _cfg.MouseCapture = true;
                _cfg.MouseInvertY = false;
                _cfg.ImeEnglish = true;
                _padLayout.UseCustomPadButtons = false;
                _effectiveUiMode = GamepadBridge.ResolveEffectiveUiMode(_cfg, _lastPad);
                _effectiveGlyphStyle = GamepadBridge.ResolveEffectiveGlyphStyle(_cfg, _padLayout, _lastPad);
                UpdateInputShellChrome();
            }
            else if (_settingsSubTab == "paths")
            {
                _cfg.RunnerPath = CoreServices.DefaultReleaseRunner();
                _cfg.ExtraOverrides = "";
                _cfg.SaveLog = false;
            }
            else if (_settingsSubTab == "advanced")
            {
                _cfg.ResetPerfToEngineDefault();
                _cfg.HighPriority = false;
            }
            else
            {
                _cfg.ApplyQuickPreset("ss_1080_nat");
                _cfg.ResetPostFxAndFpvToDefault();
                _cfg.ResetVisualsToEngineDefault();
                TitleSettingsIni.SaveFrom(_cfg);
            }
            CoreServices.SaveConfig(_cfg, _padLayout);
            SwitchTab("settings");
            SetStatus(T("msg_saved"), Theme.AccentCyan);
        }

        private UIElement BuildSettingsGraphicsTab()
        {
            var wrap = new StackPanel();
            wrap.Children.Add(PageSub(T("xbox_sub")));

            // Series S vs Series X cards (R1: non-VRAM notes)
            var cGrid = new Grid { Margin = new Thickness(0, 0, 0, 16) };
            cGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            cGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            cGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            cGrid.Children.Add(BuildConsoleCard("series-s", T("ss_name"), T("ss_badge"), Theme.AccentCyan, T("ss_pros"), T("ss_cons"), T("ss_mem_note")));
            var sxCard = BuildConsoleCard("series-x", T("sx_name"), T("sx_badge"), Theme.AccentPurple, T("sx_pros"), T("sx_cons"), T("sx_mem_note"));
            Grid.SetColumn(sxCard, 2);
            cGrid.Children.Add(sxCard);
            // PS5 Pro (VODKA v0.8.0): Series X + its detail overrides; VODKA warns below 11.5 GiB of VRAM
            long vramMb = AmerBackend.GpuVramMb();
            string proMem = (vramMb > 0 && vramMb < 11776) ? TF("ps5_mem_warn", (vramMb / 1024.0).ToString("0.#", CultureInfo.InvariantCulture)) : T("ps5_mem_note");
            var proCard = BuildConsoleCard("ps5-pro", T("ps5_name"), T("ps5_badge"), Theme.AccentAmber, T("ps5_pros"), T("ps5_cons"), proMem);
            Grid.SetColumn(proCard, 4);
            cGrid.Children.Add(proCard);
            wrap.Children.Add(cGrid);

            string iR, oR, sT, cR;
            _cfg.GetResolutionInfo(out iR, out oR, out sT, out cR);
            wrap.Children.Add(new TextBlock { Text = T("res_section"), Foreground = Theme.TextPri, FontSize = 15.5, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 2, 0, 4) });
            wrap.Children.Add(new TextBlock { Text = TF("res_active_info", iR, oR, sT), Foreground = Theme.AccentCyan, FontSize = 12, Margin = new Thickness(0, 0, 0, 12), TextWrapping = TextWrapping.Wrap });

            var rPanel = new StackPanel();
            if (_cfg.Console == "series-s")
            {
                rPanel.Children.Add(BuildResOption("ss_1080_nat", T("r_ss_1080_nat"), "1920x1080 1:1", T("r_ss_1080_nat_d"), "NATIVE"));
                rPanel.Children.Add(BuildResOption("ss_1080_dlaa", T("r_ss_1080_dlaa"), "1920x1080 DLAA", T("r_ss_1080_dlaa_d"), "DLAA"));
                rPanel.Children.Add(BuildResOption("ss_720_dlss", T("r_ss_720_dlss"), "1280x720 -> 1080p", T("r_ss_720_dlss_d"), "QUALITY"));
                rPanel.Children.Add(BuildResOption("ss_626_dlss", T("r_ss_626_dlss"), "1113x626 -> 1080p", T("r_ss_626_dlss_d"), "BALANCED"));
                rPanel.Children.Add(BuildResOption("ss_540_dlss", T("r_ss_540_dlss"), "960x540 -> 1080p", T("r_ss_540_dlss_d"), "PERF"));
                rPanel.Children.Add(BuildResOption("ss_360_dlss", T("r_ss_360_dlss"), "640x360 -> 1080p", T("r_ss_360_dlss_d"), "ULTRA PERF"));
                rPanel.Children.Add(BuildResOption("ss_720_nat", T("r_ss_720_nat"), "1280x720 Native", T("r_ss_720_nat_d"), "720P"));
            }
            else
            {
                rPanel.Children.Add(BuildResOption("sx_1080_nat", T("r_sx_1080_nat"), "1920x1080 Native", T("r_sx_1080_nat_d"), "NATIVE"));
                rPanel.Children.Add(BuildResOption("sx_1080_dlaa", T("r_sx_1080_dlaa"), "1920x1080 DLAA", T("r_sx_1080_dlaa_d"), "DLAA"));
                rPanel.Children.Add(BuildResOption("sx_720_dlss", T("r_sx_720_dlss"), "1280x720 -> 1080p", T("r_sx_720_dlss_d"), "QUALITY"));
                rPanel.Children.Add(BuildResOption("sx_626_dlss", T("r_sx_626_dlss"), "1113x626 -> 1080p", T("r_sx_626_dlss_d"), "BALANCED"));
                rPanel.Children.Add(BuildResOption("sx_540_dlss", T("r_sx_540_dlss"), "960x540 -> 1080p", T("r_sx_540_dlss_d"), "PERF"));
                rPanel.Children.Add(BuildResOption("sx_360_dlss", T("r_sx_360_dlss"), "640x360 -> 1080p", T("r_sx_360_dlss_d"), "ULTRA PERF"));
                rPanel.Children.Add(BuildResOption("sx_1080_1440", T("r_sx_1080_1440"), "1080p -> 2560x1440", T("r_sx_1080_1440_d"), "1440P UP"));
                rPanel.Children.Add(BuildResOption("sx_1440", T("r_sx_1440"), "2560x1440 QHD", T("r_sx_1440_d"), "QHD"));
                rPanel.Children.Add(BuildResOption("sx_4k", T("r_sx_4k"), "3840x2160 4K", T("r_sx_4k_d"), "4K"));
            }
            wrap.Children.Add(rPanel);

            // Display Mode & FPS Cap
            var disp = new StackPanel();
            disp.Children.Add(CardTitle(T("grp_disp_opts")));
            var cbDisp = MakeCombo(240, new[] {
                new ComboOpt("windowed", "Windowed (Normal)"),
                new ComboOpt("borderless", "Borderless Fullscreen")
            }, _cfg.DisplayMode, delegate(string v) { _cfg.DisplayMode = v; });
            RegisterNavCombo("settings:disp_mode", cbDisp);
            disp.Children.Add(MakeSettingRow(T("lbl_display_mode"), T("h_disp_mode"), cbDisp));

            var cbHz = MakeCombo(340, new[] {
                new ComboOpt("auto", T("opt_hz_auto")),
                new ComboOpt("120", T("opt_hz_120")),
                new ComboOpt("60", T("opt_hz_60"))
            }, _cfg.GameRefresh, delegate(string v) { _cfg.GameRefresh = v; });
            RegisterNavCombo("settings:game_hz", cbHz);
            disp.Children.Add(MakeSettingRow(T("lbl_game_hz"), T("h_game_hz"), cbHz));

            var cbFps = MakeCombo(240, new[] {
                new ComboOpt("20", "20 FPS (Base + FG)"),
                new ComboOpt("30", "30 FPS (Console Target)"),
                new ComboOpt("40", "40 FPS"),
                new ComboOpt("60", "60 FPS"),
                new ComboOpt("120", "120 FPS"),
                new ComboOpt("1000", "Uncapped (1000)")
            }, _cfg.FpsCap, delegate(string v) { _cfg.FpsCap = v; });
            RegisterNavCombo("settings:fps_cap", cbFps);
            disp.Children.Add(MakeSettingRow(T("lbl_fps_cap"), null, cbFps));

            var chkVsync = MakeToggle(_cfg.Vsync, delegate(bool b) { _cfg.Vsync = b; });
            RegisterNavCheck("settings:vsync", chkVsync);
            disp.Children.Add(MakeSettingRow(T("lbl_vsync"), T("h_vsync"), chkVsync));

            var chkAllowTear = MakeToggle(_cfg.AllowTearing, delegate(bool b) { _cfg.AllowTearing = b; });
            RegisterNavCheck("settings:allow_tearing", chkAllowTear);
            disp.Children.Add(MakeSettingRow(T("lbl_allow_tearing"), T("h_allow_tearing"), chkAllowTear));

            var chkAutoMin = MakeToggle(_cfg.AutoMinimizeOnPlay, delegate(bool b) { _cfg.AutoMinimizeOnPlay = b; });
            RegisterNavCheck("settings:automin", chkAutoMin);
            disp.Children.Add(MakeSettingRow(T("lbl_automin"), T("h_automin"), chkAutoMin));
            wrap.Children.Add(MakeCard(disp, 16, 14));

            // First-Person View (R2) & Post-Processing / Screen Effects (R3)
            var pfx = new StackPanel();
            var pfxHead = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            pfxHead.Children.Add(CardTitle(T("grp_postfx")));
            Action rstPfxAct = delegate
            {
                _cfg.ResetPostFxAndFpvToDefault();
                TitleSettingsIni.SaveFrom(_cfg);
                _settingsSubTab = "graphics";
                SwitchTab("settings");
                SetStatus(TF("msg_settings_ini_saved", Paths.TitleSettingsFile), Theme.AccentCyan);
            };
            var rstPfxBtn = MakeGhostBtn(ActionLbl("A", "↺  " + T("btn_reset_postfx")), 28, rstPfxAct);
            rstPfxBtn.HorizontalAlignment = HorizontalAlignment.Right;
            rstPfxBtn.VerticalAlignment = VerticalAlignment.Top;
            pfxHead.Children.Add(rstPfxBtn);
            RegisterNavButton("settings:rst_postfx", rstPfxBtn, rstPfxAct);
            pfx.Children.Add(pfxHead);

            pfx.Children.Add(new TextBlock
            {
                Text = T("h_postfx_grp"), Foreground = Theme.TextSec, FontSize = 11.2,
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
            });

            Action syncTitleIni = delegate
            {
                TitleSettingsIni.SaveFrom(_cfg);
                SetStatus(TF("msg_settings_ini_saved", Paths.TitleSettingsFile), Theme.AccentCyan);
            };

            // Which of these the chosen engine reads: the performance engine knows first_person and the
            // motion blur keys only; the visual-quality engine reads all of them. Lighting is the old engine's.
            bool perfEngine = AmerBackend.IsAmer(_cfg.RunnerPath) && !AmerBackend.IsVodka(_cfg.RunnerPath);
            bool larpEngine = AmerBackend.IsAmer(_cfg.RunnerPath);
            var chkFpv = MakeToggle(_cfg.FirstPerson, delegate(bool b) { _cfg.FirstPerson = b; syncTitleIni(); });
            RegisterNavCheck("settings:fpv", chkFpv);
            pfx.Children.Add(MakeSettingRow(T("lbl_fpv"), T("h_fpv"), chkFpv));

            var chkMb = MakeToggle(_cfg.MotionBlur, delegate(bool b) { _cfg.MotionBlur = b; syncTitleIni(); });
            RegisterNavCheck("settings:motion_blur", chkMb);
            pfx.Children.Add(MakeSettingRow(T("lbl_motion_blur"), T("h_motion_blur"), chkMb));

            var cbMbLim = MakeCombo(200, new[] {
                new ComboOpt("default", "Default (16)"), new ComboOpt("4", "4"), new ComboOpt("8", "8"),
                new ComboOpt("12", "12"), new ComboOpt("16", "16"), new ComboOpt("24", "24"), new ComboOpt("32", "32")
            }, _cfg.MotionBlurLimit, delegate(string v) { _cfg.MotionBlurLimit = v; syncTitleIni(); });
            RegisterNavCombo("settings:mb_limit", cbMbLim);
            pfx.Children.Add(MakeSettingRow(T("lbl_mb_limit"), T("h_mb_limit"), cbMbLim));

            var cbMbScale = MakeCombo(200, new[] {
                new ComboOpt("default", "Default (1.0)"), new ComboOpt("0.25", "0.25"), new ComboOpt("0.5", "0.5"),
                new ComboOpt("0.75", "0.75"), new ComboOpt("1", "1.0"), new ComboOpt("1.5", "1.5"), new ComboOpt("2", "2.0")
            }, _cfg.MotionBlurScale, delegate(string v) { _cfg.MotionBlurScale = v; syncTitleIni(); });
            RegisterNavCombo("settings:mb_scale", cbMbScale);
            pfx.Children.Add(MakeSettingRow(T("lbl_mb_scale"), T("h_mb_scale"), cbMbScale));

            var chkDof = MakeToggle(_cfg.DepthOfField, delegate(bool b) { _cfg.DepthOfField = b; syncTitleIni(); });
            if (!perfEngine) RegisterNavCheck("settings:dof", chkDof);
            if (!perfEngine) pfx.Children.Add(MakeSettingRow(T("lbl_dof"), T("h_dof"), chkDof));

            var chkVig = MakeToggle(_cfg.Vignette, delegate(bool b) { _cfg.Vignette = b; syncTitleIni(); });
            if (!perfEngine) RegisterNavCheck("settings:vignette", chkVig);
            if (!perfEngine) pfx.Children.Add(MakeSettingRow(T("lbl_vignette"), T("h_vignette"), chkVig));

            var chkAimVig = MakeToggle(_cfg.AimVignette, delegate(bool b) { _cfg.AimVignette = b; syncTitleIni(); });
            if (!perfEngine) RegisterNavCheck("settings:aim_vignette", chkAimVig);
            if (!perfEngine) pfx.Children.Add(MakeSettingRow(T("lbl_aim_vignette"), T("h_aim_vignette"), chkAimVig));

            var chkDarkEdges = MakeToggle(_cfg.DarkEdges, delegate(bool b) { _cfg.DarkEdges = b; syncTitleIni(); });
            if (!perfEngine) RegisterNavCheck("settings:dark_edges", chkDarkEdges);
            if (!perfEngine) pfx.Children.Add(MakeSettingRow(T("lbl_dark_edges"), T("h_dark_edges"), chkDarkEdges));

            var chkHeatHaze = MakeToggle(_cfg.HeatHaze, delegate(bool b) { _cfg.HeatHaze = b; syncTitleIni(); });
            if (!perfEngine) RegisterNavCheck("settings:heat_haze", chkHeatHaze);
            if (!perfEngine) pfx.Children.Add(MakeSettingRow(T("lbl_heat_haze"), T("h_heat_haze"), chkHeatHaze));
            wrap.Children.Add(MakeCard(pfx));

            // World & Performance Live Scales (synced with settings.ini)
            var worldCard = new StackPanel();
            worldCard.Children.Add(CardTitle(T("grp_world_live")));
            string worldDef = _cfg.Language == "en" ? "Default (100%)" : "Default (100%)";
            var cbDrawScale = MakeCombo(240, new[] {
                new ComboOpt("default", worldDef),
                new ComboOpt("0.2", "20%"), new ComboOpt("0.4", "40%"), new ComboOpt("0.5", "50%"),
                new ComboOpt("0.6", "60%"), new ComboOpt("0.75", "75%"), new ComboOpt("0.85", "85%"),
                new ComboOpt("1", "100%"), new ComboOpt("1.25", "125%"), new ComboOpt("1.5", "150%")
            }, _cfg.DrawScale, delegate(string v) { _cfg.DrawScale = v; syncTitleIni(); });
            if (!perfEngine) RegisterNavCombo("settings:draw_scale", cbDrawScale);
            worldCard.Children.Add(MakeSettingRow(T("lbl_draw_scale"), T("h_draw_scale"), cbDrawScale));

            var cbCrowd = MakeCombo(240, new[] {
                new ComboOpt("default", worldDef),
                new ComboOpt("0", "0%"), new ComboOpt("0.25", "25%"), new ComboOpt("0.5", "50%"),
                new ComboOpt("0.75", "75%"), new ComboOpt("1", "100%"), new ComboOpt("1.25", "125%"), new ComboOpt("1.5", "150%")
            }, _cfg.CrowdDensity, delegate(string v) { _cfg.CrowdDensity = v; syncTitleIni(); });
            if (!perfEngine) RegisterNavCombo("settings:crowd_density", cbCrowd);
            worldCard.Children.Add(MakeSettingRow(T("lbl_crowd_density"), T("h_crowd_density"), cbCrowd));

            var cbTraffic = MakeCombo(240, new[] {
                new ComboOpt("default", worldDef),
                new ComboOpt("0", "0%"), new ComboOpt("0.25", "25%"), new ComboOpt("0.5", "50%"),
                new ComboOpt("0.75", "75%"), new ComboOpt("1", "100%"), new ComboOpt("1.25", "125%"), new ComboOpt("1.5", "150%")
            }, _cfg.TrafficDensity, delegate(string v) { _cfg.TrafficDensity = v; syncTitleIni(); });
            if (!perfEngine) RegisterNavCombo("settings:traffic_density", cbTraffic);
            worldCard.Children.Add(MakeSettingRow(T("lbl_traffic_density"), T("h_traffic_density"), cbTraffic));
            if (!perfEngine) wrap.Children.Add(MakeCard(worldCard));

            // Visual & Lighting Controls (Defaulting to Engine Default Auto)
            var lt = new StackPanel();
            var ltHead = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            ltHead.Children.Add(CardTitle(T("grp_light")));
            Action rstVisAct = delegate { _cfg.ResetVisualsToEngineDefault(); _settingsSubTab = "graphics"; SwitchTab("settings"); };
            var rstVisBtn = MakeGhostBtn(ActionLbl("A", "↺  " + T("btn_reset_engine")), 28, rstVisAct);
            rstVisBtn.HorizontalAlignment = HorizontalAlignment.Right;
            rstVisBtn.VerticalAlignment = VerticalAlignment.Top;
            ltHead.Children.Add(rstVisBtn);
            if (!larpEngine) RegisterNavButton("settings:rst_vis", rstVisBtn, rstVisAct);
            lt.Children.Add(ltHead);

            string ed = T("opt_engine_auto");
            var cbAmb = MakeCombo(240, new[] {
                new ComboOpt("auto", ed), new ComboOpt("0.8", "0.8"), new ComboOpt("1", "1.0 (Brighter)"),
                new ComboOpt("0.5", "0.5 (Contrast)"), new ComboOpt("", "Off")
            }, _cfg.Ambient, delegate(string v) { _cfg.Ambient = v; });
            if (!larpEngine) RegisterNavCombo("settings:ambient", cbAmb);
            lt.Children.Add(MakeSettingRow(T("lbl_ambient"), null, cbAmb));

            var cbAir = MakeCombo(240, new[] {
                new ComboOpt("auto", ed), new ComboOpt("1", "1.0"), new ComboOpt("1.5", "1.5"),
                new ComboOpt("2", "2.0"), new ComboOpt("", "Unlimited / Unset")
            }, _cfg.AmbientAir, delegate(string v) { _cfg.AmbientAir = v; });
            if (!larpEngine) RegisterNavCombo("settings:amb_air", cbAir);
            lt.Children.Add(MakeSettingRow(T("lbl_amb_air"), null, cbAir));

            var cbShad = MakeCombo(240, new[] {
                new ComboOpt("auto", ed), new ComboOpt("0", "0% (Off)"), new ComboOpt("0.06", "20% (0.06)"),
                new ComboOpt("0.12", "40% (0.12)"), new ComboOpt("0.18", "60% (0.18)"),
                new ComboOpt("0.24", "80% (0.24)"), new ComboOpt("0.3", "100% (0.30)")
            }, _cfg.ShadowLift, delegate(string v) { _cfg.ShadowLift = v; });
            if (!larpEngine) RegisterNavCombo("settings:shadow_lift", cbShad);
            lt.Children.Add(MakeSettingRow(T("lbl_shadow_lift"), null, cbShad));

            var cbWater = MakeCombo(240, new[] {
                new ComboOpt("auto", ed), new ComboOpt("1", "On (1)"), new ComboOpt("0", "Off (0)")
            }, _cfg.WaterLightMode, delegate(string v) { _cfg.WaterLightMode = v; });
            if (!larpEngine) RegisterNavCombo("settings:water_light", cbWater);
            lt.Children.Add(MakeSettingRow(T("lbl_water_light"), null, cbWater));

            var cbSpec = MakeCombo(240, new[] {
                new ComboOpt("auto", ed), new ComboOpt("0", "Off (0)"), new ComboOpt("1", "On (1)")
            }, _cfg.AmbientSpecularMode, delegate(string v) { _cfg.AmbientSpecularMode = v; });
            if (!larpEngine) RegisterNavCombo("settings:amb_spec", cbSpec);
            lt.Children.Add(MakeSettingRow(T("lbl_amb_spec"), T("h_amb_spec"), cbSpec));

            var cbEd = MakeCombo(240, new[] {
                new ComboOpt("auto", ed), new ComboOpt("1", "On (1)"), new ComboOpt("0", "Off (0)")
            }, _cfg.EarlyDepthMode, delegate(string v) { _cfg.EarlyDepthMode = v; });
            if (!larpEngine) RegisterNavCombo("settings:early_depth", cbEd);
            lt.Children.Add(MakeSettingRow(T("lbl_early_depth"), null, cbEd));

            var chkProbe = MakeToggle(_cfg.ProbeNeutral, delegate(bool b) { _cfg.ProbeNeutral = b; });
            if (!larpEngine) RegisterNavCheck("settings:probe_neut", chkProbe);
            lt.Children.Add(MakeSettingRow(T("lbl_probe_neut"), null, chkProbe));

            var cbLeave = MakeCombo(260, new[] {
                new ComboOpt("none", ed + " (Run All Shaders)"),
                new ComboOpt("default", "Skip Decal Defrag + Haze"),
                new ComboOpt("facefix", "Skip Heat Haze Only")
            }, _cfg.LeaveOutMode, delegate(string v) { _cfg.LeaveOutMode = v; });
            if (!larpEngine) RegisterNavCombo("settings:leave_out", cbLeave);
            lt.Children.Add(MakeSettingRow(T("lbl_leave_out"), null, cbLeave));
            if (!larpEngine) wrap.Children.Add(MakeCard(lt, 16, 0));

            return wrap;
        }

        private Border BuildConsoleCard(string id, string title, string badge, SolidColorBrush accent, string pros, string cons, string memInfo)
        {
            bool pro = _cfg.Ps5Pro && _cfg.Console == "series-x";
            bool sel = id == "ps5-pro" ? pro : (_cfg.Console == id && !(id == "series-x" && pro));
            var sp = new StackPanel();
            var headRow = new Grid();
            headRow.Children.Add(UiIcons.Apply(new TextBlock
            {
                Text = (sel ? "●  " : "○  ") + title,
                Foreground = sel ? accent : Theme.TextPri,
                FontSize = 16, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap
            }));
            if (IsGamepadUi())
            {
                headRow.Children.Add(new TextBlock
                {
                    Text = "[" + G("A") + "]",
                    Foreground = sel ? accent : Theme.TextMuted,
                    FontSize = 11, FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center
                });
            }
            sp.Children.Add(headRow);
            var bp = MakePill(badge, accent, id == "series-s" ? "#2238BDF8" : (id == "ps5-pro" ? "#22F59E0B" : "#22A855F7"));
            bp.HorizontalAlignment = HorizontalAlignment.Left;
            bp.Margin = new Thickness(0, 6, 0, 4);
            sp.Children.Add(bp);
            sp.Children.Add(new TextBlock { Text = memInfo, Foreground = (id == "ps5-pro" && memInfo != T("ps5_mem_note")) ? Theme.AccentAmber : Theme.TextMuted, FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 8) });
            sp.Children.Add(new TextBlock { Text = T("pros_hdr"), Foreground = Theme.AccentGreen, FontSize = 10.5, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 2, 0, 3) });
            sp.Children.Add(new TextBlock { Text = pros, Foreground = Theme.B("#FFCBD5E1"), FontSize = 11.5, LineHeight = 17.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
            sp.Children.Add(new TextBlock { Text = T("cons_hdr"), Foreground = Theme.B("#FFFCA5A5"), FontSize = 10.5, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 3) });
            sp.Children.Add(new TextBlock { Text = cons, Foreground = Theme.TextSec, FontSize = 11.3, LineHeight = 17, TextWrapping = TextWrapping.Wrap });

            var bd = new Border
            {
                Background = sel ? Theme.BgCardAlt : Theme.BgCard,
                BorderBrush = sel ? accent : Theme.BorderCard,
                BorderThickness = new Thickness(sel ? 2 : 1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(15),
                Cursor = Cursors.Hand,
                Child = sp
            };
            Action pickAct = delegate { _cfg.SetConsole(id); _settingsSubTab = "graphics"; SwitchTab("settings"); UpdateInputShellChrome(); };
            bd.MouseEnter += delegate { if (!sel) bd.BorderBrush = Theme.BorderHover; };
            bd.MouseLeave += delegate { if (!sel) bd.BorderBrush = Theme.BorderCard; };
            bd.MouseLeftButtonUp += delegate { pickAct(); };
            RegisterNav("xbox:card:" + id, bd, pickAct);
            return bd;
        }

        private Border BuildResOption(string id, string title, string dims, string desc, string tag)
        {
            bool sel = (_cfg.ResMode == id);
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var sp = new StackPanel();
            var h = new WrapPanel();
            h.Children.Add(UiIcons.Apply(new TextBlock { Text = (sel ? "●  " : "○  ") + title, Foreground = sel ? Theme.AccentCyan : Theme.TextPri, FontSize = 13.2, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center }));
            var tagPill = MakePill(tag, sel ? Theme.AccentPink : Theme.TextSec, sel ? "#28F43F5E" : "#1E293B");
            tagPill.Margin = new Thickness(8, 0, 0, 0);
            h.Children.Add(tagPill);
            if (IsGamepadUi())
            {
                h.Children.Add(new TextBlock
                {
                    Text = "  [" + G("A") + "]",
                    Foreground = sel ? Theme.AccentCyan : Theme.TextMuted,
                    FontSize = 10.5, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center
                });
            }
            sp.Children.Add(h);
            sp.Children.Add(new TextBlock { Text = desc, Foreground = Theme.TextSec, FontSize = 11.2, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(18, 3, 12, 0) });
            g.Children.Add(sp);
            var dp = MakePill(dims, sel ? Theme.AccentCyan : Theme.TextSec, "#1E334155");
            Grid.SetColumn(dp, 1); g.Children.Add(dp);

            var bd = new Border
            {
                Background = sel ? Theme.BgCardAlt : Theme.BgCard,
                BorderBrush = sel ? Theme.AccentCyan : Theme.BorderCard,
                BorderThickness = new Thickness(sel ? 1.8 : 1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 10, 14, 10),
                Margin = new Thickness(0, 0, 0, 8),
                Cursor = Cursors.Hand,
                Child = g
            };
            Action pickAct = delegate { _cfg.SetResMode(id); _settingsSubTab = "graphics"; SwitchTab("settings"); UpdateInputShellChrome(); };
            bd.MouseEnter += delegate { if (!sel) bd.BorderBrush = Theme.BorderHover; };
            bd.MouseLeave += delegate { if (!sel) bd.BorderBrush = Theme.BorderCard; };
            bd.MouseLeftButtonUp += delegate { pickAct(); };
            RegisterNav("xbox:res:" + id, bd, pickAct);
            return bd;
        }

        // ======================= SETTINGS SUB-TAB 2: UPSCALING & FRAME GEN =======================
        private UIElement BuildSettingsUpscalingTab()
        {
            var wrap = new StackPanel();
            wrap.Children.Add(PageSub(T("gfx_sub")));

            // Super Resolution Upscaler + INT8 Acceleration
            var dlss = new StackPanel();
            dlss.Children.Add(CardTitle(T("grp_dlss")));
            // XeSS and DLSS INT8 run on the visual-quality engine only (the performance engine has neither).
            bool xessEngine = !AmerBackend.IsAmer(_cfg.RunnerPath) || AmerBackend.HasXess(_cfg.RunnerPath);
            var upOpts = new List<ComboOpt> {
                new ComboOpt("auto", "Auto (Default)"),
                new ComboOpt("dlss", "NVIDIA DLSS"),
                new ComboOpt("fsr", "AMD FSR")
            };
            if (xessEngine) upOpts.Add(new ComboOpt("xess", "Intel XeSS 3.0.2"));
            var cbUpscalerBackend = MakeCombo(280, upOpts.ToArray(), _cfg.Upscaler, delegate(string v)
            {
                _cfg.Upscaler = v;
                if (IsUserBusyInUi()) _pendingUiRebuild = true;
                else { _settingsSubTab = "upscaling"; SwitchTab("settings"); }
            });
            RegisterNavCombo("gfx:upscaler_backend", cbUpscalerBackend);
            dlss.Children.Add(MakeSettingRow(T("lbl_upscaler_backend"), T("h_upscaler_backend"), cbUpscalerBackend));

            if ((_cfg.Upscaler == "xess" || _cfg.FgType == "xess") && (_sys == null || string.IsNullOrEmpty(_sys.XeSSDir)))
            {
                var xessWarn = new Border
                {
                    Background = Theme.B("#1EF59E0B"), BorderBrush = Theme.AccentAmber, BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8), Padding = new Thickness(11, 8, 11, 8), Margin = new Thickness(0, 4, 0, 8)
                };
                var xRow = new Grid();
                xRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                xRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                xRow.Children.Add(new TextBlock
                {
                    Text = T("xess_missing_banner"), Foreground = Theme.B("#FFFDE68A"),
                    FontSize = 11.2, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 10, 0)
                });
                Action goRtAct = delegate { SwitchTab("runtimes"); };
                var bGoRt = MakeGhostBtn("⬇  " + T("btn_install_xess"), 28, goRtAct);
                Grid.SetColumn(bGoRt, 1);
                xRow.Children.Add(bGoRt);
                xessWarn.Child = xRow;
                dlss.Children.Add(xessWarn);
            }
            var cbDlss = MakeCombo(280, new[] {
                new ComboOpt("off", "Off (Native / No DLSS)"),
                new ComboOpt("dlaa", "DLAA (100% Native AI AA)"),
                new ComboOpt("quality", "Quality (66.7% — 720p->1080p)"),
                new ComboOpt("balanced", "Balanced (58.0% — 626p->1080p)"),
                new ComboOpt("performance", "Performance (50.0% — 540p->1080p)"),
                new ComboOpt("ultraperformance", "Ultra Performance (33.3% — 360p->1080p)")
            }, _cfg.DlssMode, delegate(string v)
            {
                _cfg.SetDlssMode(v);
                if (IsUserBusyInUi()) _pendingUiRebuild = true;
                else { _settingsSubTab = "upscaling"; SwitchTab("settings"); }
            });
            RegisterNavCombo("gfx:dlss_mode", cbDlss);
            dlss.Children.Add(MakeSettingRow(T("lbl_dlss_mode"), T("h_dlss_mode"), cbDlss));

            var cbPreset = MakeCombo(336, new[] {
                new ComboOpt("auto", _cfg.Language == "en" ? "Auto (Recommended)" : "Auto (Disarankan)"),
                new ComboOpt("", "Default (Streamline / Driver Choice)"),
                new ComboOpt("e", _cfg.Language == "en" ? "Preset E (CNN Fast — Balanced)" : "Preset E (CNN Cepat — Seimbang)"),
                new ComboOpt("f", "Preset F (CNN)"),
                new ComboOpt("j", "Preset J (Transformer)"),
                new ComboOpt("k", _cfg.Language == "en" ? "Preset K (Transformer — Sharp)" : "Preset K (Transformer — Tajam)"),
                new ComboOpt("l", "Preset L (Transformer — FP8)"),
                new ComboOpt("m", "Preset M (Transformer — FP8)")
            }, _cfg.DlssPreset, delegate(string v) { _cfg.DlssPreset = v; });
            RegisterNavCombo("gfx:dlss_preset", cbPreset);
            dlss.Children.Add(MakeSettingRow(T("lbl_dlss_preset"), T("h_dlss_preset"), cbPreset));

            var cbInt8 = MakeCombo(336, new[] {
                new ComboOpt("off", _cfg.Language == "en" ? "Off (Standard FP16 / FP8)" : "Off (Standar FP16 / FP8)"),
                new ComboOpt("auto-precision", _cfg.Language == "en" ? "Auto Precision (Preset L INT8 / Fallback)" : "Auto Presisi (Preset L INT8 / Fallback)"),
                new ComboOpt("auto-performance", _cfg.Language == "en" ? "Auto Performance (Preset M INT8 / Fallback)" : "Auto Performa (Preset M INT8 / Fallback)"),
                new ComboOpt("m-int8", "Preset M (INT8 Tensor Core)"),
                new ComboOpt("m-perf", "Preset M Performance (INT8)"),
                new ComboOpt("l-int8", "Preset L (INT8 Tensor Core)"),
                new ComboOpt("l-perf", "Preset L Performance (INT8)")
            }, _cfg.DlssInt8, delegate(string v) { _cfg.DlssInt8 = v; UpdateBottomActionBar(); });
            if (xessEngine)
            {
                RegisterNavCombo("gfx:dlss_int8", cbInt8);
                dlss.Children.Add(MakeSettingRow(T("lbl_dlss_int8"), T("h_dlss_int8"), cbInt8));
            }

            var note = new Border
            {
                Background = Theme.B("#1E38BDF8"), BorderBrush = Theme.AccentCyan, BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8), Padding = new Thickness(11, 8, 11, 8), Margin = new Thickness(0, 8, 0, 0)
            };
            note.Child = UiIcons.Apply(new TextBlock { Text = "ℹ  " + T("dlss_ampere_note"), Foreground = Theme.B("#FFBAE6FD"), FontSize = 11.2, TextWrapping = TextWrapping.Wrap });
            dlss.Children.Add(note);
            wrap.Children.Add(MakeCard(dlss));

            // Frame Generation & Overlay
            var fg = new StackPanel();
            fg.Children.Add(CardTitle(T("grp_fg")));
            var cbFg = MakeCombo(260, FgModeOptions(), _cfg.FgMode, delegate(string v) { _cfg.FgMode = v; });
            RegisterNavCombo("gfx:fg_mode", cbFg);
            fg.Children.Add(MakeSettingRow(T("lbl_fg_mode"), T("h_fg_mode"), cbFg));

            var fgOpts = new List<ComboOpt> {
                new ComboOpt("auto", "Auto (DLSS-G / FSR 3.1)"),
                new ComboOpt("fsr", "AMD FSR 3.1"),
                new ComboOpt("dlss", AmerBackend.DlssgOnRtx30(_cfg) ? "NVIDIA DLSS-G (RTX 30 · INT8)" : "NVIDIA DLSS-G")
            };
            if (xessEngine) fgOpts.Add(new ComboOpt("xess", "Intel XeSS 3.0.2 (FG)"));
            fgOpts.Add(new ComboOpt("fsr4", "FSR 4 (Experimental)"));
            var cbFgType = MakeCombo(260, fgOpts.ToArray(), _cfg.FgType, delegate(string v)
            {
                _cfg.FgType = v;
                int fgNum;
                if (v == "xess" && int.TryParse(_cfg.FgMode, out fgNum))
                {
                    int maxMul = CoreServices.IsIntelPrimaryGpu() ? 4 : 2;
                    if (fgNum > maxMul) _cfg.FgMode = maxMul.ToString(CultureInfo.InvariantCulture);
                }
                if (IsUserBusyInUi()) _pendingUiRebuild = true;
                else { _settingsSubTab = "upscaling"; SwitchTab("settings"); }
            });
            RegisterNavCombo("gfx:fg_type", cbFgType);
            fg.Children.Add(MakeSettingRow(T("lbl_fg_type"), T("h_fg_type"), cbFgType));
            {
                string fgNote = T("fg_family_note");
                if (AmerBackend.DlssgOnRtx30(_cfg)) fgNote += "\n\n" + T("fg_rtx30_int8");
                else if (AmerBackend.IsPreAdaNvidia()) fgNote += "\n\n" + T("fg_rtx30_noint8");
                var fgInfo = new Border
                {
                    Background = Theme.B("#1E38BDF8"), BorderBrush = Theme.AccentCyan, BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8), Padding = new Thickness(11, 8, 11, 8), Margin = new Thickness(0, 8, 0, 8)
                };
                fgInfo.Child = UiIcons.Apply(new TextBlock { Text = "ℹ  " + fgNote, Foreground = Theme.B("#FFBAE6FD"), FontSize = 11.2, TextWrapping = TextWrapping.Wrap });
                fg.Children.Add(fgInfo);
            }

            var chkMfg = MakeToggle(_cfg.MfgUnlocker, delegate(bool b) { _cfg.MfgUnlocker = b; });
            RegisterNavCheck("gfx:mfg_unlock", chkMfg);
            fg.Children.Add(MakeSettingRow(T("lbl_mfg_unlocker"), T("h_mfg_unlocker"), chkMfg));

            var chkHudless = MakeToggle(_cfg.FgHudless, delegate(bool b) { _cfg.FgHudless = b; });
            RegisterNavCheck("gfx:fg_hudless", chkHudless);
            fg.Children.Add(MakeSettingRow(T("lbl_fg_hudless"), T("lbl_fg_hudless_h"), chkHudless));

            var chkSyncPres = MakeToggle(_cfg.SyncPresentFg, delegate(bool b) { _cfg.SyncPresentFg = b; });
            RegisterNavCheck("gfx:sync_pres", chkSyncPres);
            fg.Children.Add(MakeSettingRow(T("lbl_sync_pres"), T("h_sync_pres"), chkSyncPres));

            var cbFpsMode = MakeCombo(260, new[] {
                new ComboOpt("1", _cfg.Language == "en" ? "Mode 1: FPS Only" : "Mode 1: FPS Saja"),
                new ComboOpt("2", _cfg.Language == "en" ? "Mode 2: FPS & FG" : "Mode 2: FPS & FG"),
                new ComboOpt("3", _cfg.Language == "en" ? "Mode 3: Hidden" : "Mode 3: Sembunyi"),
                new ComboOpt("4", _cfg.Language == "en" ? "Mode 4: FG Only" : "Mode 4: FG Saja")
            }, _cfg.FpsOverlayMode, delegate(string v) { _cfg.FpsOverlayMode = v; });
            RegisterNavCombo("gfx:fps_mode", cbFpsMode);
            fg.Children.Add(MakeSettingRow(T("lbl_fps_mode"), T("h_fps_mode"), cbFpsMode));

            var chkPanel = MakeToggle(_cfg.ShowPanel, delegate(bool b) { _cfg.ShowPanel = b; });
            RegisterNavCheck("gfx:show_panel", chkPanel);
            fg.Children.Add(MakeSettingRow(T("lbl_show_panel"), null, chkPanel));
            wrap.Children.Add(MakeCard(fg, 16, 0));

            return wrap;
        }

        // ======================= SETTINGS SUB-TAB 5: ADVANCED & STREAMING =======================
        private UIElement BuildSettingsAdvancedTab()
        {
            var wrap = new StackPanel();
            wrap.Children.Add(PageSub(T("perf_sub")));

            // Master Engine Default (Auto) vs Custom Override selector (R1: zero hardware spec display)
            var modeCard = new StackPanel();
            var modeRow = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            modeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            modeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            modeRow.Children.Add(new TextBlock { Text = T("perf_mode_lbl"), Foreground = Theme.TextPri, FontSize = 14, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });

            var seg = new StackPanel { Orientation = Orientation.Horizontal };
            bool isAuto = (_cfg.PerfMode == "auto");
            Action autoAct = delegate { _cfg.ResetPerfToEngineDefault(); _settingsSubTab = "advanced"; SwitchTab("settings"); UpdateInputShellChrome(); };
            var bAuto = MakeAccentBtn(ActionLbl("A", T("opt_engine_auto")), isAuto ? (Brush)Theme.BlueGrad() : Theme.B("#FF1E293B"), "#FF38BDF8", 34, autoAct);
            bAuto.Margin = new Thickness(0, 0, 8, 0);
            RegisterNavButton("perf:mode_auto", bAuto, autoAct);

            Action custAct = delegate { _cfg.PerfMode = "custom"; _settingsSubTab = "advanced"; SwitchTab("settings"); UpdateInputShellChrome(); };
            var bCust = MakeAccentBtn(ActionLbl("A", T("opt_custom_override")), !isAuto ? (Brush)Theme.PlayGrad() : Theme.B("#FF1E293B"), "#FFF43F5E", 34, custAct);
            RegisterNavButton("perf:mode_cust", bCust, custAct);
            seg.Children.Add(bAuto);
            seg.Children.Add(bCust);
            Grid.SetColumn(seg, 1);
            modeRow.Children.Add(seg);
            modeCard.Children.Add(modeRow);

            var banner = new Border
            {
                Background = isAuto ? Theme.B("#1E22C55E") : Theme.B("#1EF59E0B"),
                BorderBrush = isAuto ? Theme.AccentGreen : Theme.AccentAmber,
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 8, 12, 8)
            };
            banner.Child = UiIcons.Apply(new TextBlock
            {
                Text = isAuto ? "✓  " + T("perf_auto_banner") : "⚙  " + T("perf_custom_banner"),
                Foreground = isAuto ? Theme.B("#FF86EFAC") : Theme.B("#FFFDE68A"),
                FontSize = 11.6, TextWrapping = TextWrapping.Wrap
            });
            modeCard.Children.Add(banner);
            wrap.Children.Add(MakeCard(modeCard));

            string ed = T("opt_engine_auto");
            Action<string> onCustomEdit = delegate { _cfg.PerfMode = "custom"; };

            // Memory Budget & Residency
            var memCard = new StackPanel();
            memCard.Children.Add(CardTitle(T("perf_vram_hdr")));
            var cbTexRoom = MakeCombo(220, new[] {
                new ComboOpt("auto", ed), new ComboOpt("75", "75%"), new ComboOpt("80", "80%"),
                new ComboOpt("85", "85%"), new ComboOpt("86", "86%"), new ComboOpt("90", "90%"), new ComboOpt("92", "92%")
            }, _cfg.TextureRoomPct, delegate(string v) { _cfg.TextureRoomPct = v; onCustomEdit(v); });
            RegisterNavCombo("perf:tex_room", cbTexRoom);
            memCard.Children.Add(MakeSettingRow(T("lbl_tex_room"), null, cbTexRoom));

            var cbWinMb = MakeCombo(220, new[] {
                new ComboOpt("auto", ed), new ComboOpt("512", "512 MB"), new ComboOpt("768", "768 MB"),
                new ComboOpt("1024", "1,024 MB"), new ComboOpt("1400", "1,400 MB")
            }, _cfg.CardWindowsMb, delegate(string v) { _cfg.CardWindowsMb = v; onCustomEdit(v); });
            RegisterNavCombo("perf:win_mb", cbWinMb);
            memCard.Children.Add(MakeSettingRow(T("lbl_win_mb"), null, cbWinMb));

            var cbSoftMb = MakeCombo(220, new[] {
                new ComboOpt("auto", ed), new ComboOpt("2100", "2,100 MB"), new ComboOpt("2450", "2,450 MB"),
                new ComboOpt("2600", "2,600 MB"), new ComboOpt("2800", "2,800 MB")
            }, _cfg.TextureSoftMb, delegate(string v) { _cfg.TextureSoftMb = v; onCustomEdit(v); });
            RegisterNavCombo("perf:tex_soft", cbSoftMb);
            memCard.Children.Add(MakeSettingRow(T("lbl_tex_soft_mb"), null, cbSoftMb));

            var cbPageBuf = MakeCombo(220, new[] {
                new ComboOpt("auto", ed),
                new ComboOpt("3", _cfg.Language == "en" ? "3 (Balanced Default)" : "3 (Default Seimbang)"),
                new ComboOpt("4", "4 (Hot Pages L1)")
            }, _cfg.PageBuffers, delegate(string v) { _cfg.PageBuffers = v; onCustomEdit(v); });
            RegisterNavCombo("perf:page_buf", cbPageBuf);
            memCard.Children.Add(MakeSettingRow(T("lbl_page_buf"), null, cbPageBuf));
            bool amerEng = AmerBackend.IsAmer(_cfg.RunnerPath);
            if (!amerEng) wrap.Children.Add(MakeCard(memCard));

            if (amerEng)
            {
                // AMER engine: only knobs the engine reads (the GARUDA-engine budget/streaming knobs above do nothing on it)
                var am = new StackPanel();
                am.Children.Add(CardTitle(T("amer_hdr")));
                am.Children.Add(new TextBlock { Text = T("amer_sub"), Foreground = Theme.TextSec, FontSize = 11.4, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, -4, 0, 8) });
                string perfRunner = AmerBackend.FindPerformanceRunner();
                string vodkaRunner = AmerBackend.FindVodkaRunner();
                if (perfRunner != null && vodkaRunner != null)
                {
                    var cbEngine = MakeCombo(240, new[] {
                        new ComboOpt("perf", T("eng_perf")), new ComboOpt("quality", T("eng_quality"))
                    }, AmerBackend.IsVodka(_cfg.RunnerPath) ? "quality" : "perf", delegate(string v)
                    {
                        _cfg.RunnerPath = v == "quality" ? vodkaRunner : perfRunner;
                        SetStatus(T("msg_saved"), Theme.AccentCyan);
                    });
                    RegisterNavCombo("amer:engine", cbEngine);
                    am.Children.Add(MakeSettingRow(T("eng_lbl"), T("eng_h"), cbEngine));
                }
                if (AmerBackend.IsVodka(_cfg.RunnerPath) || AmerBackend.HasXess(_cfg.RunnerPath))   // Garuda 2.x reads LARP_RR too
                {
                    var chkRr = MakeToggle(_cfg.DlssRr, delegate(bool b) { _cfg.DlssRr = b; });
                    RegisterNavCheck("amer:rr", chkRr);
                    am.Children.Add(MakeSettingRow(T("rr_lbl"), T("rr_h"), chkRr));
                }
                var cbTexDetail = MakeCombo(240, new[] {
                    new ComboOpt("full", T("amer_tex_full")), new ComboOpt("1", T("amer_tex_1")), new ComboOpt("2", T("amer_tex_2"))
                }, _cfg.AmerTextureDetail, delegate(string v) { _cfg.AmerTextureDetail = v; });
                RegisterNavCombo("amer:tex_detail", cbTexDetail);
                am.Children.Add(MakeSettingRow(T("amer_tex_lbl"), T("amer_tex_h"), cbTexDetail));
                var cbPipes = MakeCombo(240, new[] {
                    new ComboOpt("drawn", T("amer_pipes_drawn")), new ComboOpt("all", T("amer_pipes_all"))
                }, _cfg.AmerPipelineMode, delegate(string v) { _cfg.AmerPipelineMode = v; });
                RegisterNavCombo("amer:pipelines", cbPipes);
                am.Children.Add(MakeSettingRow(T("amer_pipes_lbl"), T("amer_pipes_h"), cbPipes));
                var chkWeatherA = MakeToggle(_cfg.WeatherFix, delegate(bool b) { _cfg.WeatherFix = b; });
                RegisterNavCheck("amer:weather_fix", chkWeatherA);
                am.Children.Add(MakeSettingRow(T("lbl_weather_fix"), T("h_weather_fix_amer"), chkWeatherA));
                if (AmerBackend.IsVodka(_cfg.RunnerPath) || AmerBackend.HasXess(_cfg.RunnerPath))
                {
                    var chkRainA = MakeToggle(_cfg.RainFix, delegate(bool b) { _cfg.RainFix = b; });
                    RegisterNavCheck("amer:rain_fix", chkRainA);
                    am.Children.Add(MakeSettingRow(T("lbl_rain_fix"), T("h_rain_fix"), chkRainA));
                    var cbRainMin = MakeCombo(240, new[] {
                        new ComboOpt("game", T("rain_str_game")), new ComboOpt("clear", T("rain_str_clear")), new ComboOpt("heavy", T("rain_str_heavy"))
                    }, _cfg.RainStrength, delegate(string v) { _cfg.RainStrength = v; });
                    RegisterNavCombo("amer:rain_strength", cbRainMin);
                    am.Children.Add(MakeSettingRow(T("lbl_rain_strength"), T("h_rain_strength"), cbRainMin));
                    var chkChuteA = MakeToggle(_cfg.ParachuteGuard, delegate(bool b) { _cfg.ParachuteGuard = b; });
                    RegisterNavCheck("amer:parachute_guard", chkChuteA);
                    am.Children.Add(MakeSettingRow(T("lbl_parachute_guard"), T("h_parachute_guard"), chkChuteA));
                }
                var chkPrioA = MakeToggle(_cfg.HighPriority, delegate(bool b) { _cfg.HighPriority = b; });
                RegisterNavCheck("amer:high_prio", chkPrioA);
                am.Children.Add(MakeSettingRow(T("lbl_prio_hi"), T("lbl_prio_hi_h"), chkPrioA));
                wrap.Children.Add(MakeCard(am, 16, 12));

                // Add-ons the user owns (VODKA v0.8.0 "Ultimate Edition" / "Vice City Pack": LARP_OWNED, runtime-only)
                var dlc = new StackPanel();
                dlc.Children.Add(CardTitle("🎁  " + T("dlc_hdr")));
                dlc.Children.Add(new TextBlock { Text = T("dlc_sub"), Foreground = Theme.TextSec, FontSize = 11.4, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, -4, 0, 8) });
                var chkUlt = MakeToggle(_cfg.OwnUltimateEdition, delegate(bool b) { _cfg.OwnUltimateEdition = b; });
                RegisterNavCheck("dlc:ultimate", chkUlt);
                dlc.Children.Add(MakeSettingRow(T("dlc_ultimate"), T("dlc_ultimate_h"), chkUlt));
                var chkVc = MakeToggle(_cfg.OwnViceCityPack, delegate(bool b) { _cfg.OwnViceCityPack = b; });
                RegisterNavCheck("dlc:vicecity", chkVc);
                dlc.Children.Add(MakeSettingRow(T("dlc_vicecity"), T("dlc_vicecity_h"), chkVc));
                wrap.Children.Add(MakeCard(dlc, 16, 12));
            }

            // Streaming, DirectStorage & Command Submission
            var cpu = new StackPanel();
            cpu.Children.Add(CardTitle(T("perf_cpu_hdr")));

            var cbDs = MakeCombo(220, new[] {
                new ComboOpt("auto", ed), new ComboOpt("-1", "-1 (Below Normal)"), new ComboOpt("0", "0 (Normal)"), new ComboOpt("1", "1 (Above Normal)")
            }, _cfg.DstoragePriority, delegate(string v) { _cfg.DstoragePriority = v; onCustomEdit(v); });
            RegisterNavCombo("perf:ds_prio", cbDs);
            cpu.Children.Add(MakeSettingRow(T("lbl_dstorage_prio"), null, cbDs));

            var cbFastCores = MakeCombo(220, new[] {
                new ComboOpt("auto", ed), new ComboOpt("0", "0 (Off)"), new ComboOpt("1", "1"), new ComboOpt("2", "2"), new ComboOpt("3", "3")
            }, _cfg.FastCores, delegate(string v) { _cfg.FastCores = v; onCustomEdit(v); });
            RegisterNavCombo("perf:fast_cores", cbFastCores);
            cpu.Children.Add(MakeSettingRow(T("lbl_fast_cores"), null, cbFastCores));

            var cbThin = MakeCombo(220, new[] { new ComboOpt("auto", ed), new ComboOpt("1", "On (1)"), new ComboOpt("0", "Off (0)") },
                _cfg.ThinListsMode, delegate(string v) { _cfg.ThinListsMode = v; onCustomEdit(v); });
            RegisterNavCombo("perf:thin", cbThin);
            cpu.Children.Add(MakeSettingRow(T("lbl_thin"), null, cbThin));

            var cbSoftViews = MakeCombo(220, new[] { new ComboOpt("auto", ed), new ComboOpt("1", "On (1)"), new ComboOpt("0", "Off (0)") },
                _cfg.SoftViewsMode, delegate(string v) { _cfg.SoftViewsMode = v; onCustomEdit(v); });
            RegisterNavCombo("perf:soft_views", cbSoftViews);
            cpu.Children.Add(MakeSettingRow(T("lbl_soft_views"), null, cbSoftViews));

            var cbWaitRes = MakeCombo(220, new[] { new ComboOpt("auto", ed), new ComboOpt("1", "All (1)"), new ComboOpt("textures", "Textures Only"), new ComboOpt("0", "Off (0)") },
                _cfg.WaitResidentMode, delegate(string v) { _cfg.WaitResidentMode = v; onCustomEdit(v); });
            RegisterNavCombo("perf:wait_res", cbWaitRes);
            cpu.Children.Add(MakeSettingRow(T("lbl_wait_resident"), null, cbWaitRes));

            var cbIndMerge = MakeCombo(220, new[] { new ComboOpt("auto", ed), new ComboOpt("1", "On (1)"), new ComboOpt("0", "Off (0)") },
                _cfg.IndirectMergeMode, delegate(string v) { _cfg.IndirectMergeMode = v; onCustomEdit(v); });
            RegisterNavCombo("perf:ind_merge", cbIndMerge);
            cpu.Children.Add(MakeSettingRow(T("lbl_indirect_merge"), null, cbIndMerge));

            var cbCardSteps = MakeCombo(220, new[] { new ComboOpt("auto", ed), new ComboOpt("2", "2 (Full)"), new ComboOpt("1", "1 (Constants)"), new ComboOpt("0", "0 (Off)") },
                _cfg.CardStepsMode, delegate(string v) { _cfg.CardStepsMode = v; onCustomEdit(v); });
            RegisterNavCombo("perf:card_steps", cbCardSteps);
            cpu.Children.Add(MakeSettingRow(T("lbl_card_steps"), null, cbCardSteps));

            var cbTexNoWait = MakeCombo(220, new[] { new ComboOpt("auto", ed), new ComboOpt("1", "On (1)"), new ComboOpt("0", "Off (0)") },
                _cfg.TexNoWaitMode, delegate(string v) { _cfg.TexNoWaitMode = v; onCustomEdit(v); });
            RegisterNavCombo("perf:tex_nowait", cbTexNoWait);
            cpu.Children.Add(MakeSettingRow(T("lbl_tex_nowait"), null, cbTexNoWait));

            var cbTexCatch = MakeCombo(220, new[] { new ComboOpt("auto", ed), new ComboOpt("1", "On (1)"), new ComboOpt("0", "Off (0)") },
                _cfg.TexCatchupMode, delegate(string v) { _cfg.TexCatchupMode = v; onCustomEdit(v); });
            RegisterNavCombo("perf:tex_catchup", cbTexCatch);
            cpu.Children.Add(MakeSettingRow(T("lbl_tex_catch"), null, cbTexCatch));

            var cbNarrow = MakeCombo(220, new[] { new ComboOpt("auto", ed), new ComboOpt("place", "Place"), new ComboOpt("", "Off") },
                _cfg.NarrowBarriersMode, delegate(string v) { _cfg.NarrowBarriersMode = v; onCustomEdit(v); });
            RegisterNavCombo("perf:narrow", cbNarrow);
            cpu.Children.Add(MakeSettingRow(T("lbl_narrow_b"), null, cbNarrow));

            var cbSubrender = MakeCombo(220, new[] {
                new ComboOpt("auto", ed),
                new ComboOpt("5", "5 (Stock)"),
                new ComboOpt("6", "6"),
                new ComboOpt("7", "7"),
                new ComboOpt("8", "8"),
                new ComboOpt("9", "9"),
                new ComboOpt("10", "10 (Engine Default)"),
                new ComboOpt("11", "11"),
                new ComboOpt("12", "12 (Max)")
            }, _cfg.SubrenderWorkers, delegate(string v) { _cfg.SubrenderWorkers = v; onCustomEdit(v); });
            RegisterNavCombo("perf:subrender", cbSubrender);
            cpu.Children.Add(MakeSettingRow(T("lbl_subrender"), T("h_subrender"), cbSubrender));

            var chkWeatherFix = MakeToggle(_cfg.WeatherFix, delegate(bool b) { _cfg.WeatherFix = b; });
            RegisterNavCheck("perf:weather_fix", chkWeatherFix);
            cpu.Children.Add(MakeSettingRow(T("lbl_weather_fix"), T("h_weather_fix"), chkWeatherFix));

            var chkPrio = MakeToggle(_cfg.HighPriority, delegate(bool b) { _cfg.HighPriority = b; });
            RegisterNavCheck("perf:high_prio", chkPrio);
            cpu.Children.Add(MakeSettingRow(T("lbl_prio_hi"), T("lbl_prio_hi_h"), chkPrio));
            if (!amerEng) wrap.Children.Add(MakeCard(cpu, 16, 12));

            // Read-only Foreign shader-replace Safety Audit (Garuda shaders remain untouched)
            var audit = ShaderReplaceAuditor.Inspect(_cfg.RunnerPath);
            var auditCard = new StackPanel();
            auditCard.Children.Add(CardTitle(T("grp_shader_audit")));
            auditCard.Children.Add(new TextBlock
            {
                Text = T("h_shader_audit"), Foreground = Theme.TextSec, FontSize = 11.2,
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
            });
            var auditRow = new Grid();
            auditRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            auditRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            bool hasForeign = audit.ForeignFiles.Count > 0;
            auditRow.Children.Add(new TextBlock
            {
                Text = hasForeign ? TF("sh_audit_foreign", audit.ForeignFiles.Count) : TF("sh_audit_clean", audit.ValidCount),
                Foreground = hasForeign ? Theme.AccentAmber : Theme.AccentGreen,
                FontSize = 12, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center
            });
            if (hasForeign)
            {
                Action rmForeignAct = delegate
                {
                    string err;
                    int removed = ShaderReplaceAuditor.RemoveForeign(audit, out err);
                    if (!string.IsNullOrEmpty(err)) SetStatus(TF("err_foreign_remove", err), Theme.AccentAmber);
                    else SetStatus(TF("msg_foreign_removed", removed), Theme.AccentGreen);
                    _settingsSubTab = "advanced";
                    SwitchTab("settings");
                };
                var bRmForeign = MakeGhostBtn("🗑  " + T("btn_remove_foreign_shaders"), 30, rmForeignAct);
                Grid.SetColumn(bRmForeign, 1);
                auditRow.Children.Add(bRmForeign);
            }
            auditCard.Children.Add(auditRow);
            // AMER ships its own shader-replace pack (bin\shader-replace): never offer to delete it (that would also
            // invalidate the warm pipeline manifest). The audit is for the retired GARUDA engine only.
            if (!amerEng) wrap.Children.Add(MakeCard(auditCard, 16, 0));

            return wrap;
        }

        // ======================= TAB 5: MODS MANAGER (.DLL & .ASI) =======================
        private UIElement BuildModsPage()
        {
            var wrap = new StackPanel();
            wrap.Children.Add(PageTitle(T("mods_title")));
            wrap.Children.Add(PageSub(T("mods_sub")));

            var cfgCard = new StackPanel();
            cfgCard.Children.Add(CardTitle(T("grp_mods_cfg")));

            var chkMods = MakeToggle(!_cfg.ModsDisabled, delegate(bool enabled)
            {
                _cfg.ModsDisabled = !enabled;
                CoreServices.SaveConfig(_cfg, _padLayout);
                SwitchTab("mods");
                SetStatus(T("msg_saved"), Theme.AccentCyan);
            });
            RegisterNavCheck("mods:master", chkMods);
            cfgCard.Children.Add(MakeSettingRow(T("lbl_mods_enable"), T("h_mods_enable"), chkMods));

            if (CoreServices.HasInstalledMusicMods(_cfg))
            {
                var chkMusic = MakeToggle(_cfg.MusicApp != "off", delegate(bool enabled)
                {
                    _cfg.MusicApp = enabled ? "all" : "off";
                    CoreServices.ApplyMusicAppState(_cfg);
                    CoreServices.SaveConfig(_cfg, _padLayout);
                    SwitchTab("mods");
                    SetStatus(enabled ? TF("msg_music_applied_on", T("music_apps_all")) : T("msg_music_applied_off"),
                        enabled ? Theme.AccentCyan : Theme.AccentAmber);
                });
                RegisterNavCheck("mods:music_enable", chkMusic);
                cfgCard.Children.Add(MakeSettingRow(T("music_players_enable"), T("h_music_players_enable"), chkMusic));

                if (_cfg.MusicApp != "off")
                {
                    var musicApp = MakeCombo(270, new[] {
                        new ComboOpt("all", T("music_apps_all")),
                        new ComboOpt("spotify", "Spotify"),
                        new ComboOpt("apple", "Apple Music"),
                        new ComboOpt("ytmusic", T("music_apps_ytmusic")),
                        new ComboOpt("off", T("music_apps_off"))
                    }, _cfg.MusicApp, delegate(string service)
                    {
                        _cfg.MusicApp = service;
                        CoreServices.ApplyMusicAppState(_cfg);
                        CoreServices.SaveConfig(_cfg, _padLayout);
                        SwitchTab("mods");
                        SetStatus(service == "off" ? T("msg_music_applied_off") : TF("msg_music_applied_on", service), Theme.AccentCyan);
                    });
                    RegisterNavCombo("mods:music_app", musicApp);
                    cfgCard.Children.Add(MakeSettingRow(T("music_apps_title"), T("music_apps_help"), musicApp));

                    if (_cfg.MusicApp == "all")
                    {
                        var musicRadio = MakeCombo(210, new[] {
                            new ComboOpt("spotify", "Spotify"),
                            new ComboOpt("apple", "Apple Music"),
                            new ComboOpt("ytmusic", T("music_apps_ytmusic"))
                        }, _cfg.MusicRadio, delegate(string radio)
                        {
                            _cfg.MusicRadio = radio;
                            CoreServices.SaveConfig(_cfg, _padLayout);
                            SetStatus(T("msg_saved"), Theme.AccentCyan);
                        });
                        RegisterNavCombo("mods:music_radio", musicRadio);
                        cfgCard.Children.Add(MakeSettingRow(T("music_radio_title"), T("music_radio_help"), musicRadio));
                    }
                }
            }

            cfgCard.Children.Add(new TextBlock
            {
                Text = T("lbl_mods_dir"), Foreground = Theme.TextPri, FontSize = 12.2,
                FontWeight = FontWeights.Medium, Margin = new Thickness(0, 8, 0, 2)
            });
            cfgCard.Children.Add(new TextBlock
            {
                Text = T("h_mods_dir"), Foreground = Theme.TextSec, FontSize = 11,
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6)
            });

            var dirRow = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            dirRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            dirRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            dirRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            dirRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            dirRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var modsBox = new TextBox { Text = _cfg.CustomModsDir ?? "", Height = 32 };
            modsBox.TextChanged += delegate
            {
                _cfg.CustomModsDir = modsBox.Text.Trim();
            };
            modsBox.LostFocus += delegate
            {
                CoreServices.SaveConfig(_cfg, _padLayout);
            };
            dirRow.Children.Add(modsBox);

            Action browseModsAct = delegate
            {
                using (var dlg = new System.Windows.Forms.FolderBrowserDialog())
                {
                    string initial = !string.IsNullOrWhiteSpace(_cfg.CustomModsDir) ? _cfg.CustomModsDir : Paths.DefaultModsDir;
                    try { if (!Directory.Exists(initial)) Directory.CreateDirectory(initial); } catch { }
                    if (Directory.Exists(initial)) dlg.SelectedPath = initial;
                    if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        _cfg.CustomModsDir = dlg.SelectedPath.Trim();
                        CoreServices.SaveConfig(_cfg, _padLayout);
                        SwitchTab("mods");
                        SetStatus(T("msg_saved"), Theme.AccentCyan);
                    }
                }
            };
            var bBrowseMods = MakeAccentBtn("📂  " + T("btn_browse"), Theme.BlueGrad(), "#FF38BDF8", 32, browseModsAct);
            Grid.SetColumn(bBrowseMods, 2);
            dirRow.Children.Add(bBrowseMods);
            RegisterNavButton("mods:browse", bBrowseMods, browseModsAct);

            Action clearModsAct = delegate
            {
                _cfg.CustomModsDir = "";
                CoreServices.SaveConfig(_cfg, _padLayout);
                SwitchTab("mods");
                SetStatus(T("msg_saved"), Theme.AccentCyan);
            };
            var bClearMods = MakeGhostBtn("✕  " + T("btn_clear"), 32, clearModsAct);
            Grid.SetColumn(bClearMods, 4);
            dirRow.Children.Add(bClearMods);
            RegisterNavButton("mods:clear", bClearMods, clearModsAct);

            cfgCard.Children.Add(dirRow);

            var actionRow = new WrapPanel { Margin = new Thickness(0, 2, 0, 8) };
            Action openModsAct = delegate
            {
                string folder = CoreServices.GetPrimaryModsFolderToOpen(_cfg);
                try
                {
                    if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
                    Process.Start("explorer.exe", "\"" + folder + "\"");
                }
                catch { }
            };
            var bOpenMods = MakeAccentBtn(ActionLbl("A", "📂  " + T("btn_open_mods")), Theme.BlueGrad(), "#FF38BDF8", 34, openModsAct);
            bOpenMods.Margin = new Thickness(0, 0, 8, 6);
            actionRow.Children.Add(bOpenMods);
            RegisterNavButton("mods:open", bOpenMods, openModsAct);

            Action refreshModsAct = delegate
            {
                CoreServices.SaveConfig(_cfg, _padLayout);
                SwitchTab("mods");
            };
            var bRefreshMods = MakeGhostBtn("↻  " + T("btn_refresh_mods"), 34, refreshModsAct);
            bRefreshMods.Margin = new Thickness(0, 0, 8, 6);
            actionRow.Children.Add(bRefreshMods);
            RegisterNavButton("mods:refresh", bRefreshMods, refreshModsAct);
            cfgCard.Children.Add(actionRow);

            var searchDirs = CoreServices.GetModSearchDirs(_cfg);
            cfgCard.Children.Add(new TextBlock
            {
                Text = TF("mods_dirs_active", string.Join("   |   ", searchDirs.ToArray())),
                Foreground = Theme.TextMuted, FontSize = 11, TextWrapping = TextWrapping.Wrap
            });
            wrap.Children.Add(MakeCard(cfgCard));

            // Discovered Mods Card
            var mods = CoreServices.DiscoverMods(_cfg);
            var listCard = new StackPanel();
            listCard.Children.Add(CardTitle(TF("grp_mods_list", mods.Count)));

            if (_cfg.ModsDisabled)
            {
                var warnBanner = new Border
                {
                    Background = Theme.B("#1EF59E0B"), BorderBrush = Theme.AccentAmber, BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8), Padding = new Thickness(11, 8, 11, 8), Margin = new Thickness(0, 0, 0, 10)
                };
                warnBanner.Child = UiIcons.Apply(new TextBlock
                {
                    Text = "⚠  " + T("mods_disabled_banner"), Foreground = Theme.B("#FFFDE68A"),
                    FontSize = 11.4, TextWrapping = TextWrapping.Wrap
                });
                listCard.Children.Add(warnBanner);
            }

            if (mods.Count == 0)
            {
                listCard.Children.Add(new TextBlock
                {
                    Text = T("mods_empty"), Foreground = Theme.TextSec, FontSize = 11.8,
                    TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4)
                });
            }
            else
            {
                for (int i = 0; i < mods.Count; i++)
                {
                    ModEntry captured = mods[i];
                    var row = new Grid { Margin = new Thickness(0, 4, 0, 4) };
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
                    var titleWrap = new WrapPanel();
                    titleWrap.Children.Add(new TextBlock
                    {
                        Text = captured.BaseName,
                        Foreground = captured.Enabled ? Theme.TextPri : Theme.TextMuted,
                        FontSize = 12.8, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center
                    });

                    string typeTag = captured.IsAsiHost ? "ASI HOST" : (captured.Extension == ".asi" ? "ASI" : "DLL");
                    SolidColorBrush typeColor = captured.IsAsiHost ? Theme.AccentPurple : (captured.Extension == ".asi" ? Theme.AccentCyan : Theme.AccentGreen);
                    var typePill = MakePill(typeTag, typeColor, "#1E293B");
                    typePill.Margin = new Thickness(8, 0, 0, 0);
                    titleWrap.Children.Add(typePill);

                    var statePill = MakePill(
                        captured.Enabled ? T("st_on") : T("st_off"),
                        captured.Enabled ? Theme.AccentGreen : Theme.TextMuted,
                        captured.Enabled ? "#1E22C55E" : "#1E1E293B");
                    statePill.Margin = new Thickness(6, 0, 0, 0);
                    titleWrap.Children.Add(statePill);

                    left.Children.Add(titleWrap);
                    left.Children.Add(new TextBlock
                    {
                        Text = captured.SourceTag, Foreground = Theme.TextMuted, FontSize = 10.6,
                        TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0)
                    });
                    row.Children.Add(left);

                    var chk = MakeToggle(captured.Enabled, delegate(bool nextEnabled)
                    {
                        string err;
                        if (CoreServices.ToggleModEnabled(captured, nextEnabled, out err))
                        {
                            SetStatus(TF("msg_mod_toggled", captured.BaseName, nextEnabled ? T("st_on") : T("st_off")), Theme.AccentCyan);
                            SwitchTab("mods");
                        }
                        else
                        {
                            SetStatus(TF("err_mod_toggle", captured.BaseName, err), Theme.AccentRed);
                            SwitchTab("mods");
                        }
                    });
                    Grid.SetColumn(chk, 1);
                    row.Children.Add(chk);
                    RegisterNavCheck("mods:item:" + captured.BaseName, chk);

                    var itemBorder = new Border
                    {
                        Background = Theme.BgInput, BorderBrush = Theme.BorderCard, BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(0, 0, 0, 8),
                        Child = row
                    };
                    listCard.Children.Add(itemBorder);
                }
            }

            wrap.Children.Add(MakeCard(listCard, 16, 0));
            return wrap;
        }

        // ======================= SETTINGS SUB-TAB 3: CONTROLS & KEYBINDS =======================
        private UIElement BuildSettingsControlsTab()
        {
            _rowValTexts.Clear();
            _rowBorders.Clear();
            _padSlotBorders.Clear();
            _padSlotTexts.Clear();

            var wrap = new StackPanel();
            wrap.Children.Add(PageSub(T("tools_sub")));

            // 1. Interactive Controller Keymapper & Visual Layout Editor
            var keyWrap = new StackPanel();
            keyWrap.Children.Add(CardTitle(T("key_mapper_title") + "  (bindings.ini)"));

            var topBar = new Border
            {
                Background = Theme.B("#E6101827"), BorderBrush = Theme.AccentCyan, BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(0, 0, 0, 10)
            };
            var tg = new Grid();
            tg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            tg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _listenBanner = new TextBlock { Text = T("key_ready"), Foreground = Theme.AccentCyan, FontSize = 11.8, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
            tg.Children.Add(_listenBanner);
            _xinputBanner = new TextBlock { FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
            UpdatePadConnectionBanner();
            Grid.SetColumn(_xinputBanner, 1); tg.Children.Add(_xinputBanner);
            topBar.Child = tg;
            keyWrap.Children.Add(topBar);

            // Layout customization toolbar
            var layoutToolbar = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };

            layoutToolbar.Children.Add(new TextBlock
            {
                Text = T("layout_preset_lbl") + ":", Foreground = Theme.TextSec, FontSize = 11.4,
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 6)
            });
            var cbPreset = MakeCombo(156, new[] {
                new ComboOpt("xbox", T("preset_xbox")),
                new ComboOpt("playstation", T("preset_ps")),
                new ComboOpt("nintendo", T("preset_nintendo")),
                new ComboOpt("arcade", T("preset_arcade")),
                new ComboOpt("custom", T("preset_custom"))
            }, _padLayout.VisualPreset, delegate(string v)
            {
                if (v != "custom")
                {
                    _padLayout.ApplyVisualPreset(v);
                    _padLayout.Save();
                    _effectiveGlyphStyle = GamepadBridge.ResolveEffectiveGlyphStyle(_cfg, _padLayout, _lastPad);
                    UpdateInputShellChrome();
                    if (IsUserBusyInUi()) _pendingUiRebuild = true;
                    else { _settingsSubTab = "controls"; SwitchTab("settings"); }
                }
            });
            cbPreset.Height = 30;
            cbPreset.Margin = new Thickness(0, 0, 10, 6);
            RegisterNavCombo("tools:layout_preset", cbPreset);
            layoutToolbar.Children.Add(cbPreset);

            layoutToolbar.Children.Add(new TextBlock
            {
                Text = T("sidebar_glyph_lbl") + ":", Foreground = Theme.TextSec, FontSize = 11.4,
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 6)
            });
            var cbGlyph = MakeCombo(168, new[] {
                new ComboOpt("auto", T("glyph_auto")),
                new ComboOpt("playstation", T("glyph_ps")),
                new ComboOpt("xbox", T("glyph_xbox")),
                new ComboOpt("nintendo", T("glyph_nintendo"))
            }, _padLayout.GlyphStyleMode, delegate(string v)
            {
                ApplyGlyphStyleSelection(v);
            });
            cbGlyph.Height = 30;
            cbGlyph.Margin = new Thickness(0, 0, 10, 6);
            RegisterNavCombo("tools:glyph_style", cbGlyph);
            layoutToolbar.Children.Add(cbGlyph);

            Action toggleEditAct = delegate
            {
                _layoutEditMode = !_layoutEditMode;
                _settingsSubTab = "controls";
                SwitchTab("settings");
            };
            var bEditLayout = MakeAccentBtn(
                "✏  " + T(_layoutEditMode ? "btn_edit_layout_on" : "btn_edit_layout"),
                _layoutEditMode ? (Brush)Theme.PlayGrad() : Theme.B("#FF1E293B"),
                "#FF38BDF8", 30, toggleEditAct);
            bEditLayout.Margin = new Thickness(0, 0, 6, 6);
            RegisterNavButton("tools:edit_layout", bEditLayout, toggleEditAct);
            layoutToolbar.Children.Add(bEditLayout);

            Action swapLsDpAct = delegate
            {
                _padLayout.SwapLeftStickAndDpad();
                _padLayout.Save();
                _settingsSubTab = "controls";
                SwitchTab("settings");
            };
            var bSwapLs = MakeGhostBtn("⇄  " + T("btn_swap_ls_dpad"), 30, swapLsDpAct);
            bSwapLs.Margin = new Thickness(0, 0, 6, 6);
            RegisterNavButton("tools:swap_ls_dp", bSwapLs, swapLsDpAct);
            layoutToolbar.Children.Add(bSwapLs);

            Action swapAbxyAct = delegate
            {
                _padLayout.SwapFaceABXY();
                _padLayout.Save();
                _settingsSubTab = "controls";
                SwitchTab("settings");
            };
            var bSwapFace = MakeGhostBtn("⇄  " + T("btn_swap_abxy"), 30, swapAbxyAct);
            bSwapFace.Margin = new Thickness(0, 0, 6, 6);
            RegisterNavButton("tools:swap_abxy", bSwapFace, swapAbxyAct);
            layoutToolbar.Children.Add(bSwapFace);

            Action saveLayoutAct = delegate
            {
                _padLayout.Save();
                if (_padLayout.UseCustomPadButtons) CoreServices.SaveConfig(_cfg, _padLayout);
                string msg = TF("msg_layout_saved", GamepadLayoutConfig.LayoutFilePath);
                SetStatus(msg, Theme.AccentGreen);
                if (_listenBanner != null) { _listenBanner.Text = msg; _listenBanner.Foreground = Theme.AccentGreen; }
            };
            var bSaveLayout = MakeGhostBtn("💾  " + T("btn_save_layout"), 30, saveLayoutAct);
            bSaveLayout.Margin = new Thickness(0, 0, 6, 6);
            RegisterNavButton("tools:save_layout", bSaveLayout, saveLayoutAct);
            layoutToolbar.Children.Add(bSaveLayout);

            Action rstLayoutAct = delegate
            {
                string keepGlyphMode = _padLayout.GlyphStyleMode;
                bool keepCustomPad = _padLayout.UseCustomPadButtons;
                int[] keepPadBtns = new int[16];
                Array.Copy(_padLayout.PadButtons, keepPadBtns, Math.Min(16, _padLayout.PadButtons.Length));
                _padLayout = new GamepadLayoutConfig();
                _padLayout.GlyphStyleMode = keepGlyphMode;
                if (keepGlyphMode != "auto") _padLayout.GlyphStyle = keepGlyphMode;
                _padLayout.UseCustomPadButtons = keepCustomPad;
                _padLayout.PadButtons = keepPadBtns;
                _padLayout.Save();
                _layoutEditMode = false;
                _effectiveGlyphStyle = GamepadBridge.ResolveEffectiveGlyphStyle(_cfg, _padLayout, _lastPad);
                UpdateInputShellChrome();
                _settingsSubTab = "controls";
                SwitchTab("settings");
                SetStatus(T("msg_layout_reset"), Theme.AccentCyan);
            };
            var bRstLayout = MakeGhostBtn("↺  " + T("btn_reset_layout"), 30, rstLayoutAct);
            bRstLayout.Margin = new Thickness(0, 0, 6, 6);
            RegisterNavButton("tools:reset_layout", bRstLayout, rstLayoutAct);
            layoutToolbar.Children.Add(bRstLayout);

            keyWrap.Children.Add(layoutToolbar);

            if (_layoutEditMode)
            {
                var editNotice = new Border
                {
                    Background = Theme.B("#24F43F5E"), BorderBrush = Theme.AccentPink, BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(7), Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 0, 0, 10)
                };
                editNotice.Child = UiIcons.Apply(new TextBlock
                {
                    Text = "✋  " + T("edit_layout_hint"), Foreground = Theme.B("#FFFDA4AF"),
                    FontSize = 11.2, TextWrapping = TextWrapping.Wrap
                });
                keyWrap.Children.Add(editNotice);
            }

            var split = new Grid();
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.15, GridUnitType.Star) });
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.95, GridUnitType.Star) });

            // Left: Responsive Viewbox Controller Canvas + M&K options
            var leftStack = new StackPanel();
            _controllerCanvas = new ControllerCanvas(
                _padLayout,
                _bindings,
                _effectiveGlyphStyle,
                _cfg.Language,
                _layoutEditMode,
                delegate(string bindKey)
                {
                    var it = FindBindingByKey(bindKey);
                    if (it != null) StartListening(it, false);
                },
                delegate
                {
                    _padLayout.Save();
                    if (_listenBanner != null)
                    {
                        _listenBanner.Text = T("edit_layout_hint");
                        _listenBanner.Foreground = Theme.AccentCyan;
                    }
                },
                delegate
                {
                    if (_listenBanner != null)
                    {
                        _listenBanner.Text = T("key_guide_live");
                        _listenBanner.Foreground = Theme.AccentPink;
                    }
                });

            var padBox = new Viewbox { Stretch = Stretch.Uniform, MaxWidth = 560, HorizontalAlignment = HorizontalAlignment.Stretch };
            padBox.Child = _controllerCanvas.RootElement;
            leftStack.Children.Add(padBox);

            _conflictBanner = new TextBlock { FontSize = 11, Margin = new Thickness(2, 8, 2, 8), TextWrapping = TextWrapping.Wrap };
            UpdateConflictBanner();
            leftStack.Children.Add(_conflictBanner);

            var acts = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
            Action saveKAct = delegate
            {
                BindingsStore.Save(_bindings, _sensitivity);
                CoreServices.SaveConfig(_cfg, _padLayout);
                SetStatus(TF("key_saved", Paths.BindingsFile), Theme.AccentGreen);
                _listenBanner.Text = TF("key_saved", Paths.BindingsFile);
                _listenBanner.Foreground = Theme.AccentGreen;
            };
            var bSaveK = MakeAccentBtn(ActionLbl("A", "💾  " + T("btn_key_save")), Theme.BlueGrad(), "#FF38BDF8", 32, saveKAct);
            bSaveK.Margin = new Thickness(0, 0, 8, 6); acts.Children.Add(bSaveK);
            RegisterNavButton("tools:save_binds", bSaveK, saveKAct);

            Action gtaPcAct = delegate { BindingsStore.ApplyGtaPcPreset(_bindings); RefreshAllBindingTexts(); };
            var bGta = MakeGhostBtn(ActionLbl("A", "⌨  " + T("btn_key_gtapc")), 32, gtaPcAct);
            bGta.Margin = new Thickness(0, 0, 8, 6); acts.Children.Add(bGta);
            RegisterNavButton("tools:gta_preset", bGta, gtaPcAct);

            Action rstKAct = delegate
            {
                for (int bi = 0; bi < _bindings.Count; bi++)
                    _bindings[bi].Value = _bindings[bi].DefaultValue;
                _sensitivity = 0.135;
                _settingsSubTab = "controls";
                SwitchTab("settings");
            };
            var bRstK = MakeGhostBtn(ActionLbl("A", "↺  " + T("btn_key_reset")), 32, rstKAct);
            bRstK.Margin = new Thickness(0, 0, 8, 6); acts.Children.Add(bRstK);
            RegisterNavButton("tools:reset_binds", bRstK, rstKAct);
            leftStack.Children.Add(acts);

            var sensRow = new Grid { Margin = new Thickness(0, 2, 0, 6) };
            sensRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            sensRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
            sensRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) });
            sensRow.Children.Add(new TextBlock { Text = T("lbl_sens"), Foreground = Theme.TextPri, FontSize = 12, VerticalAlignment = VerticalAlignment.Center });
            var sensVal = new TextBlock { Text = _sensitivity.ToString("0.000", CultureInfo.InvariantCulture), Foreground = Theme.AccentCyan, FontSize = 12, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            var sl = new Slider { Minimum = 0.02, Maximum = 0.50, Value = _sensitivity, TickFrequency = 0.005, IsSnapToTickEnabled = true, VerticalAlignment = VerticalAlignment.Center };
            sl.ValueChanged += delegate { _sensitivity = Math.Round(sl.Value, 3); sensVal.Text = _sensitivity.ToString("0.000", CultureInfo.InvariantCulture); };
            Grid.SetColumn(sl, 1); Grid.SetColumn(sensVal, 2);
            sensRow.Children.Add(sl); sensRow.Children.Add(sensVal);
            leftStack.Children.Add(sensRow);

            var cbCtrlMode = MakeCombo(220, new[] {
                new ComboOpt("auto", T("opt_ctrl_auto")),
                new ComboOpt("gamepad", T("opt_ctrl_pad")),
                new ComboOpt("keyboard", T("opt_ctrl_kb")),
                new ComboOpt("dualsense", T("opt_ctrl_ds"))
            }, _cfg.ControlsMode, delegate(string v)
            {
                _cfg.ControlsMode = v;
                _effectiveUiMode = GamepadBridge.ResolveEffectiveUiMode(_cfg, _lastPad);
                _effectiveGlyphStyle = GamepadBridge.ResolveEffectiveGlyphStyle(_cfg, _padLayout, _lastPad);
                UpdateInputShellChrome();
                _pendingUiRebuild = true;
            });
            RegisterNavCombo("tools:ctrl_mode", cbCtrlMode);
            leftStack.Children.Add(MakeSettingRow(T("lbl_ctrl_mode"), null, cbCtrlMode));

            var chkMnk = MakeToggle(_cfg.MnkEnabled, delegate(bool b) { _cfg.MnkEnabled = b; });
            RegisterNavCheck("tools:mnk", chkMnk);
            leftStack.Children.Add(MakeSettingRow(T("lbl_mnk_on"), null, chkMnk));

            var chkCap = MakeToggle(_cfg.MouseCapture, delegate(bool b) { _cfg.MouseCapture = b; });
            RegisterNavCheck("tools:m_cap", chkCap);
            leftStack.Children.Add(MakeSettingRow(T("lbl_m_cap"), null, chkCap));

            var chkInv = MakeToggle(_cfg.MouseInvertY, delegate(bool b) { _cfg.MouseInvertY = b; });
            RegisterNavCheck("tools:m_inv", chkInv);
            leftStack.Children.Add(MakeSettingRow(T("lbl_m_inv"), null, chkInv));

            var chkIme = MakeToggle(_cfg.ImeEnglish, delegate(bool b) { _cfg.ImeEnglish = b; });
            RegisterNavCheck("tools:ime_en", chkIme);
            leftStack.Children.Add(MakeSettingRow(T("lbl_ime_en"), null, chkIme));
            split.Children.Add(leftStack);

            // Right: Bindings list
            var tbl = new StackPanel();
            for (int i = 0; i < _bindings.Count; i++)
            {
                var captured = _bindings[i];
                var row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var lbl = new TextBlock
                {
                    Text = FormatBindingRowLabel(captured),
                    Foreground = Theme.TextPri, FontSize = 11.2, VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                row.Children.Add(lbl);

                var valBox = new Border
                {
                    Background = Theme.BgInput, BorderBrush = Theme.B("#FF304260"), BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(5), Padding = new Thickness(5, 3, 5, 3), Margin = new Thickness(4, 0, 4, 0),
                    Cursor = Cursors.Hand
                };
                var vt = new TextBlock
                {
                    Text = string.IsNullOrEmpty(captured.Value) ? "—" : captured.Value,
                    Foreground = Theme.AccentCyan, FontSize = 10.6, FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis
                };
                _rowValTexts[captured.Key] = vt;
                valBox.Child = vt;
                valBox.MouseLeftButtonUp += delegate { StartListening(captured, false); };
                Grid.SetColumn(valBox, 1); row.Children.Add(valBox);

                var btns = new StackPanel { Orientation = Orientation.Horizontal };
                btns.Children.Add(MakeSmallBtn(T("btn_key_bind"), "#FF0284C7", delegate { StartListening(captured, false); }));
                btns.Children.Add(MakeSmallBtn(T("btn_key_add"), "#FF334155", delegate { StartListening(captured, true); }));
                btns.Children.Add(MakeSmallBtn("✕", "#FF47212E", delegate { captured.Value = ""; RefreshAllBindingTexts(); }));
                Grid.SetColumn(btns, 2); row.Children.Add(btns);

                var rowWrap = new Border
                {
                    CornerRadius = new CornerRadius(6),
                    BorderThickness = new Thickness(1),
                    BorderBrush = Brushes.Transparent,
                    Background = Brushes.Transparent,
                    Padding = new Thickness(4, 2, 4, 2),
                    Margin = new Thickness(0, 1, 0, 1),
                    Child = row
                };
                _rowBorders[captured.Key] = rowWrap;
                RegisterNav("tools:bind:" + captured.Key, rowWrap, delegate { StartListening(captured, false); });
                tbl.Children.Add(rowWrap);
            }
            Grid.SetColumn(tbl, 2);
            split.Children.Add(tbl);
            keyWrap.Children.Add(split);
            wrap.Children.Add(MakeCard(keyWrap));

            // 2. Physical Joystick Button Mapping (GARUDA_PAD_BUTTONS)
            wrap.Children.Add(BuildPadButtonsCard());
            return wrap;
        }

        // ======================= SETTINGS SUB-TAB 4: GAME & PATHS =======================
        private UIElement BuildSettingsPathsTab()
        {
            var wrap = new StackPanel();
            var pathsCard = new StackPanel();
            pathsCard.Children.Add(CardTitle(T("lbl_game_dir")));
            var gdRow = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            gdRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            gdRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            gdRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var gdBox = new TextBox { Text = _cfg.GameDir, Height = 32 };
            gdBox.TextChanged += delegate { _cfg.GameDir = gdBox.Text.Trim(); UpdateBottomActionBar(); };
            gdRow.Children.Add(gdBox);
            Action browseAct = delegate
            {
                using (var dlg = new System.Windows.Forms.FolderBrowserDialog())
                {
                    dlg.SelectedPath = Directory.Exists(_cfg.GameDir) ? _cfg.GameDir : @"C:\Games";
                    if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        _cfg.GameDir = dlg.SelectedPath;
                        gdBox.Text = _cfg.GameDir;
                        if (File.Exists(System.IO.Path.Combine(_cfg.GameDir, "game_scarlett_master.exe")))
                            CoreServices.SaveGameDir(_cfg.GameDir);
                        UpdateBottomActionBar();
                    }
                }
            };
            var gdBtn = MakeAccentBtn("📂  " + T("btn_browse"), Theme.BlueGrad(), "#FF38BDF8", 32, browseAct);
            Grid.SetColumn(gdBtn, 2); gdRow.Children.Add(gdBtn);
            RegisterNavButton("tools:browse", gdBtn, browseAct);
            pathsCard.Children.Add(gdRow);

            // Engine Selector: Garuda Engine (garuda.exe) vs LARP More Better (larp.exe)
            var cbEngine = MakeCombo(320, new[] {
                new ComboOpt("garuda", T("eng_opt_garuda")),
                new ComboOpt("larp", T("eng_opt_larp"))
            }, _cfg.EngineChoice, delegate(string eng)
            {
                if (eng == "larp" && string.IsNullOrEmpty(AmerBackend.FindLarpRunner(_cfg.LarpRunnerPath)))
                {
                    _cfg.EngineChoice = "larp";
                    SwitchTab("settings");
                    SetStatus(T("eng_larp_missing"), Theme.AccentAmber);
                    return;
                }
                ApplyEngineChoice(eng);
            });
            RegisterNavCombo("tools:engine_choice", cbEngine);
            pathsCard.Children.Add(MakeSettingRow(T("eng_pick_title"), T("eng_pick_help"), cbEngine));

            var larpRow = new WrapPanel { Margin = new Thickness(0, 2, 0, 8) };
            bool larpFound = !string.IsNullOrEmpty(AmerBackend.FindLarpRunner(_cfg.LarpRunnerPath));
            var bDlLarp = MakeAccentBtn("⬇  " + T("eng_larp_btn_download"), Theme.BlueGrad(), "#FF38BDF8", 30, delegate { StartDownloadLarpEngine(); });
            bDlLarp.Margin = new Thickness(0, 0, 8, 4);
            larpRow.Children.Add(bDlLarp);
            var bBrLarp = MakeGhostBtn("📂  " + T("eng_larp_btn_browse"), 30, delegate { BrowseLarpExeInteractive(); });
            bBrLarp.Margin = new Thickness(0, 0, 8, 4);
            larpRow.Children.Add(bBrLarp);
            var bRelLarp = MakeGhostBtn("🌐  " + T("eng_larp_btn_releases"), 30, delegate
            {
                try { Process.Start(new ProcessStartInfo(AmerBackend.LarpReleasesUrl) { UseShellExecute = true }); } catch { }
            });
            bRelLarp.Margin = new Thickness(0, 0, 8, 4);
            larpRow.Children.Add(bRelLarp);
            pathsCard.Children.Add(larpRow);

            if (_cfg.EngineChoice == "larp" && !larpFound)
            {
                pathsCard.Children.Add(new TextBlock
                {
                    Text = "⚠  " + T("eng_larp_missing"), Foreground = Theme.AccentAmber,
                    FontSize = 11.4, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6)
                });
            }

            var rOpts = _sys.Runners.Select(delegate(string r) { return new ComboOpt(r, System.IO.Path.GetFileName(r) + "  (" + r + ")"); }).ToArray();
            if (rOpts.Length == 0) rOpts = new[] { new ComboOpt("", "—") };
            var rCb = MakeCombo(500, rOpts, _cfg.RunnerPath, delegate(string v)
            {
                _cfg.RunnerPath = v;
                _cfg.EngineChoice = AmerBackend.IsLarpEngine(v) ? "larp" : "garuda";
                if (_cfg.EngineChoice == "larp") _cfg.LarpRunnerPath = v;
                int syncedMods = AmerBackend.SyncModsAcrossEngines(_cfg);
                CoreServices.SaveConfig(_cfg, _padLayout);
                _cacheInfo = StorageProbe.InspectShaderCache(CoreServices.GetCacheDir(_cfg));
                SwitchTab("settings");
                if (syncedMods > 0)
                    SetStatus(AmerBackend.EngineDisplayName(_cfg.RunnerPath) + " • " + TF("eng_mods_synced", syncedMods), Theme.AccentGreen);
            });
            rCb.HorizontalAlignment = HorizontalAlignment.Stretch;
            rCb.Width = double.NaN;
            RegisterNavCombo("tools:runner", rCb);
            pathsCard.Children.Add(new TextBlock { Text = T("lbl_runner_pick"), Foreground = Theme.TextPri, FontSize = 12.2, FontWeight = FontWeights.Medium, Margin = new Thickness(0, 2, 0, 4) });
            pathsCard.Children.Add(rCb);

            // Read-only resolved data/cache/bindings paths (supports GARUDA_DATA_DIR & GARUDA_CACHE_DIR overrides)
            Action<string, string, SolidColorBrush, string> addPathInfoRow = delegate(string k, string v, SolidColorBrush fg, string bgHex)
            {
                var g = new Grid { Margin = new Thickness(0, 4, 0, 4) };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(250) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.Children.Add(new TextBlock { Text = k, Foreground = Theme.TextSec, FontSize = 11.6, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
                var pill = MakePill(v, fg, bgHex);
                pill.HorizontalAlignment = HorizontalAlignment.Left;
                Grid.SetColumn(pill, 2);
                g.Children.Add(pill);
                pathsCard.Children.Add(g);
            };
            addPathInfoRow(T("lbl_data_dir"), Paths.TitleSettingsFile, Theme.AccentCyan, "#1A38BDF8");

            // Interactive Shader Cache Folder picker + SSD/HDD detection
            string curCacheDir = CoreServices.GetCacheDir(_cfg);
            string curCacheBus;
            var curCacheMedia = StorageProbe.DetectDriveMedia(curCacheDir, out curCacheBus);
            double curCacheFreeGb = -1;
            try { curCacheFreeGb = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(curCacheDir))).AvailableFreeSpace / 1073741824.0; } catch { }

            pathsCard.Children.Add(new TextBlock
            {
                Text = T("cache_folder_title"), Foreground = Theme.TextPri, FontSize = 12.2,
                FontWeight = FontWeights.Medium, Margin = new Thickness(0, 10, 0, 2)
            });
            pathsCard.Children.Add(new TextBlock
            {
                Text = T("cache_folder_help"), Foreground = Theme.TextSec, FontSize = 11,
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6)
            });

            var cacheRow = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            cacheRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cacheRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            cacheRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            cacheRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            cacheRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var cacheBox = new TextBox { Text = curCacheDir, IsReadOnly = true, Height = 32 };
            cacheRow.Children.Add(cacheBox);
            Action pickCacheAct = delegate { PickCacheFolderInteractive(); };
            var btnPickCache = MakeAccentBtn("📂  " + T("cache_btn_pick"), Theme.BlueGrad(), "#FF38BDF8", 32, pickCacheAct);
            Grid.SetColumn(btnPickCache, 2);
            cacheRow.Children.Add(btnPickCache);
            RegisterNavButton("tools:pick_cache", btnPickCache, pickCacheAct);
            Action rstCacheAct = delegate
            {
                CoreServices.SetCustomCacheDirForActiveEngine(_cfg, "");
                CoreServices.SaveConfig(_cfg, _padLayout);
                _cacheInfo = StorageProbe.InspectShaderCache(CoreServices.GetCacheDir(_cfg));
                SwitchTab("settings");
                SetStatus(T("msg_saved"), Theme.AccentCyan);
            };
            var btnRstCache = MakeGhostBtn("↺  " + T("cache_btn_default"), 32, rstCacheAct);
            Grid.SetColumn(btnRstCache, 4);
            cacheRow.Children.Add(btnRstCache);
            pathsCard.Children.Add(cacheRow);

            var cachePills = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
            var pEngTag = MakePill(TF("eng_cache_auto_tag", AmerBackend.EngineDisplayName(_cfg.RunnerPath)), Theme.AccentPurple, "#22A855F7");
            pEngTag.Margin = new Thickness(0, 0, 8, 4);
            cachePills.Children.Add(pEngTag);
            if (curCacheMedia == DriveMediaKind.Hdd)
            {
                var pHdd = MakePill("⚠  " + T("cache_badge_hdd"), Theme.AccentRed, "#33EF4444");
                pHdd.Margin = new Thickness(0, 0, 8, 4);
                cachePills.Children.Add(pHdd);
                string recSsd = StorageProbe.RecommendedSsdCacheDir(curCacheDir, _cfg.EngineChoice == "larp" || AmerBackend.IsLarpEngine(_cfg.RunnerPath));
                if (!string.IsNullOrEmpty(recSsd))
                {
                    var bSsd = MakeAccentBtn("⚡  " + TF("cache_btn_move_ssd", recSsd), Theme.PlayGrad(), "#FFFB7185", 26, delegate { SwitchCacheToRecommendedSsd(); });
                    bSsd.Margin = new Thickness(0, 0, 8, 4);
                    cachePills.Children.Add(bSsd);
                }
            }
            else if (curCacheMedia == DriveMediaKind.Ssd)
            {
                var pSsd = MakePill("✓  " + TF("cache_badge_ssd", string.IsNullOrEmpty(curCacheBus) ? "SSD" : curCacheBus, curCacheFreeGb.ToString("0.0", CultureInfo.InvariantCulture)), Theme.AccentGreen, "#2222C55E");
                pSsd.Margin = new Thickness(0, 0, 8, 4);
                cachePills.Children.Add(pSsd);
            }
            else
            {
                var pUnk = MakePill(TF("cache_badge_unknown", curCacheBus, curCacheFreeGb >= 0 ? curCacheFreeGb.ToString("0.0", CultureInfo.InvariantCulture) : "?"), Theme.TextSec, "#1A94A3B8");
                pUnk.Margin = new Thickness(0, 0, 8, 4);
                cachePills.Children.Add(pUnk);
            }
            if (_cacheInfo != null && string.Equals(_cacheInfo.CacheDir, curCacheDir, StringComparison.OrdinalIgnoreCase))
            {
                bool hasCompiled = _cacheInfo.CompiledShaderCount > 0 || _cacheInfo.LarpPackOrCatalogCount > 0;
                var pShaders = MakePill(
                    FormatCacheShaderBadge(_cacheInfo),
                    hasCompiled ? Theme.AccentCyan : Theme.AccentAmber,
                    hasCompiled ? "#1E38BDF8" : "#22F59E0B");
                pShaders.Margin = new Thickness(0, 0, 8, 4);
                cachePills.Children.Add(pShaders);
            }
            pathsCard.Children.Add(cachePills);

            addPathInfoRow(T("lbl_binds_file"), Paths.BindingsFile, Theme.TextPri, "#1A94A3B8");

            var chkSaveLog = MakeToggle(_cfg.SaveLog, delegate(bool b) { _cfg.SaveLog = b; });
            RegisterNavCheck("tools:save_log", chkSaveLog);
            pathsCard.Children.Add(MakeSettingRow(T("lbl_save_log"), null, chkSaveLog));

            var rowBtns = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
            Action saveCfgAct = delegate { CoreServices.SaveConfig(_cfg, _padLayout); SetStatus(T("msg_saved"), Theme.AccentGreen); };
            var bSave = MakeAccentBtn(ActionLbl("X", "💾  " + T("btn_save_cfg")), Theme.BlueGrad(), "#FF38BDF8", 34, saveCfgAct);
            bSave.Margin = new Thickness(0, 0, 8, 6); rowBtns.Children.Add(bSave);
            RegisterNavButton("tools:save_cfg", bSave, saveCfgAct);

            Action resetAllAct = delegate
            {
                string keepLang = _cfg.Language;
                _cfg.ApplyQuickPreset("ss_1080_nat");
                _cfg.DlssPreset = "auto";
                _cfg.DlssInt8 = "off";
                _cfg.FgHudless = true; _cfg.MfgUnlocker = false; _cfg.SyncPresentFg = false;
                _cfg.FpsOverlayMode = "3"; _cfg.ShowPanel = false; _cfg.AutoMinimizeOnPlay = true;
                _cfg.ResetVisualsToEngineDefault();
                _cfg.ResetPerfToEngineDefault();
                _cfg.ResetPostFxAndFpvToDefault();
                _cfg.ModsDisabled = false;
                _cfg.CustomModsDir = "";
                _cfg.RunnerPath = CoreServices.DefaultReleaseRunner();
                _cfg.AdapterName = "";
                _cfg.ExtraOverrides = ""; _cfg.Language = keepLang;
                CoreServices.SaveConfig(_cfg, _padLayout);
                _settingsSubTab = "paths";
                SwitchTab("settings");
                UpdateInputShellChrome();
                SetStatus(T("msg_saved"), Theme.AccentGreen);
            };
            var bRst = MakeGhostBtn("↺  " + T("btn_reset_all"), 34, resetAllAct);
            bRst.Margin = new Thickness(0, 0, 8, 6); rowBtns.Children.Add(bRst);
            RegisterNavButton("tools:reset_all", bRst, resetAllAct);
            pathsCard.Children.Add(rowBtns);
            wrap.Children.Add(MakeCard(pathsCard, 16, 0));
            return wrap;
        }

        // ======================= TAB 4: RUNTIMES (7 GARUDA PACKAGES) =======================
        private string RuntimeInstallPhaseText()
        {
            switch (_runtimeInstallStage)
            {
                case RuntimeInstallStage.Downloading: return T("rt_phase_downloading");
                case RuntimeInstallStage.Extracting: return T("rt_phase_extracting");
                case RuntimeInstallStage.Verifying: return T("rt_phase_verifying");
                case RuntimeInstallStage.Installing: return T("rt_badge_busy");
                default: return T("rt_phase_preparing");
            }
        }

        private ProgressBar MakeOperationProgressBar(Brush accent)
        {
            return new ProgressBar
            {
                Height = 7,
                Margin = new Thickness(0, 5, 0, 0),
                Foreground = accent,
                Background = Theme.Raw(ThemePalette.IsLight ? "#22000000" : "#33FFFFFF"),
                BorderThickness = new Thickness(0),
                Style = TryFindResource("OperationProgress") as Style
            };
        }

        private UIElement BuildRuntimesPage()
        {
            if (!_runtimesChecked)
            {
                _runtimes = RuntimeManager.InspectAll(_cfg);
                _runtimesChecked = true;
            }
            int verifiedCount = GetVerifiedRuntimeCount();
            int missingCount = GetMissingRuntimeCount();

            var wrap = new StackPanel();
            wrap.Children.Add(PageTitle(T("rt_title")));
            wrap.Children.Add(PageSub(TF("rt_sub", verifiedCount, _runtimes.Count)));

            // Summary header card
            var sumCard = new StackPanel();
            var sumTop = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            sumTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            sumTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var sumLeft = new StackPanel();
            sumLeft.Children.Add(CardTitle(T("rt_card_hdr")));
            sumLeft.Children.Add(new TextBlock
            {
                Text = "Base: " + Paths.GarudaAppData + "   •   D3D12: " + Paths.GetD3D12Dir(_cfg.RunnerPath) + (AmerBackend.IsAmer(_cfg.RunnerPath) ? "" : "   •   INT8: " + Paths.GetDlssInt8Dir(_cfg.RunnerPath)),
                Foreground = Theme.TextMuted, FontSize = 11, TextWrapping = TextWrapping.Wrap
            });
            sumTop.Children.Add(sumLeft);

            var sumPill = MakePill(
                TF("rt_pill_fmt", verifiedCount, _runtimes.Count),
                missingCount == 0 ? Theme.AccentGreen : Theme.AccentAmber,
                missingCount == 0 ? "#2222C55E" : "#22F59E0B");
            sumPill.VerticalAlignment = VerticalAlignment.Top;
            Grid.SetColumn(sumPill, 1);
            sumTop.Children.Add(sumPill);
            sumCard.Children.Add(sumTop);

            var sumActs = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
            Action recheckAct = delegate
            {
                if (_runtimeBusy) return;
                RefreshRuntimesReadOnly(true);
                SetStatus(TF("rt_pill_fmt", GetVerifiedRuntimeCount(), _runtimes.Count), GetMissingRuntimeCount() == 0 ? Theme.AccentGreen : Theme.AccentAmber);
            };
            var bRecheck = MakeGhostBtn("↻  " + T("rt_recheck"), 32, recheckAct);
            bRecheck.IsEnabled = !_runtimeBusy;
            bRecheck.Margin = new Thickness(0, 0, 8, 6);
            RegisterNavButton("rt:recheck", bRecheck, recheckAct);
            sumActs.Children.Add(bRecheck);

            Action openBaseAct = delegate
            {
                try
                {
                    if (!Directory.Exists(Paths.GarudaAppData)) Directory.CreateDirectory(Paths.GarudaAppData);
                    Process.Start("explorer.exe", "\"" + Paths.GarudaAppData + "\"");
                }
                catch { }
            };
            var bOpenBase = MakeGhostBtn("📂  " + T("rt_open_folder"), 32, openBaseAct);
            bOpenBase.Margin = new Thickness(0, 0, 8, 6);
            RegisterNavButton("rt:open_base", bOpenBase, openBaseAct);
            sumActs.Children.Add(bOpenBase);

            if (missingCount > 0)
            {
                Action instAllAct = delegate
                {
                    var todo = new List<RuntimePackageStatus>();
                    for (int ri = 0; ri < _runtimes.Count; ri++)
                    {
                        if (_runtimes[ri].State == RuntimeState.Missing) todo.Add(_runtimes[ri]);
                    }
                    if (todo.Count > 0) StartRuntimeInstall(todo);
                };
                var bInstAll = MakeAccentBtn("⬇  " + TF("rt_install_all", missingCount), Theme.PlayGrad(), "#FFF43F5E", 32, instAllAct);
                bInstAll.IsEnabled = (!_runtimeBusy && !IsProcessRunning());
                bInstAll.Margin = new Thickness(0, 0, 8, 6);
                RegisterNavButton("rt:install_all", bInstAll, instAllAct);
                sumActs.Children.Add(bInstAll);
            }
            else
            {
                var okBadge = MakePill("✓  " + T("rt_all_ok"), Theme.AccentGreen, "#1E22C55E");
                okBadge.VerticalAlignment = VerticalAlignment.Center;
                sumActs.Children.Add(okBadge);
            }
            sumCard.Children.Add(sumActs);
            if (_runtimeInstallTotal > 0)
            {
                int completed = _runtimeInstallResults.Count;
                int failed = _runtimeInstallResults.Count(result => !result.Value);
                string summary = _runtimeBusy ? TF("rt_progress_count", completed, _runtimeInstallTotal)
                    : failed == 0 ? TF("rt_result_success", completed) : TF("rt_result_failed", completed - failed, failed);
                var color = _runtimeBusy ? Theme.AccentCyan : failed == 0 ? Theme.AccentGreen : Theme.AccentRed;
                sumCard.Children.Add(new TextBlock
                {
                    Text = summary, Foreground = _runtimeBusy ? Theme.TextPri : color, Margin = new Thickness(0, 6, 0, 0), TextWrapping = TextWrapping.Wrap
                });
                if (_runtimeInstallTotal > 1)
                {
                    var batchProgress = MakeOperationProgressBar(color);
                    batchProgress.Maximum = _runtimeInstallTotal;
                    batchProgress.Value = completed;
                    System.Windows.Automation.AutomationProperties.SetName(batchProgress, summary);
                    sumCard.Children.Add(batchProgress);
                }
            }
            wrap.Children.Add(MakeCard(sumCard));

            // 7 Package Cards
            for (int i = 0; i < _runtimes.Count; i++)
            {
                var pkg = _runtimes[i];
                bool isPkgBusy = _runtimeBusy && _runtimeBusyId == pkg.Id;
                bool installResult;
                bool attempted = _runtimeInstallResults.TryGetValue(pkg.Id, out installResult);
                bool installFailed = attempted && !installResult;
                bool verified = pkg.State == RuntimeState.Verified || (_runtimeBusy && attempted && installResult);

                var row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var info = new StackPanel();
                var titleRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
                titleRow.Children.Add(new TextBlock
                {
                    Text = pkg.Title, Foreground = Theme.TextPri, FontSize = 13.8, FontWeight = FontWeights.Bold,
                    VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 2)
                });
                var verPill = MakePill(pkg.Tag, Theme.AccentCyan, "#1E334155");
                verPill.Margin = new Thickness(0, 0, 8, 2);
                titleRow.Children.Add(verPill);

                string badgeTxt;
                SolidColorBrush badgeFg;
                string badgeBg;
                if (isPkgBusy)
                {
                    badgeTxt = T("rt_badge_busy");
                    badgeFg = Theme.AccentPink;
                    badgeBg = "#26F43F5E";
                }
                else if (installFailed)
                {
                    badgeTxt = T("rt_badge_failed");
                    badgeFg = Theme.AccentRed;
                    badgeBg = "#22EF4444";
                }
                else if (verified)
                {
                    badgeTxt = "✓  " + T("rt_badge_verified");
                    badgeFg = Theme.AccentGreen;
                    badgeBg = "#2222C55E";
                }
                else if (pkg.State == RuntimeState.Present)
                {
                    badgeTxt = "✓  " + TF("rt_badge_present", pkg.FirstShaPrefix);
                    badgeFg = Theme.AccentCyan;
                    badgeBg = "#2238BDF8";
                }
                else
                {
                    badgeTxt = "⚠  " + T("rt_badge_missing");
                    badgeFg = Theme.AccentAmber;
                    badgeBg = "#22F59E0B";
                }
                var stPill = MakePill(badgeTxt, badgeFg, badgeBg);
                stPill.Margin = new Thickness(0, 0, 0, 2);
                titleRow.Children.Add(stPill);
                info.Children.Add(titleRow);

                info.Children.Add(new TextBlock
                {
                    Text = (_cfg.Language == "en") ? pkg.DescriptionEn : pkg.DescriptionId,
                    Foreground = Theme.TextSec, FontSize = 11.4, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4)
                });

                string pathLine = (!verified && pkg.State == RuntimeState.Missing && pkg.MissingFiles.Count > 0)
                    ? TF("rt_missing_prefix", string.Join(", ", pkg.MissingFiles.ToArray())) + "   •   " + pkg.ResolvedDir
                    : TF("rt_present_note", pkg.ResolvedDir);
                info.Children.Add(new TextBlock
                {
                    Text = pathLine,
                    Foreground = (!verified && pkg.State == RuntimeState.Missing) ? Theme.AccentAmber : Theme.TextMuted,
                    FontSize = 10.6, FontFamily = new FontFamily("Consolas"), TextWrapping = TextWrapping.Wrap
                });
                if (isPkgBusy)
                {
                    _runtimePhaseText = new TextBlock
                    {
                        Text = RuntimeInstallPhaseText(), Foreground = Theme.TextPri,
                        Margin = new Thickness(0, 8, 0, 0), FontSize = 11.4
                    };
                    info.Children.Add(_runtimePhaseText);
                    var packageProgress = MakeOperationProgressBar(Theme.AccentCyan);
                    packageProgress.IsIndeterminate = true;
                    System.Windows.Automation.AutomationProperties.SetName(packageProgress, pkg.Title);
                    info.Children.Add(packageProgress);
                }
                row.Children.Add(info);

                var btns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                if ((!verified && pkg.State == RuntimeState.Missing) || installFailed)
                {
                    Action instOne = delegate { StartRuntimeInstall(new List<RuntimePackageStatus> { pkg }); };
                    var bInst = MakeAccentBtn("⬇  " + T(installFailed ? "rt_btn_retry" : "rt_btn_install"), Theme.BlueGrad(), "#FF38BDF8", 30, instOne);
                    bInst.IsEnabled = (!_runtimeBusy && !IsProcessRunning());
                    bInst.Margin = new Thickness(0, 0, 6, 0);
                    RegisterNavButton("rt:inst:" + pkg.Id, bInst, instOne);
                    btns.Children.Add(bInst);
                }

                Action impOne = delegate { ImportRuntimePackage(pkg); };
                var bImp = MakeGhostBtn("📥  " + T("rt_btn_import"), 30, impOne);
                bImp.IsEnabled = !_runtimeBusy;
                bImp.Margin = new Thickness(0, 0, 6, 0);
                RegisterNavButton("rt:imp:" + pkg.Id, bImp, impOne);
                btns.Children.Add(bImp);

                Action dirOne = delegate
                {
                    try
                    {
                        string target = pkg.ResolvedDir;
                        if (!Directory.Exists(target)) Directory.CreateDirectory(target);
                        Process.Start("explorer.exe", "\"" + target + "\"");
                    }
                    catch { }
                };
                var bDir = MakeGhostBtn("📂  " + T("rt_btn_folder"), 30, dirOne);
                RegisterNavButton("rt:dir:" + pkg.Id, bDir, dirOne);
                btns.Children.Add(bDir);

                Grid.SetColumn(btns, 2);
                row.Children.Add(btns);
                wrap.Children.Add(MakeCard(row, 14, 10));
            }

            var sdlNote = new Border
            {
                Background = Theme.B("#1A38BDF8"), BorderBrush = Theme.BorderCard, BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9), Padding = new Thickness(12, 9, 12, 9), Margin = new Thickness(0, 4, 0, 0)
            };
            sdlNote.Child = UiIcons.Apply(new TextBlock { Text = "ℹ  " + T("rt_sdl_note"), Foreground = Theme.TextSec, FontSize = 11.2, TextWrapping = TextWrapping.Wrap });
            wrap.Children.Add(sdlNote);

            return wrap;
        }

        private void StartRuntimeInstall(List<RuntimePackageStatus> packages)
        {
            if (packages == null || packages.Count == 0) return;
            if (_runtimeBusy || IsProcessRunning() || _updateState == "installing")
            {
                SetStatus(T("rt_busy_warn"), Theme.AccentAmber);
                return;
            }
            _runtimeBusy = true;
            _runtimeBusyId = packages[0].Id;
            _runtimeInstallStage = RuntimeInstallStage.Preparing;
            _runtimeInstallTotal = packages.Count;
            _runtimeInstallResults.Clear();
            UpdateBottomActionBar();
            if (_activeTab == "runtimes") SwitchTab("runtimes");

            var bg = new Thread(delegate()
            {
                for (int i = 0; i < packages.Count; i++)
                {
                    var pkg = packages[i];
                    var next = i + 1 < packages.Count ? packages[i + 1] : null;
                    bool installed;
                    try
                    {
                        installed = RuntimeManager.InstallPackage(pkg, _cfg, delegate(string msg)
                        {
                            AppendConsoleLog("sys", msg);
                        }, delegate(RuntimeInstallStage stage)
                        {
                            Dispatcher.BeginInvoke(new Action(delegate
                            {
                                if (!_runtimeBusy || _runtimeBusyId != pkg.Id) return;
                                _runtimeInstallStage = stage;
                                if (_runtimePhaseText != null) _runtimePhaseText.Text = RuntimeInstallPhaseText();
                            }));
                        });
                    }
                    catch (Exception ex)
                    {
                        AppendConsoleLog("stderr", pkg.Title + ": " + ex.Message);
                        installed = false;
                    }
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        _runtimeInstallResults[pkg.Id] = installed;
                        if (next != null)
                        {
                            _runtimeBusyId = next.Id;
                            _runtimeInstallStage = RuntimeInstallStage.Preparing;
                            if (_activeTab == "runtimes") SwitchTab("runtimes");
                            return;
                        }

                        _runtimeBusy = false;
                        _runtimeBusyId = "";
                        RefreshRuntimesReadOnly(_activeTab == "runtimes");
                        int failed = _runtimeInstallResults.Count(result => !result.Value);
                        SetStatus(failed == 0 ? T("rt_install_done") : TF("rt_install_failed", failed),
                            failed == 0 ? Theme.AccentGreen : Theme.AccentRed);
                    }));
                }
            });
            bg.IsBackground = true;
            bg.Start();
        }

        private void ImportRuntimePackage(RuntimePackageStatus pkg)
        {
            if (_runtimeBusy || _updateState == "installing") return;
            using (var dlg = new System.Windows.Forms.OpenFileDialog())
            {
                dlg.Multiselect = true;
                dlg.Title = pkg.Title + " — " + T("rt_btn_import");
                dlg.Filter = "Runtime Files (*.dll;*.txt;*.zip;*.nupkg)|*.dll;*.txt;*.zip;*.nupkg|All Files (*.*)|*.*";
                if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK && dlg.FileNames.Length > 0)
                {
                    bool ok = RuntimeManager.ImportPackageFiles(pkg, dlg.FileNames, delegate(string msg)
                    {
                        AppendConsoleLog("sys", msg);
                    });
                    RefreshRuntimesReadOnly(_activeTab == "runtimes");
                    UpdateBottomActionBar();
                    SetStatus(ok ? TF("rt_import_done", pkg.ResolvedDir) : T("st_bar_failed"),
                        ok ? Theme.AccentGreen : Theme.AccentRed);
                }
            }
        }

        // ======================= TAB 5: CONSOLE & LIVE OUTPUT =======================
        private UIElement BuildConsolePage()
        {
            var wrap = new StackPanel();
            wrap.Children.Add(PageTitle(T("con_title")));
            wrap.Children.Add(PageSub(T("con_sub")));

            // Top diagnostics & toolbar card
            var barCard = new StackPanel();
            var diagRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };

            Action prepAct = delegate { StartPrepareShaders(); };
            var bPrep = MakeAccentBtn("◈  " + T("btn_prepare_shaders"), Theme.BlueGrad(), "#FF38BDF8", 32, prepAct);
            bPrep.IsEnabled = !_runtimeBusy;
            bPrep.Margin = new Thickness(0, 0, 8, 6);
            RegisterNavButton("con:shaders", bPrep, prepAct);
            diagRow.Children.Add(bPrep);

            Action chkPadsAct = delegate
            {
                GamepadBridge.InvalidateDeviceCache();
                PollAndApplyHotplug(true);
                string padMsg = (_lastPad != null && _lastPad.Connected)
                    ? TF("pad_connected_fmt", _lastPad.DeviceName, _lastPad.Backend) + " (RawMask=0x" + _lastPad.RawButtonsMask.ToString("X8") + ")"
                    : T("pad_km_mode");
                AppendConsoleLog("sys", "[PadCheck] " + padMsg);
                SetStatus(padMsg, Theme.AccentCyan);
            };
            var bPads = MakeGhostBtn("🎮  " + T("con_check_pads"), 32, chkPadsAct);
            bPads.Margin = new Thickness(0, 0, 8, 6);
            RegisterNavButton("con:pads", bPads, chkPadsAct);
            diagRow.Children.Add(bPads);

            Action nvProfAct = delegate
            {
                if (string.IsNullOrEmpty(_cfg.RunnerPath) || !File.Exists(_cfg.RunnerPath))
                {
                    AppendConsoleLog("stderr", T("err_norunner"));
                    return;
                }
                string outTxt = CoreServices.RunQuickCmd(_cfg.RunnerPath, "nv-profile", 4000);
                AppendConsoleLog("sys", "[nv-profile]\n" + outTxt);
            };
            var bNv = MakeGhostBtn("⚙  " + T("con_nv_profile"), 32, nvProfAct);
            bNv.Margin = new Thickness(0, 0, 8, 6);
            RegisterNavButton("con:nv", bNv, nvProfAct);
            diagRow.Children.Add(bNv);

            Action unmuteAct = delegate
            {
                int cleared = AudioUnmuter.ClearPersistedMuteForExe(null);
                string msg = TF("msg_unmute_ok", cleared);
                AppendConsoleLog("sys", msg);
                SetStatus(msg, Theme.AccentGreen);
            };
            var bUnmute = MakeGhostBtn("🔊  " + T("btn_unmute_now"), 32, unmuteAct);
            bUnmute.Margin = new Thickness(0, 0, 8, 6);
            RegisterNavButton("con:unmute", bUnmute, unmuteAct);
            diagRow.Children.Add(bUnmute);
            barCard.Children.Add(diagRow);

            // Filter pills + search + log export actions
            var filterRow = new WrapPanel();
            _consoleCountAll = new TextBlock { FontSize = 11.2, FontWeight = FontWeights.SemiBold };
            _consoleCountInfo = new TextBlock { FontSize = 11.2, FontWeight = FontWeights.SemiBold };
            _consoleCountWarn = new TextBlock { FontSize = 11.2, FontWeight = FontWeights.SemiBold };
            _consoleCountError = new TextBlock { FontSize = 11.2, FontWeight = FontWeights.SemiBold };

            Action<string, TextBlock, SolidColorBrush> addFilterPill = delegate(string fKey, TextBlock lblTxt, SolidColorBrush accent)
            {
                bool active = (_consoleFilter == fKey);
                lblTxt.Foreground = active ? Theme.TextPri : Theme.TextSec;
                var pillBd = new Border
                {
                    Background = active ? Theme.BgCardAlt : Theme.BgInput,
                    BorderBrush = active ? accent : Theme.BorderCard,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(7),
                    Padding = new Thickness(10, 5, 10, 5),
                    Margin = new Thickness(0, 0, 6, 6),
                    Cursor = Cursors.Hand,
                    Child = lblTxt
                };
                Action setFilterAct = delegate
                {
                    _consoleFilter = fKey;
                    SwitchTab("console");
                };
                pillBd.MouseLeftButtonUp += delegate { setFilterAct(); };
                RegisterNav("con:f:" + fKey, pillBd, setFilterAct);
                filterRow.Children.Add(pillBd);
            };
            addFilterPill("all", _consoleCountAll, Theme.AccentCyan);
            addFilterPill("info", _consoleCountInfo, Theme.TextSec);
            addFilterPill("warn", _consoleCountWarn, Theme.AccentAmber);
            addFilterPill("error", _consoleCountError, Theme.AccentRed);

            var searchBox = new TextBox
            {
                Width = 210, Height = 29, Text = _consoleSearch ?? "", Margin = new Thickness(4, 0, 8, 6),
                ToolTip = T("con_search_hint")
            };
            searchBox.TextChanged += delegate
            {
                _consoleSearch = searchBox.Text ?? "";
                RebuildConsoleOutputPanel();
            };
            filterRow.Children.Add(searchBox);

            var chkAuto = new CheckBox
            {
                IsChecked = _consoleAutoScroll, Content = T("con_autoscroll"),
                Foreground = Theme.TextSec, FontSize = 11.2, VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(2, 0, 10, 6)
            };
            chkAuto.Checked += delegate { _consoleAutoScroll = true; if (_consoleScroll != null) _consoleScroll.ScrollToEnd(); };
            chkAuto.Unchecked += delegate { _consoleAutoScroll = false; };
            filterRow.Children.Add(chkAuto);

            Action copyAct = delegate
            {
                try
                {
                    var sb = new StringBuilder();
                    lock (_logLock)
                    {
                        for (int ci = 0; ci < _consoleLogs.Count; ci++)
                        {
                            var ce = _consoleLogs[ci];
                            if (MatchesConsoleFilter(ce))
                                sb.AppendLine(ce.Timestamp + " [" + ce.Source + "] " + ce.Text);
                        }
                    }
                    Clipboard.SetText(sb.ToString());
                    SetStatus(T("con_copied"), Theme.AccentCyan);
                }
                catch { }
            };
            var bCopyLog = MakeGhostBtn("📋  " + T("con_copy"), 29, copyAct);
            bCopyLog.Margin = new Thickness(0, 0, 6, 6);
            filterRow.Children.Add(bCopyLog);

            Action clearAct = delegate
            {
                lock (_logLock) { _consoleLogs.Clear(); }
                RebuildConsoleOutputPanel();
            };
            var bClrLog = MakeGhostBtn("🗑  " + T("con_clear"), 29, clearAct);
            bClrLog.Margin = new Thickness(0, 0, 6, 6);
            filterRow.Children.Add(bClrLog);

            Action saveLogAct = delegate
            {
                try
                {
                    Directory.CreateDirectory(Paths.LogsDir);
                    string outPath = System.IO.Path.Combine(Paths.LogsDir, "console-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".log");
                    var sb = new StringBuilder();
                    lock (_logLock)
                    {
                        for (int ci = 0; ci < _consoleLogs.Count; ci++)
                        {
                            var ce = _consoleLogs[ci];
                            sb.AppendLine(ce.Timestamp + " [" + ce.Source + "] " + ce.Text);
                        }
                    }
                    File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(false));
                    SetStatus(TF("con_saved", outPath), Theme.AccentGreen);
                }
                catch (Exception ex)
                {
                    SetStatus(ex.Message, Theme.AccentRed);
                }
            };
            var bSaveLog = MakeGhostBtn("💾  " + T("con_save_log"), 29, saveLogAct);
            bSaveLog.Margin = new Thickness(0, 0, 8, 6);
            filterRow.Children.Add(bSaveLog);
            Action openLogsAct = delegate { OpenLogsFolder(); };
            var bOpenLogs = MakeGhostBtn("📂  " + T("con_open_logs"), 29, openLogsAct);
            bOpenLogs.Margin = new Thickness(0, 0, 0, 6);
            filterRow.Children.Add(bOpenLogs);
            RegisterNavButton("console:open_logs", bOpenLogs, openLogsAct);

            barCard.Children.Add(filterRow);
            wrap.Children.Add(MakeCard(barCard, 14, 12));

            // Terminal output viewport
            _consoleOutputPanel = new StackPanel();
            _consoleScroll = new ScrollViewer
            {
                Height = 440,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = _consoleOutputPanel
            };
            var termCard = new Border
            {
                Background = Theme.B("#FF080D18"),
                BorderBrush = Theme.BorderCard,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12),
                Child = _consoleScroll
            };
            wrap.Children.Add(termCard);

            RebuildConsoleOutputPanel();
            return wrap;
        }

        private bool MatchesConsoleFilter(ConsoleLogEntry entry)
        {
            if (entry == null) return false;
            if (_consoleFilter != "all" && entry.Level != _consoleFilter) return false;
            if (!string.IsNullOrWhiteSpace(_consoleSearch))
            {
                string q = _consoleSearch.Trim();
                if ((entry.Text ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                    (entry.Source ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
                    return false;
            }
            return true;
        }

        private UIElement MakeConsoleRowElement(ConsoleLogEntry entry)
        {
            SolidColorBrush fg = Theme.TextPri;
            if (entry.Level == "error") fg = Theme.B("#FFFCA5A5");
            else if (entry.Level == "warn") fg = Theme.B("#FFFDE68A");
            else if (entry.Source == "SYS") fg = Theme.AccentCyan;

            return new TextBlock
            {
                Text = entry.Timestamp + " [" + entry.Source + "] " + entry.Text,
                Foreground = fg,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11.3,
                LineHeight = 16.5,
                TextWrapping = TextWrapping.NoWrap,
                Margin = new Thickness(0, 1, 0, 1)
            };
        }

        private void UpdateConsoleCountLabels()
        {
            int cAll = 0, cInfo = 0, cWarn = 0, cErr = 0;
            lock (_logLock)
            {
                cAll = _consoleLogs.Count;
                for (int i = 0; i < _consoleLogs.Count; i++)
                {
                    string lv = _consoleLogs[i].Level;
                    if (lv == "error") cErr++;
                    else if (lv == "warn") cWarn++;
                    else cInfo++;
                }
            }
            if (_consoleCountAll != null) _consoleCountAll.Text = T("con_filter_all") + " (" + cAll + ")";
            if (_consoleCountInfo != null) _consoleCountInfo.Text = T("con_filter_info") + " (" + cInfo + ")";
            if (_consoleCountWarn != null) _consoleCountWarn.Text = T("con_filter_warn") + " (" + cWarn + ")";
            if (_consoleCountError != null) _consoleCountError.Text = T("con_filter_error") + " (" + cErr + ")";
        }

        private void RebuildConsoleOutputPanel()
        {
            if (_consoleOutputPanel == null) return;
            _consoleOutputPanel.Children.Clear();
            int added = 0;
            lock (_logLock)
            {
                for (int i = 0; i < _consoleLogs.Count; i++)
                {
                    var e = _consoleLogs[i];
                    if (MatchesConsoleFilter(e))
                    {
                        _consoleOutputPanel.Children.Add(MakeConsoleRowElement(e));
                        added++;
                    }
                }
            }
            if (added == 0)
            {
                _consoleOutputPanel.Children.Add(new TextBlock
                {
                    Tag = "empty",
                    Text = T("con_empty"),
                    Foreground = Theme.TextMuted,
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(4, 16, 4, 16)
                });
            }
            UpdateConsoleCountLabels();
            if (_consoleAutoScroll && _consoleScroll != null) _consoleScroll.ScrollToEnd();
        }

        // ======================= TAB 6: TOOLS & SAVES =======================
        private UIElement BuildToolsPage()
        {
            var wrap = new StackPanel();
            wrap.Children.Add(PageTitle(T("nav_tools")));
            wrap.Children.Add(PageSub(T("nv_heap_desc")));

            var toolsGrid = new Grid();
            toolsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            toolsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            toolsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var nv = new StackPanel();
            nv.Children.Add(CardTitle("NVIDIA Shader Heap & Audio"));
            nv.Children.Add(new TextBlock { Text = T("nv_heap_desc"), Foreground = Theme.TextSec, FontSize = 11.4, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) });
            var nvBtns = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
            Action act1024 = delegate { CoreServices.RunNvProfileAdmin(_cfg.RunnerPath, 1024); };
            var b1024 = MakeAccentBtn("⚙  " + T("btn_nv_1024"), Theme.BlueGrad(), "#FF38BDF8", 32, act1024);
            b1024.Margin = new Thickness(0, 0, 6, 6); nvBtns.Children.Add(b1024);
            RegisterNavButton("tools:nv1024", b1024, act1024);

            Action act2048 = delegate { CoreServices.RunNvProfileAdmin(_cfg.RunnerPath, 2048); };
            var b2048 = MakeGhostBtn("⚙  " + T("btn_nv_2048"), 32, act2048);
            b2048.Margin = new Thickness(0, 0, 6, 6);
            // VODKA's `nvprofile` (garuda.exe 2.x) takes no size: it always sets bit 0x40000000 (1024 MiB), so a 2048 button
            // there did the same as 1024. And the driver's compiled-shader cache follows this setting: a different value
            // would recompile all ~97k pipelines (hours). Only the AMER-era `nv-profile --mb` runners get the 2048 choice.
            if (!CoreServices.HasVodkaNvProfile(_cfg.RunnerPath))
            {
                nvBtns.Children.Add(b2048);
                RegisterNavButton("tools:nv2048", b2048, act2048);
            }

            Action actQuery = delegate
            {
                if (!string.IsNullOrEmpty(_cfg.RunnerPath) && File.Exists(_cfg.RunnerPath))
                    _nvOutBox.Text = CoreServices.RunQuickCmd(_cfg.RunnerPath, "nv-profile", 3000);
                _sys = CoreServices.ProbeSystem(_cfg.RunnerPath);
            };
            var bQ = MakeGhostBtn("🔍  " + T("btn_nv_query"), 32, actQuery);
            bQ.Margin = new Thickness(0, 0, 6, 6); nvBtns.Children.Add(bQ);
            RegisterNavButton("tools:nvquery", bQ, actQuery);

            Action actUnmute = delegate
            {
                int n = AudioUnmuter.ClearPersistedMuteForExe(null);
                string m = TF("msg_unmute_ok", n);
                _nvOutBox.Text = m;
                SetStatus(m, Theme.AccentGreen);
            };
            var bUnm = MakeGhostBtn("🔊  " + T("btn_unmute_now"), 32, actUnmute);
            bUnm.Margin = new Thickness(0, 0, 6, 6); nvBtns.Children.Add(bUnm);
            RegisterNavButton("tools:unmute", bUnm, actUnmute);
            nv.Children.Add(nvBtns);
            _nvOutBox = new TextBox
            {
                IsReadOnly = true, AcceptsReturn = true, Height = 82, FontFamily = new FontFamily("Consolas"),
                FontSize = 11, Text = "Status: " + _sys.NvHeapText
            };
            nv.Children.Add(_nvOutBox);
            toolsGrid.Children.Add(MakeCard(nv, 16, 0));

            var sv = new StackPanel();
            sv.Children.Add(CardTitle("Save Game Backup (SHA-256) & Shortcuts"));
            var svMsg = new TextBlock { Foreground = Theme.AccentGreen, FontSize = 11.4, Margin = new Thickness(0, 6, 0, 8), TextWrapping = TextWrapping.Wrap };
            Action actBackup = delegate
            {
                svMsg.Text = CoreServices.BackupSaves(_cfg.Language);
                SetStatus(svMsg.Text, Theme.AccentGreen);
            };
            var bBk = MakeAccentBtn(ActionLbl("A", "💾  " + T("btn_backup_save")), Theme.PlayGrad(), "#FFF43F5E", 34, actBackup);
            bBk.HorizontalAlignment = HorizontalAlignment.Left;
            RegisterNavButton("tools:backup", bBk, actBackup);
            sv.Children.Add(bBk);
            sv.Children.Add(svMsg);

            var fw = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
            Action<string, string, string> addDirBtn = delegate(string navKey, string label, string path)
            {
                Action openAct = delegate
                {
                    try
                    {
                        if (!Directory.Exists(path) && !File.Exists(path)) Directory.CreateDirectory(path);
                        Process.Start("explorer.exe", "\"" + path + "\"");
                    }
                    catch { }
                };
                bool isFile = !string.IsNullOrEmpty(path) && System.IO.Path.HasExtension(path) && !Directory.Exists(path);
                var b = MakeGhostBtn((isFile ? "📄  " : "📂  ") + label, 30, openAct);
                b.Margin = new Thickness(0, 0, 6, 6);
                RegisterNavButton("tools:dir:" + navKey, b, openAct);
                fw.Children.Add(b);
            };
            addDirBtn("game", T("btn_open_game"), _cfg.GameDir);
            addDirBtn("cache", T("btn_open_cache"), CoreServices.GetCacheDir(_cfg));
            addDirBtn("data", T("btn_open_data"), Paths.GarudaAppData);
            addDirBtn("logs", T("btn_open_logs"), Paths.LogsDir);
            addDirBtn("mods", T("btn_open_mods"), CoreServices.GetPrimaryModsFolderToOpen(_cfg));
            addDirBtn("binds", T("btn_open_binds"), File.Exists(Paths.BindingsFile) ? Paths.BindingsFile : System.IO.Path.Combine(Paths.RepoRoot, "bindings.ini"));
            addDirBtn("settings", T("btn_open_settings"), Paths.SettingsFile);
            addDirBtn("titleini", T("btn_open_title_ini"), Paths.TitleSettingsFile);
            sv.Children.Add(fw);
            var svCard = MakeCard(sv, 16, 0);
            Grid.SetColumn(svCard, 2);
            toolsGrid.Children.Add(svCard);
            wrap.Children.Add(toolsGrid);

            var updCard = BuildUpdateCard() as FrameworkElement;
            if (updCard != null) { updCard.Margin = new Thickness(0, 14, 0, 0); wrap.Children.Add(updCard); }
            var ecCard = BuildEngineCheckCard() as FrameworkElement;
            if (ecCard != null) { ecCard.Margin = new Thickness(0, 14, 0, 0); wrap.Children.Add(ecCard); }

            return wrap;
        }

        private Border BuildPadButtonsCard()
        {
            var card = new StackPanel();
            card.Children.Add(CardTitle(T("pad_btn_hdr")));
            card.Children.Add(new TextBlock
            {
                Text = T("pad_btn_sub"), Foreground = Theme.TextSec, FontSize = 11.4,
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10)
            });

            // Preset selector + Apply + Preview
            var topRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
            topRow.Children.Add(new TextBlock
            {
                Text = T("pad_btn_preset_lbl") + ":", Foreground = Theme.TextPri, FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 6)
            });

            string curPadPreset = DetectPadButtonsPresetKey();
            var cbPadPreset = MakeCombo(235, new[] {
                new ComboOpt("vendor", T("pad_preset_vendor")),
                new ComboOpt("playstation", T("pad_preset_ps")),
                new ComboOpt("directinput", T("pad_preset_dinput")),
                new ComboOpt("nintendo", T("pad_preset_nintendo")),
                new ComboOpt("custom", T("pad_preset_custom"))
            }, curPadPreset, delegate(string v)
            {
                if (v == "vendor")
                {
                    _padLayout.ApplyPadButtonsPreset("vendor");
                }
                else if (v == "playstation" || v == "directinput" || v == "nintendo")
                {
                    _padLayout.ApplyPadButtonsPreset(v);
                }
                else
                {
                    _padLayout.UseCustomPadButtons = true;
                }
                _padLayout.Save();
                CoreServices.SaveConfig(_cfg, _padLayout);
                RefreshPadButtonsGrid();
            });
            cbPadPreset.Height = 30;
            cbPadPreset.Margin = new Thickness(0, 0, 10, 6);
            RegisterNavCombo("tools:pad_btn_preset", cbPadPreset);
            topRow.Children.Add(cbPadPreset);

            Action applyPadAct = delegate
            {
                _padLayout.Save();
                CoreServices.SaveConfig(_cfg, _padLayout);
                SetStatus(T("msg_saved"), Theme.AccentGreen);
            };
            var bApplyPad = MakeAccentBtn("✓  " + T("btn_apply_pad_map"), Theme.BlueGrad(), "#FF38BDF8", 30, applyPadAct);
            bApplyPad.Margin = new Thickness(0, 0, 8, 6);
            RegisterNavButton("tools:pad_apply", bApplyPad, applyPadAct);
            topRow.Children.Add(bApplyPad);

            Action clearSlotAct = delegate
            {
                if (_padCaptureSlot >= 0 && _padCaptureSlot < 16)
                {
                    _padLayout.PadButtons[_padCaptureSlot] = 0;
                    _padLayout.UseCustomPadButtons = true;
                    _padCaptureSlot = -1;
                    _padLayout.Save();
                    CoreServices.SaveConfig(_cfg, _padLayout);
                    RefreshPadButtonsGrid();
                }
            };
            var bClearSlot = MakeGhostBtn("🗑  " + T("btn_clear_slot") + " (= 0)", 30, clearSlotAct);
            bClearSlot.Margin = new Thickness(0, 0, 8, 6);
            topRow.Children.Add(bClearSlot);

            card.Children.Add(topRow);

            _padCaptureBanner = new TextBlock
            {
                Text = "", Foreground = Theme.AccentPink, FontSize = 11.4, FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 6), Visibility = Visibility.Collapsed, TextWrapping = TextWrapping.Wrap
            };
            card.Children.Add(_padCaptureBanner);

            var slotWrap = new WrapPanel { Margin = new Thickness(0, 2, 0, 8) };
            for (int i = 0; i < GamepadButtons.PadSlotOrder.Length; i++)
            {
                int slotIdx = i;
                string logicalKey = GamepadButtons.PadSlotOrder[i];
                string dispGlyph = FormatPadSlotLabel(logicalKey);

                var sp = new StackPanel { Orientation = Orientation.Horizontal };
                sp.Children.Add(new TextBlock
                {
                    Text = dispGlyph + ": ", Foreground = Theme.TextSec, FontSize = 10.8,
                    FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center
                });
                var valTxt = new TextBlock
                {
                    FontSize = 10.8, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center
                };
                sp.Children.Add(valTxt);

                var pill = new Border
                {
                    Background = Theme.BgInput, BorderBrush = Theme.B("#FF304260"), BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(7), Padding = new Thickness(10, 5, 10, 5),
                    Margin = new Thickness(0, 0, 7, 7), Cursor = Cursors.Hand,
                    Child = sp
                };
                Action startSlotAct = delegate
                {
                    _listeningItem = null;
                    _padCaptureSlot = slotIdx;
                    _prevCaptureRawMask = (_lastPad != null && _lastPad.Connected) ? _lastPad.RawButtonsMask : 0u;
                    RefreshPadButtonsGrid();
                };
                pill.MouseLeftButtonUp += delegate { startSlotAct(); };
                _padSlotBorders[slotIdx] = pill;
                _padSlotTexts[slotIdx] = valTxt;
                RegisterNav("tools:padslot:" + slotIdx, pill, startSlotAct);
                slotWrap.Children.Add(pill);
            }
            card.Children.Add(slotWrap);

            _padEnvPreview = new TextBlock
            {
                FontFamily = new FontFamily("Consolas"), FontSize = 11, Foreground = Theme.AccentCyan, TextWrapping = TextWrapping.Wrap
            };
            card.Children.Add(_padEnvPreview);
            RefreshPadButtonsGrid();

            return MakeCard(card);
        }

        private string DetectPadButtonsPresetKey()
        {
            if (!_padLayout.UseCustomPadButtons) return "vendor";
            string env = _padLayout.FormatPadButtonsEnv();
            if (env == "3,2,4,1,5,6,7,8,9,10,11,12") return "playstation";
            if (env == "2,3,1,4,5,6,7,8,9,10,11,12") return "directinput";
            if (env == "1,2,3,4,5,6,7,8,9,10,11,12") return "nintendo";
            return "custom";
        }

        private string FormatPadSlotLabel(string logicalKey)
        {
            if (logicalKey == "DpadUp") return "D-Up";
            if (logicalKey == "DpadDown") return "D-Down";
            if (logicalKey == "DpadLeft") return "D-Left";
            if (logicalKey == "DpadRight") return "D-Right";
            return _padLayout.GetGlyph(logicalKey, _effectiveGlyphStyle);
        }

        private void RefreshPadButtonsGrid()
        {
            for (int i = 0; i < GamepadButtons.PadSlotOrder.Length; i++)
            {
                int btnNum = (_padLayout.PadButtons != null && i < _padLayout.PadButtons.Length) ? _padLayout.PadButtons[i] : 0;
                TextBlock vt;
                if (_padSlotTexts.TryGetValue(i, out vt))
                {
                    vt.Text = (btnNum > 0) ? ("#" + btnNum.ToString(CultureInfo.InvariantCulture)) : "0";
                    vt.Foreground = (btnNum > 0) ? Theme.AccentCyan : Theme.TextMuted;
                }
                Border bd;
                if (_padSlotBorders.TryGetValue(i, out bd))
                {
                    if (_padCaptureSlot == i)
                    {
                        bd.BorderBrush = Theme.AccentPink;
                        bd.Background = Theme.B("#33F43F5E");
                    }
                    else
                    {
                        bd.BorderBrush = _padLayout.UseCustomPadButtons ? Theme.B("#FF3B4F70") : Theme.BorderCard;
                        bd.Background = Theme.BgInput;
                    }
                }
            }

            if (_padCaptureBanner != null)
            {
                if (_padCaptureSlot >= 0 && _padCaptureSlot < GamepadButtons.PadSlotOrder.Length)
                {
                    string lbl = FormatPadSlotLabel(GamepadButtons.PadSlotOrder[_padCaptureSlot]);
                    _padCaptureBanner.Text = TF("pad_capture_prompt", lbl);
                    _padCaptureBanner.Visibility = Visibility.Visible;
                }
                else
                {
                    _padCaptureBanner.Visibility = Visibility.Collapsed;
                }
            }

            if (_padEnvPreview != null)
            {
                string env = _padLayout.FormatPadButtonsEnv();
                if (_padLayout.UseCustomPadButtons && !string.IsNullOrEmpty(env))
                {
                    _padEnvPreview.Text = TF("pad_env_preview", env);
                    _padEnvPreview.Foreground = Theme.AccentGreen;
                }
                else
                {
                    _padEnvPreview.Text = T("pad_env_auto");
                    _padEnvPreview.Foreground = Theme.TextMuted;
                }
            }
        }

        private string FormatBindingRowLabel(BindingItem item)
        {
            string baseLbl = (_cfg.Language == "en") ? item.LabelEn : item.LabelId;
            if (_effectiveGlyphStyle == "xbox") return baseLbl;
            if (item.Key == "LT" || item.Key == "RT" || item.Key == "LB" || item.Key == "RB" ||
                item.Key == "LS" || item.Key == "RS" || item.Key == "View" || item.Key == "Menu" ||
                item.Key == "A" || item.Key == "B" || item.Key == "X" || item.Key == "Y")
            {
                string g = _padLayout.GetGlyph(item.Key, _effectiveGlyphStyle);
                int paren = baseLbl.IndexOf('(');
                if (paren > 0) return g + " " + baseLbl.Substring(paren);
                return g + " — " + baseLbl;
            }
            return baseLbl;
        }

        private BindingItem FindBindingByKey(string key)
        {
            for (int i = 0; i < _bindings.Count; i++)
            {
                if (string.Equals(_bindings[i].Key, key, StringComparison.OrdinalIgnoreCase))
                    return _bindings[i];
            }
            return null;
        }

        private Button MakeSmallBtn(string txt, string bgHex, Action onClick)
        {
            var b = new Button
            {
                Content = UiIcons.Content(txt), Height = 23, Padding = new Thickness(6, 0, 6, 0), Margin = new Thickness(2, 0, 0, 0),
                Background = Theme.B(bgHex), Foreground = Brushes.White, BorderThickness = new Thickness(0),
                FontSize = 10, FontWeight = FontWeights.SemiBold, Cursor = Cursors.Hand
            };
            b.Template = BuildFlatBtnTemplate("#FF38BDF8", 4);
            b.Click += delegate { onClick(); };
            return b;
        }

        private void StartListening(BindingItem item, bool append)
        {
            _padCaptureSlot = -1;
            RefreshPadButtonsGrid();
            _listeningItem = item;
            _listeningAppend = append;
            if (_controllerCanvas != null) _controllerCanvas.RefreshBindingTexts(_listeningItem);
            if (_listenBanner != null)
            {
                string nm = (_cfg.Language == "en") ? item.LabelEn : item.LabelId;
                _listenBanner.Text = TF("key_listen", nm + (append ? " (+2)" : ""));
                _listenBanner.Foreground = Theme.AccentPink;
            }
        }

        private void FinishListening(string token)
        {
            if (_listeningItem == null) return;
            var it = _listeningItem;
            _listeningItem = null;
            if (!string.IsNullOrEmpty(token))
            {
                if (_listeningAppend && !string.IsNullOrWhiteSpace(it.Value))
                {
                    var parts = it.Value.Split(',').Select(delegate(string s) { return s.Trim(); }).Where(delegate(string s) { return s.Length > 0; }).ToList();
                    if (!parts.Any(delegate(string p) { return string.Equals(p, token, StringComparison.OrdinalIgnoreCase); }))
                        parts.Add(token);
                    it.Value = string.Join(", ", parts.ToArray());
                }
                else
                {
                    it.Value = token;
                }
            }
            RefreshAllBindingTexts();
            if (_listenBanner != null)
            {
                _listenBanner.Text = T("key_ready");
                _listenBanner.Foreground = Theme.AccentCyan;
            }
            if (_pendingUiRebuild && !IsUserBusyInUi())
            {
                _pendingUiRebuild = false;
                SwitchTab(_activeTab);
            }
        }

        private void RefreshAllBindingTexts()
        {
            for (int i = 0; i < _bindings.Count; i++)
            {
                var it = _bindings[i];
                string d = string.IsNullOrEmpty(it.Value) ? "—" : it.Value;
                TextBlock tb;
                if (_rowValTexts.TryGetValue(it.Key, out tb)) tb.Text = d;
            }
            if (_controllerCanvas != null) _controllerCanvas.RefreshBindingTexts(_listeningItem);
            UpdateConflictBanner();
        }

        private void UpdateConflictBanner()
        {
            if (_conflictBanner == null) return;
            var conf = BindingsStore.FindConflicts(_bindings);
            if (conf.Count == 0)
            {
                UiIcons.SetText(_conflictBanner, "✓  " + T("key_noconflict"));
                _conflictBanner.Foreground = Theme.AccentGreen;
            }
            else
            {
                UiIcons.SetText(_conflictBanner, "⚠  " + TF("key_conflict", string.Join("  |  ", conf.Take(4).ToArray())));
                _conflictBanner.Foreground = Theme.AccentAmber;
            }
        }

        private static string MapWpfKey(Key k)
        {
            if (k >= Key.A && k <= Key.Z) return k.ToString();
            if (k >= Key.D0 && k <= Key.D9) return ((char)('0' + (k - Key.D0))).ToString();
            switch (k)
            {
                case Key.LeftShift: case Key.RightShift: return "Shift";
                case Key.LeftCtrl: case Key.RightCtrl: return "Ctrl";
                case Key.LeftAlt: case Key.RightAlt: return "Alt";
                case Key.Space: return "Space";
                case Key.Enter: return "Enter";
                case Key.Tab: return "Tab";
                case Key.Back: return "Backspace";
                case Key.CapsLock: return "Caps";
                case Key.PageUp: return "PgUp";
                case Key.PageDown: return "PgDn";
                case Key.Home: return "Home";
                case Key.End: return "End";
                case Key.Insert: return "Ins";
                case Key.Delete: return "Del";
                case Key.Up: return "Up";
                case Key.Down: return "Down";
                case Key.Left: return "Left";
                case Key.Right: return "Right";
                default:
                    int vk = KeyInterop.VirtualKeyFromKey(k);
                    if (vk > 0 && vk < 255 && vk != 0x70 && vk != 0x1B)
                        return "0x" + vk.ToString("X2");
                    return null;
            }
        }

        private void OnGlobalKeyDown(object sender, KeyEventArgs e)
        {
            if (!IsControlsPageActive()) return;
            Key k = (e.Key == Key.System) ? e.SystemKey : e.Key;

            if (_padCaptureSlot >= 0)
            {
                e.Handled = true;
                if (k == Key.Escape)
                {
                    _padCaptureSlot = -1;
                    RefreshPadButtonsGrid();
                }
                else if (k == Key.Delete || k == Key.Back || k == Key.D0 || k == Key.NumPad0)
                {
                    if (_padCaptureSlot < 16) _padLayout.PadButtons[_padCaptureSlot] = 0;
                    _padLayout.UseCustomPadButtons = true;
                    _padCaptureSlot = -1;
                    _padLayout.Save();
                    CoreServices.SaveConfig(_cfg, _padLayout);
                    RefreshPadButtonsGrid();
                }
                return;
            }

            if (_listeningItem == null) return;
            e.Handled = true;
            if (k == Key.Escape) { FinishListening(null); return; }
            string tok = MapWpfKey(k);
            if (!string.IsNullOrEmpty(tok)) FinishListening(tok);
        }

        private void OnGlobalMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (_listeningItem == null || !IsControlsPageActive()) return;
            string tok = null;
            switch (e.ChangedButton)
            {
                case MouseButton.Left: tok = "Mouse1"; break;
                case MouseButton.Right: tok = "Mouse2"; break;
                case MouseButton.Middle: tok = "Mouse3"; break;
                case MouseButton.XButton1: tok = "Mouse4"; break;
                case MouseButton.XButton2: tok = "Mouse5"; break;
            }
            if (tok != null) { e.Handled = true; FinishListening(tok); }
        }

        private void OnGlobalMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (_listeningItem == null || !IsControlsPageActive()) return;
            e.Handled = true;
            FinishListening(e.Delta > 0 ? "WheelUp" : "WheelDown");
        }

        private bool IsUserBusyInUi()
        {
            if (_listeningItem != null || _padCaptureSlot >= 0 || _layoutEditMode) return true;
            if (Keyboard.FocusedElement is TextBox) return true;
            for (int i = 0; i < _tabCombos.Count; i++)
            {
                if (_tabCombos[i].IsDropDownOpen) return true;
            }
            if (_langCombo != null && _langCombo.IsDropDownOpen) return true;
            if (_sidebarGlyphCombo != null && _sidebarGlyphCombo.IsDropDownOpen) return true;
            return false;
        }

        private void UpdatePadConnectionBanner()
        {
            if (_xinputBanner == null) return;
            if (_lastPad != null && _lastPad.Connected)
            {
                string styleName = _effectiveGlyphStyle == "playstation" ? "PlayStation" : (_effectiveGlyphStyle == "nintendo" ? "Nintendo" : "Xbox");
                UiIcons.SetText(_xinputBanner, "●  " + TF("key_pad_on", _lastPad.DeviceName, _lastPad.Backend, styleName));
                _xinputBanner.Foreground = Theme.AccentGreen;
            }
            else
            {
                _xinputBanner.Text = T("key_pad_off");
                _xinputBanner.Foreground = Theme.TextMuted;
            }
        }

        private void PollAndApplyHotplug(bool forceRebuild)
        {
            GamepadSnapshot snap = GamepadBridge.Poll(_padLayout);
            bool prevConn = (_lastPad != null && _lastPad.Connected);
            bool curConn = (snap != null && snap.Connected);
            string prevName = _lastPad != null ? (_lastPad.DeviceName ?? "") : "";
            string curName = snap != null ? (snap.DeviceName ?? "") : "";
            string prevBackend = _lastPad != null ? (_lastPad.Backend ?? "") : "";
            string curBackend = snap != null ? (snap.Backend ?? "") : "";

            string newUiMode = GamepadBridge.ResolveEffectiveUiMode(_cfg, snap);
            string newGlyph = GamepadBridge.ResolveEffectiveGlyphStyle(_cfg, _padLayout, snap);

            bool stateChanged = (prevConn != curConn) ||
                                (_effectiveUiMode != newUiMode) ||
                                (_effectiveGlyphStyle != newGlyph) ||
                                !string.Equals(prevName, curName, StringComparison.Ordinal) ||
                                !string.Equals(prevBackend, curBackend, StringComparison.Ordinal);

            _lastPad = snap;
            _effectiveUiMode = newUiMode;
            _effectiveGlyphStyle = newGlyph;

            if (stateChanged || forceRebuild)
            {
                UpdateInputShellChrome();
                UpdatePadConnectionBanner();
                if (!curConn) ResetNavHoldState();

                if (forceRebuild || prevConn != curConn || _effectiveUiMode != newUiMode || stateChanged)
                {
                    if (IsUserBusyInUi())
                        _pendingUiRebuild = true;
                    else
                    {
                        _pendingUiRebuild = false;
                        SwitchTab(_activeTab);
                    }
                }
            }
            else if (_pendingUiRebuild && !IsUserBusyInUi())
            {
                _pendingUiRebuild = false;
                SwitchTab(_activeTab);
            }
        }

        private void OnPadTick(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(_shotDir)) return;   // screenshot runs never act on a pad (a held button once started the game)
            PollAndApplyHotplug(false);
            GamepadSnapshot snap = _lastPad;

            if (WindowState == WindowState.Minimized)
            {
                SyncNavHoldState(snap);
                return;
            }

            // 1. Live ~60 Hz controller diagram animation on Controls sub-tab
            if (IsControlsPageActive() && _controllerCanvas != null)
            {
                _controllerCanvas.UpdateTick(snap, _listeningItem, _rowBorders);
            }

            // 2. Physical button capture for GARUDA_PAD_BUTTONS
            if (_padCaptureSlot >= 0 && IsControlsPageActive() && snap != null && snap.Connected)
            {
                uint newlyPressed = snap.RawButtonsMask & ~_prevCaptureRawMask;
                _prevCaptureRawMask = snap.RawButtonsMask;
                if (newlyPressed != 0)
                {
                    int firstBtn = 0;
                    for (int b = 0; b < 32; b++)
                    {
                        if ((newlyPressed & (1u << b)) != 0) { firstBtn = b + 1; break; }
                    }
                    if (firstBtn > 0 && _padCaptureSlot < 16)
                    {
                        _padLayout.PadButtons[_padCaptureSlot] = firstBtn;
                        _padLayout.UseCustomPadButtons = true;
                        _padCaptureSlot = -1;
                        _padLayout.Save();
                        CoreServices.SaveConfig(_cfg, _padLayout);
                        RefreshPadButtonsGrid();
                        SetStatus(T("msg_saved"), Theme.AccentGreen);
                    }
                }
                SyncNavHoldState(snap);
                return;
            }

            // 3. Real Joystick UI Navigation
            ProcessJoystickNavigation(snap);
        }

        private void ResetNavHoldState()
        {
            _prevNavButtons = 0;
            _prevNavDir = 0;
            _navRepeatAt = DateTime.MaxValue;
        }

        private void SyncNavHoldState(GamepadSnapshot snap)
        {
            _prevNavButtons = (snap != null && snap.Connected) ? snap.Buttons : (ushort)0;
            _prevNavDir = 0;
            _navRepeatAt = DateTime.MaxValue;
        }

        private void ProcessJoystickNavigation(GamepadSnapshot snap)
        {
            if (snap == null || !snap.Connected)
            {
                ResetNavHoldState();
                return;
            }

            if (!IsActive || _listeningItem != null || _padCaptureSlot >= 0 || _layoutEditMode)
            {
                SyncNavHoldState(snap);
                return;
            }

            ushort btns = snap.Buttons;
            ushort edge = (ushort)(btns & ~_prevNavButtons);
            _prevNavButtons = btns;

            // Handle open ComboBox dropdown cleanly without input leaks
            if (_openCombo != null && _openCombo.IsDropDownOpen)
            {
                int dir = ReadNavDir(snap, btns);
                bool fireDir = CheckDirRepeat(dir);
                if (fireDir && dir == 1 && _openCombo.SelectedIndex > 0)
                    _openCombo.SelectedIndex = _openCombo.SelectedIndex - 1;
                else if (fireDir && dir == 2 && _openCombo.SelectedIndex + 1 < _openCombo.Items.Count)
                    _openCombo.SelectedIndex = _openCombo.SelectedIndex + 1;
                else if ((edge & (GamepadButtons.A | GamepadButtons.B)) != 0)
                {
                    _openCombo.IsDropDownOpen = false;
                    _openCombo = null;
                }
                return;
            }

            // Tab cycling with LB / RB
            if ((edge & GamepadButtons.LB) != 0)
            {
                int idx = Array.IndexOf(TabOrder, _activeTab);
                int prev = (idx <= 0) ? (TabOrder.Length - 1) : (idx - 1);
                SwitchTab(TabOrder[prev]);
                return;
            }
            if ((edge & GamepadButtons.RB) != 0)
            {
                int idx = Array.IndexOf(TabOrder, _activeTab);
                int next = (idx < 0 || idx + 1 >= TabOrder.Length) ? 0 : (idx + 1);
                SwitchTab(TabOrder[next]);
                return;
            }

            // Trigger scrolling (LT / RT)
            if (_activeScroll != null)
            {
                if (snap.LeftTrigger > 0.25)
                    _activeScroll.ScrollToVerticalOffset(Math.Max(0.0, _activeScroll.VerticalOffset - 18.0 * snap.LeftTrigger));
                if (snap.RightTrigger > 0.25)
                    _activeScroll.ScrollToVerticalOffset(_activeScroll.VerticalOffset + 18.0 * snap.RightTrigger);
            }

            // Directional navigation (D-Pad / Left Stick)
            int curDir = ReadNavDir(snap, btns);
            if (CheckDirRepeat(curDir))
            {
                MoveNavFocus(curDir);
            }

            // Action shortcuts
            if ((edge & GamepadButtons.A) != 0)
            {
                if (_navIndex >= 0 && _navIndex < _navTargets.Count)
                {
                    var tgt = _navTargets[_navIndex];
                    if (tgt.Activate != null) tgt.Activate();
                }
            }
            else if ((edge & GamepadButtons.B) != 0)
            {
                _navIndex = -1;
                ClearNavFocusVisual();
            }
            else if ((edge & GamepadButtons.Y) != 0)
            {
                DoLaunchOrStop();
            }
            else if ((edge & GamepadButtons.X) != 0)
            {
                CoreServices.SaveConfig(_cfg, _padLayout);
                _padLayout.Save();
                SetStatus(T("msg_saved"), Theme.AccentGreen);
            }
        }

        private static int ReadNavDir(GamepadSnapshot snap, ushort btns)
        {
            if ((btns & GamepadButtons.DpadUp) != 0 || snap.LeftY > 0.55) return 1;
            if ((btns & GamepadButtons.DpadDown) != 0 || snap.LeftY < -0.55) return 2;
            if ((btns & GamepadButtons.DpadLeft) != 0 || snap.LeftX < -0.55) return 3;
            if ((btns & GamepadButtons.DpadRight) != 0 || snap.LeftX > 0.55) return 4;
            return 0;
        }

        private bool CheckDirRepeat(int dir)
        {
            if (dir == 0)
            {
                _prevNavDir = 0;
                _navRepeatAt = DateTime.MaxValue;
                return false;
            }
            DateTime now = DateTime.UtcNow;
            if (dir != _prevNavDir)
            {
                _prevNavDir = dir;
                _navRepeatAt = now.AddMilliseconds(360);
                return true;
            }
            if (now >= _navRepeatAt)
            {
                _navRepeatAt = now.AddMilliseconds(140);
                return true;
            }
            return false;
        }

        private void MoveNavFocus(int dir)
        {
            if (_navTargets.Count == 0) return;
            if (_navIndex < 0 || _navIndex >= _navTargets.Count)
            {
                _navIndex = 0;
                ApplyNavFocusVisual();
                return;
            }

            FrameworkElement curEl = _navTargets[_navIndex].Element;
            Point curPt = new Point(0, 0);
            try
            {
                curPt = curEl.TranslatePoint(new Point(curEl.ActualWidth * 0.5, curEl.ActualHeight * 0.5), _pageHost);
            }
            catch { }

            int bestIdx = -1;
            double bestScore = double.MaxValue;

            for (int i = 0; i < _navTargets.Count; i++)
            {
                if (i == _navIndex) continue;
                FrameworkElement candEl = _navTargets[i].Element;
                if (candEl == null || !candEl.IsVisible) continue;
                Point candPt;
                try
                {
                    candPt = candEl.TranslatePoint(new Point(candEl.ActualWidth * 0.5, candEl.ActualHeight * 0.5), _pageHost);
                }
                catch { continue; }

                double dx = candPt.X - curPt.X;
                double dy = candPt.Y - curPt.Y;
                bool valid = false;
                double score = 0;
                if (dir == 1 && dy < -8) { valid = true; score = -dy + Math.Abs(dx) * 1.4; }
                else if (dir == 2 && dy > 8) { valid = true; score = dy + Math.Abs(dx) * 1.4; }
                else if (dir == 3 && dx < -8) { valid = true; score = -dx + Math.Abs(dy) * 2.2; }
                else if (dir == 4 && dx > 8) { valid = true; score = dx + Math.Abs(dy) * 2.2; }

                if (valid && score < bestScore)
                {
                    bestScore = score;
                    bestIdx = i;
                }
            }

            if (bestIdx < 0)
            {
                if (dir == 1 || dir == 3)
                    bestIdx = (_navIndex - 1 + _navTargets.Count) % _navTargets.Count;
                else
                    bestIdx = (_navIndex + 1) % _navTargets.Count;
            }

            _navIndex = bestIdx;
            ApplyNavFocusVisual();
        }

        private void CaptureScreenshotsAndExit()
        {
            try
            {
                Directory.CreateDirectory(_shotDir);
                string[] tabs = new[]
                {
                    "home",
                    "settings_graphics",
                    "settings_upscaling",
                    "settings_controls",
                    "settings_paths",
                    "settings_advanced",
                    "mods",
                    "runtimes",
                    "console",
                    "diagnostics_perf_center",
                    "diagnostics_health",
                    "diagnostics_cache",
                    "diagnostics_vram",
                    "diagnostics_gfx_diag",
                    "saves",
                    "autotune",
                    "tools",
                    "appearance"
                };
                for (int i = 0; i < tabs.Length; i++)
                {
                    string tb = tabs[i];
                    if (tb.StartsWith("settings_", StringComparison.Ordinal))
                    {
                        _settingsSubTab = tb.Substring("settings_".Length);
                        SwitchTab("settings");
                    }
                    else if (tb.StartsWith("diagnostics_", StringComparison.Ordinal))
                    {
                        _diagSubTab = tb.Substring("diagnostics_".Length);
                        SwitchTab("diagnostics");
                    }
                    else
                    {
                        SwitchTab(tb);
                    }
                    UpdateLayout();
                    Dispatcher.Invoke(DispatcherPriority.Render, new Action(delegate { }));
                    int w = (int)Math.Round(ActualWidth);
                    int h = (int)Math.Round(ActualHeight);
                    if (w < 100 || h < 100) { w = 1260; h = 800; }
                    var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
                    rtb.Render(this);
                    var enc = new PngBitmapEncoder();
                    enc.Frames.Add(BitmapFrame.Create(rtb));
                    string outF = System.IO.Path.Combine(_shotDir, "launcher_" + _cfg.Language + "_" + ThemePalette.Current + "_" + tb + ".png");
                    using (var fs = File.Create(outF)) enc.Save(fs);
                }
            }
            catch (Exception ex)
            {
                try { File.WriteAllText(System.IO.Path.Combine(_shotDir, "shot_err.txt"), ex.ToString()); } catch { }
            }
            Close();
        }
    }
}
