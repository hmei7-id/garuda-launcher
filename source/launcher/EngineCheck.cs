// Garuda Launcher: engine logs kept per play, and a quick engine check (2026.12.19.8).
//
// Engine logs: every launch writes the engine's log (LARP_LOG_FILE) to %GarudaAppData%\engine-logs\engine-<time>.log;
// the three newest are kept. They are what a later bug audit reads (crashes, hitches, untranslated text, the fixes'
// states), since a normal play had no log at all before.
//
// Engine check (--engine-check, and the "Cek Engine" button): starts the configured engine for up to 80 s with the
// launcher's own environment (the real shader cache, so nothing is compiled anew), a private copy of settings.ini as
// its data folder (the save is never opened), the window minimised and its audio session muted (unmuted again before
// it stops). It reads the engine's log and reports whether the rain fix, the weather fix, the parachute guard, the
// owned add-ons and the Indonesian dictionaries came up, and any panic or error line.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace GarudaLauncher
{
    public static class EngineLogs
    {
        public const int Keep = 3;

        public static string Dir { get { return Path.Combine(Paths.GarudaAppData, "engine-logs"); } }

        /// <summary>A new log path for this launch; older logs pruned so that with it at most Keep remain.</summary>
        public static string NextPath()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                var old = new DirectoryInfo(Dir).GetFiles("engine-*.log").OrderByDescending(f => f.LastWriteTimeUtc).ToList();
                for (int i = Keep - 1; i < old.Count; i++)
                {
                    try { old[i].Delete(); } catch { }
                }
                return Path.Combine(Dir, "engine-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".log");
            }
            catch { return null; }
        }

        public static string Newest()
        {
            try
            {
                if (!Directory.Exists(Dir)) return null;
                var f = new DirectoryInfo(Dir).GetFiles("engine-*.log").OrderByDescending(x => x.LastWriteTimeUtc).FirstOrDefault();
                return f != null ? f.FullName : null;
            }
            catch { return null; }
        }
    }

    public sealed class EngineCheckResult
    {
        public bool Started;
        public string Error = "";
        public string Engine = "";
        public string Version = "";
        public string CacheDir = "";
        public bool CacheOk;
        public string Rain = "not seen";
        public string Weather = "not seen";
        public string Parachute = "not seen";
        public string Owned = "not seen";
        public int Dictionaries;
        public int Reloads;
        public List<string> Problems = new List<string>();
        public bool StrayCache;
        public int Seconds;
        public string LogPath = "";

        public bool AllGood
        {
            get
            {
                return Started && CacheOk && !StrayCache && Problems.Count == 0 && Rain.StartsWith("on") && Weather.StartsWith("on")
                    && Parachute.StartsWith("on");
            }
        }

        public IEnumerable<string> Lines()
        {
            yield return "ENGINE_CHECK engine=" + Engine + " version=" + Version + " seconds=" + Seconds;
            if (!Started) { yield return "ENGINE_CHECK_ERROR=" + Error; yield break; }
            yield return "CACHE_DIR=" + CacheDir + (CacheOk ? " (ok)" : " (WRONG)");
            yield return "RAIN_FIX=" + Rain;
            yield return "WEATHER_FIX=" + Weather;
            yield return "PARACHUTE_GUARD=" + Parachute;
            yield return "OWNED=" + Owned;
            yield return "DICTIONARIES=" + Dictionaries;
            if (Reloads > 0) yield return "DICTIONARY_RELOADS=" + Reloads;
            yield return "STRAY_CACHE=" + (StrayCache ? "YES" : "no");
            yield return "PROBLEMS=" + Problems.Count;
            foreach (var p in Problems.Take(10)) yield return "  " + p;
            yield return "LOG=" + LogPath;
            yield return "RESULT=" + (AllGood ? "OK" : "CHECK");
        }
    }

    public static class EngineCheck
    {
        const int TimeoutSec = 80;

        public static EngineCheckResult Run(LauncherConfig cfg, Action<string> progress)
        {
            var r = new EngineCheckResult();
            r.Engine = cfg.RunnerPath ?? "";
            Action<string> say = delegate(string s) { if (progress != null) try { progress(s); } catch { } };
            string sandbox = null;
            Process p = null;
            int pid = 0;
            var t0 = DateTime.UtcNow;
            try
            {
                if (string.IsNullOrEmpty(cfg.RunnerPath) || !File.Exists(cfg.RunnerPath)) { r.Error = "engine not found"; return r; }
                if (Process.GetProcessesByName("garuda").Length > 0 || Process.GetProcessesByName("vodka").Length > 0)
                {
                    r.Error = "the game is running: close it first";
                    return r;
                }
                try { r.Version = FileVersionInfo.GetVersionInfo(cfg.RunnerPath).ProductVersion ?? ""; } catch { }
                string stray = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "larp");
                bool strayBefore = Directory.Exists(stray);

                string wf = AmerBackend.EnsureWeatherMod(cfg);   // same mods folder as a real launch
                if (wf != null) r.Problems.Add(wf);
                var st = CoreServices.ProbeSystem(cfg.RunnerPath);
                var env = AmerBackend.BuildEnv(cfg, st, false);
                string cache;
                if (!env.TryGetValue("LARP_CACHE_DIR", out cache) || string.IsNullOrEmpty(cache)) { r.Error = "no LARP_CACHE_DIR"; return r; }
                r.CacheDir = cache;
                r.CacheOk = Directory.Exists(Path.Combine(cache, "shaders"));
                if (!r.CacheOk) { r.Error = "the shader cache is not at " + cache + ": refusing (a check would compile every shader)"; return r; }

                // A private data folder: only settings.ini, never the save
                sandbox = Path.Combine(Path.GetTempPath(), "garuda-engine-check-" + Guid.NewGuid().ToString("N").Substring(0, 8));
                string profile = Path.Combine(sandbox, "7952987A");
                Directory.CreateDirectory(profile);
                try { if (File.Exists(Paths.TitleSettingsFile)) File.Copy(Paths.TitleSettingsFile, Path.Combine(profile, "settings.ini")); } catch { }
                env["LARP_DATA_DIR"] = sandbox;
                r.LogPath = Path.Combine(sandbox, "engine-check.log");
                env["LARP_LOG_FILE"] = r.LogPath;
                env.Remove("LARP_TEXT_DUMP");
                string ownedSent;
                env.TryGetValue("LARP_OWNED", out ownedSent);

                var psi = new ProcessStartInfo(cfg.RunnerPath, CoreServices.BuildArgsString(cfg))
                {
                    UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                    WorkingDirectory = Path.GetDirectoryName(cfg.RunnerPath)
                };
                psi.EnvironmentVariables.Remove("__COMPAT_LAYER");
                foreach (var kv in env) psi.EnvironmentVariables[kv.Key] = kv.Value;
                // GARUDA_ENGINE_CHECK_VISIBLE=1: the window stays as the engine opens it (live test runs to watch);
                // the audio session is muted either way.
                bool visible = Environment.GetEnvironmentVariable("GARUDA_ENGINE_CHECK_VISIBLE") == "1";
                say(visible ? "starting the engine (window visible, muted)" : "starting the engine (minimised, muted)");
                p = new Process { StartInfo = psi };
                p.OutputDataReceived += delegate { };
                p.ErrorDataReceived += delegate { };
                p.Start();
                pid = p.Id;
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                r.Started = true;

                bool done = false;
                while (!done && !p.HasExited && (DateTime.UtcNow - t0).TotalSeconds < TimeoutSec)
                {
                    Thread.Sleep(500);
                    if (!visible) Window.MinimiseAll(pid);
                    AudioMute.Set(pid, true);
                    Parse(ReadShared(r.LogPath), r);
                    done = r.Rain != "not seen" && r.Weather != "not seen" && r.Parachute != "not seen"
                        && (r.Dictionaries > 0 || (DateTime.UtcNow - t0).TotalSeconds > 60);
                }
                // GARUDA_ENGINE_CHECK_HOLD=<s>: keep the engine (minimised, muted) that much longer, to see a
                // dictionary reload or a late warning; the check's own markers are already in.
                int hold;
                if (int.TryParse(Environment.GetEnvironmentVariable("GARUDA_ENGINE_CHECK_HOLD") ?? "", out hold) && hold > 0)
                {
                    var until = DateTime.UtcNow.AddSeconds(Math.Min(hold, visible ? 900 : 120));
                    while (!p.HasExited && DateTime.UtcNow < until)
                    {
                        Thread.Sleep(500);
                        if (!visible) Window.MinimiseAll(pid);
                        AudioMute.Set(pid, true);
                    }
                }
                if (p.HasExited) r.Problems.Add("the engine exited by itself (code " + SafeExit(p) + ")");
                Parse(ReadShared(r.LogPath), r);
                if (r.Owned == "not seen")
                    r.Owned = string.IsNullOrEmpty(ownedSent) ? "off (no DLC toggle)" : "sent " + ownedSent + " (the store answers once a save loads)";
                r.StrayCache = !strayBefore && Directory.Exists(stray);
            }
            catch (Exception ex) { r.Error = ex.Message; }
            finally
            {
                if (pid != 0) AudioMute.Set(pid, false);   // Windows keeps a session's mute per program: never leave it muted
                try { if (p != null && !p.HasExited) { p.Kill(); p.WaitForExit(10000); } } catch { }
                r.Seconds = (int)(DateTime.UtcNow - t0).TotalSeconds;
                if (sandbox != null)
                {
                    try
                    {
                        string keep = Path.Combine(EngineLogs.Dir, "engine-check-last.log");
                        Directory.CreateDirectory(EngineLogs.Dir);
                        if (File.Exists(r.LogPath)) { File.Copy(r.LogPath, keep, true); r.LogPath = keep; }
                    }
                    catch { }
                    for (int i = 0; i < 10; i++)
                    {
                        try { Directory.Delete(sandbox, true); break; } catch { Thread.Sleep(500); }
                    }
                }
            }
            return r;
        }

        static string SafeExit(Process p) { try { return "0x" + p.ExitCode.ToString("X8"); } catch { return "?"; } }

        static string ReadShared(string path)
        {
            try
            {
                if (!File.Exists(path)) return "";
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var sr = new StreamReader(fs, Encoding.UTF8)) return sr.ReadToEnd();
            }
            catch { return ""; }
        }

        static void Parse(string log, EngineCheckResult r)
        {
            if (string.IsNullOrEmpty(log)) return;
            r.Dictionaries = 0; r.Reloads = 0;
            var problems = new List<string>();
            foreach (var raw in log.Split('\n'))
            {
                string l = raw.TrimEnd('\r');
                if (l.Contains("rain fix: live toggle available"))
                    r.Rain = l.Contains("enabled=true") ? "on" : "off (launcher toggle or F10)";
                else if (l.Contains("rain fix:") && l.Contains("unavailable")) r.Rain = "unavailable for this game build";
                if (l.Contains("weather: dynamic weather & season fixes installed"))
                {
                    int a = l.IndexOf('('), b = l.IndexOf(" hooks", StringComparison.Ordinal);
                    string n = a >= 0 && b > a ? l.Substring(a + 1, b - a - 1) : "?";
                    r.Weather = n == "11/11" ? "on (11/11 hooks)" : "PARTIAL (" + n + ")";
                }
                else if (l.Contains("weather: not installed")) r.Weather = "off";
                else if (l.Contains("vodka::weather") && l.Contains("is left out")) r.Weather = "LEFT OUT (another hook patched the code first)";
                if (l.Contains("mod loaded") && l.Contains("garuda_weather_fix"))
                    problems.Add("the old garuda_weather_fix.dll is in the mods folder: it blocks the built-in rain and weather fixes");
                if (l.Contains("parachute mission guard enabled")) r.Parachute = "on";
                else if (l.Contains("parachute mission guard unavailable")) r.Parachute = "unavailable for this game build";
                if (l.Contains("store: add-ons the user owns")) { int o = l.IndexOf("owned=", StringComparison.Ordinal); r.Owned = o >= 0 ? l.Substring(o + 6) : "?"; }
                if (l.Contains("localize: loaded external id-ID dictionary")) r.Dictionaries++;
                if (l.Contains("localize: reloaded the id-ID dictionary"))
                {
                    r.Reloads++;
                    // a reload logs each file again: count the files once
                    int f = l.IndexOf("files=", StringComparison.Ordinal), n = 0;
                    if (f >= 0) { int e = f + 6; while (e < l.Length && char.IsDigit(l[e])) e++; int.TryParse(l.Substring(f + 6, e - f - 6), out n); }
                    r.Dictionaries = Math.Max(0, r.Dictionaries - n);
                }
                if (l.Contains(" ERROR ") || l.Contains("panicked") || l.Contains("unhandled exception") || l.Contains("device removed"))
                    problems.Add(l.Length > 200 ? l.Substring(0, 200) : l);
            }
            // without LARP_PARACHUTE_GUARD the engine says nothing: the env decides
            r.Problems.RemoveAll(x => !x.StartsWith("the engine exited", StringComparison.Ordinal));
            r.Problems.AddRange(problems);
        }

        // ---- the window: minimised while the check runs ----
        static class Window
        {
            delegate bool EnumProc(IntPtr h, IntPtr l);
            [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr l);
            [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
            [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
            [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
            [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
            const int SW_SHOWMINNOACTIVE = 7;

            public static void MinimiseAll(int pid)
            {
                try
                {
                    EnumWindows(delegate(IntPtr h, IntPtr l)
                    {
                        uint wp;
                        GetWindowThreadProcessId(h, out wp);
                        if (wp == (uint)pid && IsWindowVisible(h) && !IsIconic(h)) ShowWindow(h, SW_SHOWMINNOACTIVE);
                        return true;
                    }, IntPtr.Zero);
                }
                catch { }
            }
        }

        // ---- the audio session of one process: muted while the check runs (IAudioSessionManager2) ----
        static class AudioMute
        {
            [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumeratorCo { }

            [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            interface IMMDeviceEnumerator
            {
                int EnumAudioEndpoints(int dataFlow, int mask, out IntPtr devices);
                [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
            }

            [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            interface IMMDevice
            {
                [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
            }

            [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            interface IAudioSessionManager2
            {
                int GetAudioSessionControl(IntPtr guid, int flags, out IntPtr ctl);
                int GetSimpleAudioVolume(IntPtr guid, int flags, out IntPtr vol);
                [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator e);
            }

            [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            interface IAudioSessionEnumerator
            {
                [PreserveSig] int GetCount(out int n);
                [PreserveSig] int GetSession(int i, out IAudioSessionControl2 s);
            }

            [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            interface IAudioSessionControl2
            {
                // IAudioSessionControl
                int GetState(out int s);
                int GetDisplayName(out IntPtr n);
                int SetDisplayName(IntPtr n, IntPtr ctx);
                int GetIconPath(out IntPtr p);
                int SetIconPath(IntPtr p, IntPtr ctx);
                int GetGroupingParam(out Guid g);
                int SetGroupingParam(ref Guid g, IntPtr ctx);
                int RegisterAudioSessionNotification(IntPtr n);
                int UnregisterAudioSessionNotification(IntPtr n);
                // IAudioSessionControl2
                int GetSessionIdentifier(out IntPtr id);
                int GetSessionInstanceIdentifier(out IntPtr id);
                [PreserveSig] int GetProcessId(out uint pid);
            }

            [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            interface ISimpleAudioVolume
            {
                int SetMasterVolume(float v, ref Guid ctx);
                int GetMasterVolume(out float v);
                [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid ctx);
                int GetMute(out bool mute);
            }

            public static void Set(int pid, bool mute)
            {
                try
                {
                    var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCo();
                    IMMDevice dev;
                    if (en.GetDefaultAudioEndpoint(0, 1, out dev) != 0 || dev == null) return;
                    Guid iid = typeof(IAudioSessionManager2).GUID;
                    object o;
                    if (dev.Activate(ref iid, 23, IntPtr.Zero, out o) != 0 || o == null) return;
                    var mgr = (IAudioSessionManager2)o;
                    IAudioSessionEnumerator se;
                    if (mgr.GetSessionEnumerator(out se) != 0 || se == null) return;
                    int n;
                    se.GetCount(out n);
                    for (int i = 0; i < n; i++)
                    {
                        IAudioSessionControl2 s;
                        if (se.GetSession(i, out s) != 0 || s == null) continue;
                        uint sp;
                        if (s.GetProcessId(out sp) == 0 && sp == (uint)pid)
                        {
                            var vol = s as ISimpleAudioVolume;
                            if (vol != null) { Guid ctx = Guid.Empty; vol.SetMute(mute, ref ctx); }
                        }
                    }
                }
                catch { }
            }
        }
    }
}
