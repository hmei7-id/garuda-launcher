using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace GarudaLauncher
{
    public sealed class LauncherConfig
    {
#if GARUDA_RELEASE
        public const string DefaultLanguage = "en";
#else
        public const string DefaultLanguage = "id";
#endif
        public const string DefaultSubtitleLanguage = "en"; // Indonesian translation is opt-in.
        public string Language = DefaultLanguage;          // "id" | "en"
        public string Console = "series-s";      // "series-s" | "series-x"
        public string ResMode = "ss_1080_nat";   // Full resolution/scale selector (no 720p blocker)
        public string Upscaler = "auto";         // "auto" | "dlss" | "fsr" | "xess"
        public string DlssMode = "off";          // "off" | "dlaa" | "quality" | "balanced" | "performance" | "ultraperformance"
        public string DlssPreset = "auto";       // "" (Default) | "auto" | "e" | "f" | "j" | "k" | "l" | "m"
        public string DlssInt8 = "off";          // "off" | "auto-precision" | "auto-performance" | "m-int8" | "m-perf" | "l-int8" | "l-perf"
        public string FgMode = "0";              // "0" | "2" | "3" | "4" | "5" | "6"
        public string FgType = "auto";           // "auto" | "fsr" | "dlss" | "xess" | "fsr4"
        public bool MfgUnlocker = false;         // GARUDA_MFG_UNLOCKER
        public bool FgHudless = true;            // GARUDA_FRAMEGEN_HUDLESS
        public bool SyncPresentFg = false;       // legacy synchronous present (GARUDA_PRESENT_QUEUE=0); false = PQ=1 + ASYNC_WORKLOADS=1
        public string FpsCap = "30";             // "20" | "30" | "40" | "60" | "120" | "1000"
        public string DisplayMode = "windowed";  // "windowed" | "borderless"
        public string GameRefresh = "auto";      // "auto" (follow desktop) | "120" | "60": display refresh only while the game runs
        public bool AllowTearing = true;         // false -> GARUDA_NO_TEARING=1 + GARUDA_TEARING=0
        public bool Vsync = false;               // true -> GARUDA_VSYNC=1
        public string FpsOverlayMode = "3";      // "1"=FPS only, "2"=FPS+FG, "3"=Hidden, "4"=FG only (F10 cycles)
        public bool ShowPanel = false;           // GARUDA_PANEL (F3)
        public bool AutoMinimizeOnPlay = true;

        // Visual & lighting controls (default "auto" = Engine Default)
        public string Ambient = "auto";              // "auto" | "0.8" | "1" | "0.5" | ""
        public string AmbientAir = "auto";           // "auto" | "1" | "1.5" | "2" | ""
        public string ShadowLift = "auto";           // "auto" | "0" | "0.06" | "0.12" | "0.18" | "0.24" | "0.3"
        public string WaterLightMode = "auto";       // "auto" | "1" | "0"
        public string AmbientSpecularMode = "auto";  // "auto" | "0" | "1"
        public string EarlyDepthMode = "auto";       // "auto" | "1" | "0"
        public bool ProbeNeutral = false;            // false (Engine Default) | true ("0.3")
        public string LeaveOutMode = "none";         // "none" (Engine Default) | "default" | "facefix"

        // Input toggles
        public string ControlsMode = "auto";     // "auto" | "gamepad" | "keyboard" | "dualsense"
        public bool MnkEnabled = true;
        public bool MouseCapture = true;
        public bool MouseInvertY = false;
        public bool ImeEnglish = true;

        // Performance & Streaming ("auto" = Engine Default, "custom" = Custom Override)
        public string PerfMode = "auto";             // "auto" | "custom"
        public string TextureRoomPct = "auto";       // "auto" | "75" | "80" | "85" | "86" | "90" | "92"
        public string CardWindowsMb = "auto";        // "auto" | "512" | "768" | "1024" | "1400"
        public string TextureSoftMb = "auto";        // "auto" | "2100" | "2450" | "2600" | "2800"
        public string PageBuffers = "auto";          // "auto" | "3" | "4"
        public string DstoragePriority = "auto";     // "auto" | "-1" | "0" | "1"
        public string FastCores = "auto";            // "auto" | "0" | "1" | "2" | "3"
        public string ThinListsMode = "auto";        // "auto" | "1" | "0"
        public string SoftViewsMode = "auto";        // "auto" | "1" | "0"
        public string WaitResidentMode = "auto";     // "auto" | "1" | "textures" | "0"
        public string IndirectMergeMode = "auto";    // "auto" | "1" | "0"
        public string CardStepsMode = "auto";        // "auto" | "2" | "1" | "0"
        public string TexNoWaitMode = "auto";        // "auto" | "1" | "0"
        public string TexCatchupMode = "auto";       // "auto" | "1" | "0"
        public string NarrowBarriersMode = "auto";   // "auto" | "place" | ""
        public string SubrenderWorkers = "auto";     // "auto" | "5" | "6" | "7" | "8" (GARUDA_RECORD_THREADS)
        public bool HighPriority = false;

        // Paths & Runner
        public string GameDir = "";
        public string RunnerPath = "";
        public string AdapterName = "";              // "" = Auto (Primary / Highest VRAM GPU)
        public bool WeatherFix = true;               // GARUDA_WEATHER_FIX: dynamic weather & season fixes (default on since 2026.12.19.7)
        public bool ParachuteGuard = true;           // LARP_PARACHUTE_GUARD=1: recovers the 1.0.2.1 parachute-stage crash (Garuda 2.x engine; runtime-only)
        public string RainStrength = "clear";        // LARP_RAIN_MIN: game (0) / clear (0.6) / heavy (1.0) while it rains
        public bool RainFix = true;                  // LARP_RAIN_FIX=1: falling rain in free roam (Garuda 2.x engine; runtime-only)
        // Ported from Whiskey v0.7.0 (engine 2.3.0+, all runtime-only: no pipeline manifest or shader cache change)
        public bool SyncAfterGuard = false;          // LARP_SYNC_AFTER_GUARD=1: texture flicker guard (wider write->read barrier sync)
        public bool FgFenceCap = false;              // LARP_FG_FENCE_CAP=1: DLSS-G/FSR FG keeps at most 2 frames in flight
        public bool SdlDirectInput = false;          // LARP_SDL_DIRECTINPUT=1: old DirectInput pads (engine skips DirectInput otherwise)
        public string OverlayTheme = "";             // LARP_OVERLAY_THEME preset: "" (Ember) | whiskey | obsidian | zinc | ink | paper | chalk
        // Launcher look (Whiskey UI port)
        public string LauncherPalette = "garuda";    // "garuda" (Merah Garuda, liquid glass) | "barrel" (Whiskey Aged Barrel) | "classic" (Garuda Klasik) | "parchment" (light)
        public bool LauncherSplash = true;           // start splash with hardware scan
        // AMER engine knobs (Settings -> Advanced when the runner is AMER)
        public string AmerTextureDetail = "full";    // LARP_TEXTURE_DETAIL: "full" | "1" | "2"
        public string Prompts = "playstation";       // in-game button icons: playstation | xbox | auto | keys (GARUDA_PROMPTS -> LARP_PROMPTS)
        public string SubtitleLang = DefaultSubtitleLanguage; // "en" | "id": subtitles & game text (GARUDA_SUBTITLE_LANG)
        public bool DlssRr = false;                  // DLSS Ray Reconstruction (engine "Kualitas Visual" only; needs nvngx_dlssd.dll)
        // Ported from VODKA v0.8.0 (launcher only, no engine change):
        public bool Ps5Pro = false;                  // GARUDA_PS5PRO: console profile "PS5 Pro" = Series X + 47 title detail overrides ([untested] of settings.ini)
        public bool OwnUltimateEdition = false;      // GARUDA_OWNED_ULTIMATE: LARP_OWNED 9PN4LLBR8RCH (Ultimate Edition Upgrade the user owns)
        public bool OwnViceCityPack = false;         // GARUDA_OWNED_VICECITY: LARP_OWNED 9PLVSSH8849X (Vice City Pack the user owns)
        public string AmerPipelineMode = "drawn";    // "drawn" (keep pipelines drawn before) | "all" (every pipeline made at load: LARP_KEEP_GRAPHICS_PIPELINES + LARP_QUAD_PREWARM)
        public bool SaveLog = false;
        public string ExtraOverrides = "";

        // Mods (R1) & Engine/Cache choices
        public bool ModsDisabled = false;            // GARUDA_NO_MODS=1 when true
        public string CustomModsDir = "";            // GARUDA_MODS_DIR
        public string EngineChoice = "garuda";       // GARUDA_ENGINE_CHOICE: "garuda" | "larp"
        public string LarpRunnerPath = "";           // GARUDA_LARP_RUNNER: path to larp-more-better larp.exe
        public string CustomCacheDir = "";           // GARUDA_CACHE_DIR (optional SSD cache folder for Garuda)
        public string LarpCustomCacheDir = "";       // GARUDA_LARP_CACHE_DIR (optional SSD cache folder for LARP)
        public string MusicApp = "all";              // GARUDA_MUSIC_APP: "all" | "spotify" | "apple" | "ytmusic" | "off"
        public string MusicRadio = "ytmusic";        // GARUDA_MUSIC_RADIO: "ytmusic" | "spotify" | "apple" (in combined mode)

        // World & Performance live sliders (synced with settings.ini)
        public string DrawScale = "default";         // draw_scale ("default" | "0.2".."1.5")
        public string CrowdDensity = "default";      // crowd_density ("default" | "0".."1.5")
        public string TrafficDensity = "default";    // traffic_density ("default" | "0".."1.5")

        // First-Person View (R2) & Post-Processing / Screen Effects (R3, synced with settings.ini)
        public bool FirstPerson = false;             // first_person (default off)
        public bool MotionBlur = true;               // motion_blur (default on)
        public string MotionBlurLimit = "default";   // motion_blur_limit ("default" | "4".."32")
        public string MotionBlurScale = "default";   // motion_blur_scale ("default" | "0.25".."2")
        public bool DepthOfField = true;             // depth_of_field (default on)
        public bool Vignette = true;                 // vignette (default on)
        public bool AimVignette = true;              // aim_vignette (default on)
        public bool DarkEdges = true;                // dark_edges (default on)
        public bool HeatHaze = true;                 // heat_haze (default on)

        // Stage P4 Opt-In Diagnostics (ALL OFF / Engine Default by default — 0% overhead)
        public bool DiagPassTiming = false;          // GARUDA_PASS_TIMING=1
        public bool DiagQueueGaps = false;           // GARUDA_QUEUE_GAPS=1
        public bool DiagResidencyTrace = false;      // GARUDA_RESIDENCY_TRACE=1
        public bool DiagBarrierStats = false;        // GARUDA_BARRIER_STATS=1
        public bool DiagTimerLog = false;            // GARUDA_TIMER_LOG=1
        public bool DiagBenchCsv = false;            // GARUDA_BENCH_CSV=<logs\bench-*.csv>
        public string DiagHitchMs = "65";            // GARUDA_HITCH_MS ("65" default | "33" | "100" | "250" | "0")
        public string DiagDredMode = "off";          // GARUDA_D3D12_DRED ("off" | "faults" | "hw" | "light" | "1")
        public string DiagStallSecs = "20";          // GARUDA_STALL_SECS ("20" default | "10" | "30" | "0")

        public static bool IsValidUpscaler(string u)
        {
            return u == "auto" || u == "dlss" || u == "fsr" || u == "xess";
        }

        public static bool IsValidFpsCap(string f)
        {
            return f == "20" || f == "30" || f == "40" || f == "60" || f == "120" || f == "1000";
        }

        public static int MaxFgMultiplier(string fgType)
        {
            if (fgType == "fsr" || fgType == "fsr4") return 2;
            if (fgType == "xess") return CoreServices.IsIntelPrimaryGpu() ? 4 : 2;
            return 6;
        }

        public static bool IsMfgSupportedForBackend(string fgType)
        {
            return fgType == "auto" || fgType == "dlss";
        }

        public static string NormalizeSubrenderWorkers(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "auto";
            string s = raw.Trim().ToLowerInvariant();
            if (s == "auto") return "auto";
            int n;
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out n))
            {
                if (n < 5) n = 5;
                if (n > 12) n = 12;
                return n.ToString(CultureInfo.InvariantCulture);
            }
            return "auto";
        }

        public static string NormalizeWorldScale(string raw, double minVal, double maxVal)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "default";
            string s = raw.Trim().ToLowerInvariant();
            if (s == "default") return "default";
            double v;
            if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v))
                return "default";
            if (double.IsNaN(v) || double.IsInfinity(v)) return "default";
            if (v < minVal) v = minVal;
            if (v > maxVal) v = maxVal;
            if (Math.Abs(v - 1.0) < 1e-4) return "default";
            if (Math.Abs(v) < 1e-4) return "0";
            return Math.Round(v, 2).ToString("0.##", CultureInfo.InvariantCulture);
        }

        public static int WorldScaleToPercent(string val, int minPct, int maxPct)
        {
            if (string.IsNullOrWhiteSpace(val) || string.Equals(val, "default", StringComparison.OrdinalIgnoreCase))
                return 100;
            double v;
            if (!double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out v))
                return 100;
            int pct = (int)Math.Round(v * 100.0);
            if (pct < minPct) pct = minPct;
            if (pct > maxPct) pct = maxPct;
            return pct;
        }

        public static string PercentToWorldScale(int pct, int minPct, int maxPct)
        {
            if (pct < minPct) pct = minPct;
            if (pct > maxPct) pct = maxPct;
            if (pct == 100) return "default";
            if (pct == 0) return "0";
            return (pct / 100.0).ToString("0.##", CultureInfo.InvariantCulture);
        }

        public static bool IsValidDlssMode(string m)
        {
            return m == "off" || m == "dlaa" || m == "quality" || m == "balanced" || m == "performance" || m == "ultraperformance";
        }

        public static bool IsValidDlssPreset(string p)
        {
            return p == "" || p == "auto" || p == "e" || p == "f" || p == "j" || p == "k" || p == "l" || p == "m";
        }

        public static bool IsValidDlssInt8(string v)
        {
            return v == "off" || v == "auto-precision" || v == "auto-performance"
                || v == "m-int8" || v == "m-perf" || v == "l-int8" || v == "l-perf";
        }

        public static string DlssModeToSeriesSResMode(string dlss)
        {
            switch (dlss)
            {
                case "dlaa": return "ss_1080_dlaa";
                case "quality": return "ss_720_dlss";
                case "balanced": return "ss_626_dlss";
                case "performance": return "ss_540_dlss";
                case "ultraperformance": return "ss_360_dlss";
                default: return "ss_1080_nat";
            }
        }

        public static string DlssModeToSeriesXResMode(string dlss)
        {
            switch (dlss)
            {
                case "dlaa": return "sx_1080_dlaa";
                case "quality": return "sx_720_dlss";
                case "balanced": return "sx_626_dlss";
                case "performance": return "sx_540_dlss";
                case "ultraperformance": return "sx_360_dlss";
                default: return "sx_1080_nat";
            }
        }

        public void NormalizeState()
        {
            Console = (Console == "series-x") ? "series-x" : "series-s";
            if (Console != "series-x") Ps5Pro = false;   // PS5 Pro is Series X plus detail overrides
            Upscaler = (Upscaler ?? "auto").Trim().ToLowerInvariant();
            if (!IsValidUpscaler(Upscaler)) Upscaler = "auto";
            if (!IsValidDlssMode(DlssMode)) DlssMode = "off";
            if (DlssPreset == "default") DlssPreset = "";
            if (!IsValidDlssPreset(DlssPreset)) DlssPreset = "auto";
            DlssInt8 = (DlssInt8 ?? "off").Trim().ToLowerInvariant();
            if (!IsValidDlssInt8(DlssInt8)) DlssInt8 = "off";
            FgType = (FgType ?? "auto").Trim().ToLowerInvariant();
            if (FgType != "auto" && FgType != "fsr" && FgType != "dlss" && FgType != "xess" && FgType != "fsr4") FgType = "auto";
            if (FgMode != "0" && FgMode != "2" && FgMode != "3" && FgMode != "4" && FgMode != "5" && FgMode != "6") FgMode = "0";
            if (FgMode != "0")
            {
                int fgVal;
                if (!int.TryParse(FgMode, NumberStyles.Integer, CultureInfo.InvariantCulture, out fgVal) || fgVal < 2)
                {
                    FgMode = "0";
                }
                else
                {
                    int maxFg = MaxFgMultiplier(FgType);
                    // The VODKA-based engines take off/2x/3x/4x only (a 5x/6x there was ignored: no frame generation at all).
                    if (maxFg > 4 && AmerBackend.HasXess(RunnerPath)) maxFg = 4;
                    // ...and on RTX 20/30 nothing there makes 3x/4x (DLSS multi-frame needs RTX 50; AMER's MVFG is not there).
                    if (maxFg > 2 && AmerBackend.HasXess(RunnerPath) && AmerBackend.IsPreAdaNvidia()) maxFg = 2;
                    if (fgVal > maxFg) FgMode = maxFg.ToString(CultureInfo.InvariantCulture);
                }
            }
            if (!IsValidFpsCap(FpsCap)) FpsCap = "30";
            if (DisplayMode != "borderless") DisplayMode = "windowed";
            if (GameRefresh != "120" && GameRefresh != "60") GameRefresh = "auto";
            if (PerfMode != "custom") PerfMode = "auto";
            SubrenderWorkers = NormalizeSubrenderWorkers(SubrenderWorkers);
            DrawScale = NormalizeWorldScale(DrawScale, 0.2, 1.5);
            CrowdDensity = NormalizeWorldScale(CrowdDensity, 0.0, 1.5);
            TrafficDensity = NormalizeWorldScale(TrafficDensity, 0.0, 1.5);

            string hm = (DiagHitchMs ?? "65").Trim();
            if (hm != "0" && hm != "33" && hm != "65" && hm != "100" && hm != "250") DiagHitchMs = "65";
            string dm = (DiagDredMode ?? "off").Trim().ToLowerInvariant();
            if (dm != "off" && dm != "faults" && dm != "hw" && dm != "light" && dm != "1") DiagDredMode = "off";
            else DiagDredMode = dm;
            string ss = (DiagStallSecs ?? "20").Trim();
            if (ss != "0" && ss != "10" && ss != "20" && ss != "30") DiagStallSecs = "20";
            if (MotionBlurLimit != "default" && MotionBlurLimit != "4" && MotionBlurLimit != "8"
                && MotionBlurLimit != "12" && MotionBlurLimit != "16" && MotionBlurLimit != "24" && MotionBlurLimit != "32")
                MotionBlurLimit = "default";
            if (MotionBlurScale != "default" && MotionBlurScale != "0.25" && MotionBlurScale != "0.5"
                && MotionBlurScale != "0.75" && MotionBlurScale != "1" && MotionBlurScale != "1.5" && MotionBlurScale != "2")
                MotionBlurScale = "default";
            CustomModsDir = (CustomModsDir ?? "").Trim();

            if (Console == "series-s")
            {
                if (ResMode == "sx_1080_nat") ResMode = "ss_1080_nat";
                else if (ResMode == "sx_1080_dlaa") ResMode = "ss_1080_dlaa";
                else if (ResMode == "sx_720_dlss") ResMode = "ss_720_dlss";
                else if (ResMode == "sx_626_dlss") ResMode = "ss_626_dlss";
                else if (ResMode == "sx_540_dlss") ResMode = "ss_540_dlss";
                else if (ResMode == "sx_360_dlss") ResMode = "ss_360_dlss";
                else if (ResMode != "ss_1080_nat" && ResMode != "ss_1080_dlaa" && ResMode != "ss_720_dlss"
                    && ResMode != "ss_626_dlss" && ResMode != "ss_540_dlss" && ResMode != "ss_360_dlss" && ResMode != "ss_720_nat")
                {
                    ResMode = DlssModeToSeriesSResMode(DlssMode);
                }

                switch (ResMode)
                {
                    case "ss_1080_nat":
                    case "ss_720_nat":
                        DlssMode = "off"; break;
                    case "ss_1080_dlaa": DlssMode = "dlaa"; break;
                    case "ss_720_dlss": DlssMode = "quality"; break;
                    case "ss_626_dlss": DlssMode = "balanced"; break;
                    case "ss_540_dlss": DlssMode = "performance"; break;
                    case "ss_360_dlss": DlssMode = "ultraperformance"; break;
                }
            }
            else
            {
                if (ResMode == "ss_1080_nat" || ResMode == "ss_720_nat") ResMode = "sx_1080_nat";
                else if (ResMode == "ss_1080_dlaa") ResMode = "sx_1080_dlaa";
                else if (ResMode == "ss_720_dlss") ResMode = "sx_720_dlss";
                else if (ResMode == "ss_626_dlss") ResMode = "sx_626_dlss";
                else if (ResMode == "ss_540_dlss") ResMode = "sx_540_dlss";
                else if (ResMode == "ss_360_dlss") ResMode = "sx_360_dlss";
                else if (ResMode != "sx_1080_nat" && ResMode != "sx_1080_dlaa" && ResMode != "sx_720_dlss"
                    && ResMode != "sx_626_dlss" && ResMode != "sx_540_dlss" && ResMode != "sx_360_dlss"
                    && ResMode != "sx_1080_1440" && ResMode != "sx_1440" && ResMode != "sx_4k")
                {
                    ResMode = DlssModeToSeriesXResMode(DlssMode);
                }

                switch (ResMode)
                {
                    case "sx_1080_nat": DlssMode = "off"; break;
                    case "sx_1080_dlaa": DlssMode = "dlaa"; break;
                    case "sx_720_dlss": DlssMode = "quality"; break;
                    case "sx_626_dlss": DlssMode = "balanced"; break;
                    case "sx_540_dlss": DlssMode = "performance"; break;
                    case "sx_360_dlss": DlssMode = "ultraperformance"; break;
                }
            }
        }

        public void SetConsole(string newConsole)
        {
            // "ps5-pro" (VODKA v0.8.0's console profile) is stored as Series X with Ps5Pro on.
            Ps5Pro = newConsole == "ps5-pro";
            Console = (newConsole == "series-x" || Ps5Pro) ? "series-x" : "series-s";
            NormalizeState();
        }

        public void SetResMode(string newResMode)
        {
            ResMode = newResMode;
            switch (newResMode)
            {
                case "ss_1080_nat":
                case "ss_720_nat":
                case "sx_1080_nat":
                    DlssMode = "off"; break;
                case "ss_1080_dlaa":
                case "sx_1080_dlaa":
                    DlssMode = "dlaa"; break;
                case "ss_720_dlss":
                case "sx_720_dlss":
                    DlssMode = "quality"; break;
                case "ss_626_dlss":
                case "sx_626_dlss":
                    DlssMode = "balanced"; break;
                case "ss_540_dlss":
                case "sx_540_dlss":
                    DlssMode = "performance"; break;
                case "ss_360_dlss":
                case "sx_360_dlss":
                    DlssMode = "ultraperformance"; break;
            }
            NormalizeState();
        }

        public void SetDlssMode(string newDlssMode)
        {
            if (!IsValidDlssMode(newDlssMode)) newDlssMode = "off";
            DlssMode = newDlssMode;
            if (Console == "series-s")
            {
                if (newDlssMode == "off")
                {
                    if (ResMode != "ss_720_nat") ResMode = "ss_1080_nat";
                }
                else
                {
                    ResMode = DlssModeToSeriesSResMode(newDlssMode);
                }
            }
            else
            {
                if (ResMode != "sx_1080_1440" && ResMode != "sx_1440" && ResMode != "sx_4k")
                {
                    ResMode = DlssModeToSeriesXResMode(newDlssMode);
                }
            }
            NormalizeState();
        }

        public void ResetVisualsToEngineDefault()
        {
            Ambient = "auto";
            AmbientAir = "auto";
            ShadowLift = "auto";
            WaterLightMode = "auto";
            AmbientSpecularMode = "auto";
            EarlyDepthMode = "auto";
            ProbeNeutral = false;
            LeaveOutMode = "none";
        }

        public void ResetWorldToDefault()
        {
            DrawScale = "default";
            CrowdDensity = "default";
            TrafficDensity = "default";
        }

        public void ResetPostFxAndFpvToDefault()
        {
            FirstPerson = false;
            MotionBlur = true;
            MotionBlurLimit = "default";
            MotionBlurScale = "default";
            DepthOfField = true;
            Vignette = true;
            AimVignette = true;
            DarkEdges = true;
            HeatHaze = true;
        }

        public void ResetPerfToEngineDefault()
        {
            PerfMode = "auto";
            TextureRoomPct = "auto";
            CardWindowsMb = "auto";
            TextureSoftMb = "auto";
            PageBuffers = "auto";
            DstoragePriority = "auto";
            FastCores = "auto";
            ThinListsMode = "auto";
            SoftViewsMode = "auto";
            WaitResidentMode = "auto";
            IndirectMergeMode = "auto";
            CardStepsMode = "auto";
            TexNoWaitMode = "auto";
            TexCatchupMode = "auto";
            NarrowBarriersMode = "auto";
            SubrenderWorkers = "auto";
            HighPriority = false;
        }

        public void ApplyQuickPreset(string presetId)
        {
            switch (presetId)
            {
                case "ss_1080_nat":
                    Console = "series-s"; ResMode = "ss_1080_nat"; DlssMode = "off"; FgMode = "0"; FpsCap = "30"; break;
                case "ss_1080_dlaa":
                    Console = "series-s"; ResMode = "ss_1080_dlaa"; DlssMode = "dlaa"; FgMode = "0"; FpsCap = "60"; break;
                case "ss_q":
                    Console = "series-s"; ResMode = "ss_720_dlss"; DlssMode = "quality"; FgMode = "0"; FpsCap = "60"; break;
                case "ss_bal":
                    Console = "series-s"; ResMode = "ss_626_dlss"; DlssMode = "balanced"; FgMode = "0"; FpsCap = "60"; break;
                case "ss_perf":
                    Console = "series-s"; ResMode = "ss_540_dlss"; DlssMode = "performance"; FgMode = "0"; FpsCap = "60"; break;
                case "ss_up":
                    Console = "series-s"; ResMode = "ss_360_dlss"; DlssMode = "ultraperformance"; FgMode = "0"; FpsCap = "60"; break;
                case "ss_q_fg":
                    Console = "series-s"; ResMode = "ss_720_dlss"; DlssMode = "quality"; FgMode = "2"; FgType = "auto"; FpsCap = "60"; break;
                case "ss_bal_fg":
                    Console = "series-s"; ResMode = "ss_626_dlss"; DlssMode = "balanced"; FgMode = "2"; FgType = "auto"; FpsCap = "60"; break;
                case "ss_perf_fg":
                    Console = "series-s"; ResMode = "ss_540_dlss"; DlssMode = "performance"; FgMode = "2"; FgType = "auto"; FpsCap = "60"; break;
                case "sx_native":
                    Console = "series-x"; ResMode = "sx_1080_nat"; DlssMode = "off"; FgMode = "0"; FpsCap = "30"; break;
                case "sx_q_fg":
                    Console = "series-x"; ResMode = "sx_720_dlss"; DlssMode = "quality"; FgMode = "2"; FgType = "auto"; FpsCap = "60"; break;
            }
            NormalizeState();
        }

        private static void ComputeDlssScaledRes(int outW, int outH, string dlssMode, out int inW, out int inH, out string scaleTag)
        {
            double s = 1.0;
            scaleTag = "100%";
            switch (dlssMode)
            {
                case "quality": s = 2.0 / 3.0; scaleTag = "66.7% DLSS Quality"; break;
                case "balanced": s = 0.58; scaleTag = "58.0% DLSS Balanced"; break;
                case "performance": s = 0.50; scaleTag = "50.0% DLSS Performance"; break;
                case "ultraperformance": s = 1.0 / 3.0; scaleTag = "33.3% DLSS Ultra Perf"; break;
                case "dlaa": s = 1.0; scaleTag = "100% Native DLAA"; break;
                default: s = 1.0; scaleTag = "100% Native SDR"; break;
            }
            inW = (int)(outW * s);
            inH = (int)(outH * s);
        }

        public void GetResolutionInfo(out string internalRes, out string outputRes, out string scaleText, out string cliRes)
        {
            NormalizeState();
            switch (ResMode)
            {
                case "ss_1080_nat":
                    internalRes = "1920 x 1080 (1080p)"; outputRes = "1920 x 1080 (1080p)"; scaleText = "100% True 1:1 Native SDR"; cliRes = "1080"; return;
                case "ss_1080_dlaa":
                    internalRes = "1920 x 1080 (1080p)"; outputRes = "1920 x 1080 (1080p)"; scaleText = "100% Series S DLAA"; cliRes = "1080"; return;
                case "ss_720_dlss":
                    internalRes = "1280 x 720 (720p)"; outputRes = "1920 x 1080 (1080p)"; scaleText = "66.7% -> DLSS Quality"; cliRes = "1080"; return;
                case "ss_626_dlss":
                    internalRes = "1113 x 626 (626p)"; outputRes = "1920 x 1080 (1080p)"; scaleText = "58.0% -> DLSS Balanced"; cliRes = "1080"; return;
                case "ss_540_dlss":
                    internalRes = "960 x 540 (540p)"; outputRes = "1920 x 1080 (1080p)"; scaleText = "50.0% -> DLSS Performance"; cliRes = "1080"; return;
                case "ss_360_dlss":
                    internalRes = "640 x 360 (360p)"; outputRes = "1920 x 1080 (1080p)"; scaleText = "33.3% -> DLSS Ultra Performance"; cliRes = "1080"; return;
                case "ss_720_nat":
                    internalRes = "1280 x 720 (720p)"; outputRes = "1920 x 1080 (1080p)"; scaleText = "Series S 720p Native (no --res 1080)"; cliRes = ""; return;
                case "sx_1080_nat":
                    internalRes = "1920 x 1080 (1080p)"; outputRes = "1920 x 1080 (1080p)"; scaleText = "100% Native SDR"; cliRes = "1080"; return;
                case "sx_1080_dlaa":
                    internalRes = "1920 x 1080 (1080p)"; outputRes = "1920 x 1080 (1080p)"; scaleText = "100% Native DLAA"; cliRes = "1080"; return;
                case "sx_720_dlss":
                    internalRes = "1280 x 720 (720p)"; outputRes = "1920 x 1080 (1080p)"; scaleText = "66.7% -> DLSS Quality"; cliRes = "1080"; return;
                case "sx_626_dlss":
                    internalRes = "1113 x 626 (626p)"; outputRes = "1920 x 1080 (1080p)"; scaleText = "58.0% -> DLSS Balanced"; cliRes = "1080"; return;
                case "sx_540_dlss":
                    internalRes = "960 x 540 (540p)"; outputRes = "1920 x 1080 (1080p)"; scaleText = "50.0% -> DLSS Performance"; cliRes = "1080"; return;
                case "sx_360_dlss":
                    internalRes = "640 x 360 (360p)"; outputRes = "1920 x 1080 (1080p)"; scaleText = "33.3% -> DLSS Ultra Performance"; cliRes = "1080"; return;
                case "sx_1080_1440":
                {
                    int iw, ih; string st;
                    ComputeDlssScaledRes(1920, 1080, DlssMode, out iw, out ih, out st);
                    internalRes = string.Format("{0} x {1} ({2}p)", iw, ih, ih);
                    outputRes = "2560 x 1440 (1440p)";
                    scaleText = (DlssMode == "off") ? "1080p -> 1440p" : st;
                    cliRes = "1080to1440"; return;
                }
                case "sx_1440":
                {
                    int iw, ih; string st;
                    ComputeDlssScaledRes(2560, 1440, DlssMode, out iw, out ih, out st);
                    internalRes = string.Format("{0} x {1} ({2}p)", iw, ih, ih);
                    outputRes = "2560 x 1440 (1440p)";
                    scaleText = (DlssMode == "off") ? "100% Native QHD" : st;
                    cliRes = "1440"; return;
                }
                case "sx_4k":
                {
                    int iw, ih; string st;
                    ComputeDlssScaledRes(3840, 2160, DlssMode, out iw, out ih, out st);
                    internalRes = string.Format("{0} x {1} ({2}p)", iw, ih, ih);
                    outputRes = "3840 x 2160 (4K)";
                    scaleText = (DlssMode == "off") ? "100% Native 4K" : st;
                    cliRes = "4k"; return;
                }
                default:
                    internalRes = "1920 x 1080 (1080p)"; outputRes = "1920 x 1080 (1080p)"; scaleText = "100% Native SDR"; cliRes = "1080"; return;
            }
        }

        public string GetShortResLabel()
        {
            NormalizeState();
            switch (ResMode)
            {
                case "ss_1080_nat": return "1080p 1:1 Native";
                case "ss_1080_dlaa": return "1080p DLAA";
                case "ss_720_dlss": return "720p -> 1080p";
                case "ss_626_dlss": return "626p -> 1080p";
                case "ss_540_dlss": return "540p -> 1080p";
                case "ss_360_dlss": return "360p -> 1080p";
                case "ss_720_nat": return "720p Native";
                case "sx_1080_nat": return "1080p Native";
                case "sx_1080_dlaa": return "1080p DLAA";
                case "sx_720_dlss": return "720p -> 1080p";
                case "sx_626_dlss": return "626p -> 1080p";
                case "sx_540_dlss": return "540p -> 1080p";
                case "sx_360_dlss": return "360p -> 1080p";
                case "sx_1080_1440": return "1080p -> 1440p";
                case "sx_1440": return "1440p QHD";
                case "sx_4k": return "4K UHD";
                default: return "1080p Native";
            }
        }
    }

    public sealed class AdapterInfo
    {
        public string Name;
        public int DedicatedVramMb;
    }

    public sealed class SystemStatus
    {
        public string CpuSummary = "";
        public bool IsHybridCpu = false;
        public int FastCores = 0;
        public int FastLogical = 0;
        public int SlowCores = 0;
        public int SlowLogical = 0;
        public string GpuText = "";
        public string StreamlineDir = "";
        public string FidelityFxDir = "";
        public string XeSSDir = "";
        public bool HagsEnabled = false;
        public string NvHeapText = "default 512 MiB";
        public int VramUsedMb = 0;
        public int VramTotalMb = 0;
        public int Bar1TotalMb = 0;
        public bool ReBarEnabled = false;
        public string PowerPlanText = "";
        public bool PowerPlanHigh = false;
        public List<string> Runners = new List<string>();
        public List<AdapterInfo> Adapters = new List<AdapterInfo>();
    }

    public static class Paths
    {
        public static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        public static string RepoRoot
        {
            get
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
                if (File.Exists(Path.Combine(exeDir, "Cargo.toml"))) return exeDir;
                string parent = Path.GetDirectoryName(exeDir);
                if (!string.IsNullOrEmpty(parent) && File.Exists(Path.Combine(parent, "Cargo.toml"))) return parent;
                string gp = !string.IsNullOrEmpty(parent) ? Path.GetDirectoryName(parent) : null;
                if (!string.IsNullOrEmpty(gp) && File.Exists(Path.Combine(gp, "Cargo.toml"))) return gp;
                return exeDir;
            }
        }

        public static string GarudaAppData
        {
            get
            {
                // GARUDA_LAUNCHER_HOME: a test home (the launcher's own round-trip tests); unset in normal use.
                string home = Environment.GetEnvironmentVariable("GARUDA_LAUNCHER_HOME");
                if (!string.IsNullOrWhiteSpace(home)) return home.Trim().Trim('"').TrimEnd('\\', '/');
#if GARUDA_RELEASE
                // The public release keeps its settings, saves and runtimes in a folder of its own, so it never
                // shares (or touches) the data of a developer install on the same PC.
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GarudaLauncher");
#else
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "garuda");
#endif
            }
        }

        public static string DataDir
        {
            get
            {
                string envGaruda = Environment.GetEnvironmentVariable("GARUDA_DATA_DIR");
                if (!string.IsNullOrWhiteSpace(envGaruda))
                    return envGaruda.Trim().Trim('"').TrimEnd('\\', '/');
                string envLarp = Environment.GetEnvironmentVariable("LARP_DATA_DIR");
                if (!string.IsNullOrWhiteSpace(envLarp))
                    return envLarp.Trim().Trim('"').TrimEnd('\\', '/');
                return Path.Combine(GarudaAppData, "data");
            }
        }

        public static string TitleSettingsFile
        {
            get { return Path.Combine(DataDir, Path.Combine("7952987A", "settings.ini")); }
        }

        public static string DefaultModsDir
        {
            get { return Path.Combine(GarudaAppData, "mods"); }
        }

        public static string NvidiaSdkBinDir
        {
            get { return Path.Combine(GarudaAppData, @"nvidia-sdk\Streamline\bin\x64"); }
        }

        public static string AmdFidelityFxDir
        {
            get { return Path.Combine(GarudaAppData, "amd-fidelityfx"); }
        }

        public static string IntelXeSSDir
        {
            get { return Path.Combine(GarudaAppData, "xess"); }
        }

        public static string MfgUnlockerDir
        {
            get { return Path.Combine(GarudaAppData, "mfg-unlocker"); }
        }

        public static string GetDlssInt8Dir(string runnerPath)
        {
            string appDir = Path.Combine(GarudaAppData, "dlss-int8");
            if (Directory.Exists(appDir)) return appDir;
            try
            {
                if (!string.IsNullOrEmpty(runnerPath))
                {
                    string rDir = Path.Combine(Path.GetDirectoryName(runnerPath), "dlss-int8");
                    if (Directory.Exists(rDir)) return rDir;
                }
            }
            catch { }
            return appDir;
        }

        public static string GetD3D12Dir(string runnerPath)
        {
            try
            {
                if (!string.IsNullOrEmpty(runnerPath))
                {
                    string rDir = Path.Combine(Path.GetDirectoryName(runnerPath), "D3D12");
                    if (File.Exists(Path.Combine(rDir, "D3D12Core.dll"))) return rDir;
                }
            }
            catch { }
            string repoD3d = Path.Combine(RepoRoot, "D3D12");
            if (File.Exists(Path.Combine(repoD3d, "D3D12Core.dll"))) return repoD3d;
            try
            {
                if (!string.IsNullOrEmpty(runnerPath))
                    return Path.Combine(Path.GetDirectoryName(runnerPath), "D3D12");
            }
            catch { }
            return Path.Combine(RepoRoot, @"target\release\D3D12");
        }

        public static string SettingsFile { get { return Path.Combine(GarudaAppData, "garuda-settings.txt"); } }

        public static string BindingsFile
        {
            get
            {
                string envGaruda = Environment.GetEnvironmentVariable("GARUDA_MNK_BINDINGS");
                if (!string.IsNullOrWhiteSpace(envGaruda))
                    return envGaruda.Trim().Trim('"');
                string envLarp = Environment.GetEnvironmentVariable("LARP_MNK_BINDINGS");
                if (!string.IsNullOrWhiteSpace(envLarp))
                    return envLarp.Trim().Trim('"');
                return Path.Combine(GarudaAppData, "bindings.ini");
            }
        }
        public static string GameDirFile { get { return Path.Combine(RepoRoot, "game-dir.txt"); } }
        // The assets beside the launcher's own exe first (a candidate build carries its own), else the repo's.
        public static string AssetsDir
        {
            get
            {
                try
                {
#if GARUDA_RELEASE
                    string releaseAssets = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "launcher-assets");
                    if (File.Exists(Path.Combine(releaseAssets, "garuda-launcher-logo.png"))) return releaseAssets;
#endif
                    string own = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets");
                    if (File.Exists(Path.Combine(own, "garuda-launcher-logo.png"))) return own;
                }
                catch { }
                return Path.Combine(RepoRoot, "assets");
            }
        }
        public static string LogsDir { get { return Path.Combine(RepoRoot, "logs"); } }
        public static string SaveBackupsDir { get { return Path.Combine(GarudaAppData, "save-backups"); } }
    }

    public static class CoreServices
    {
        private static readonly string[] StaleEngineKeys = new[]
        {
            "GARUDA_CARD_WINDOWS_MB",
            "GARUDA_TEXTURE_ROOM_PERCENT",
            "GARUDA_DSTORAGE_PRIORITY",
            "GARUDA_TEXTURE_SOFT_MB",
            "GARUDA_PAGE_BUFFERS",
            "GARUDA_AMBIENT_SPECULAR",
            "GARUDA_PIPELINE_BAR",
            "GARUDA_PROCESS_MEMORY",
            "GARUDA_WAIT_RESIDENT",
            "GARUDA_RT_SKIP_DEAD",
            "GARUDA_RT_SKIP_VBUFFER",
            "GARUDA_PRESENT_QUEUE",
            "GARUDA_LAZY_TWINS",
            "GARUDA_ALIAS_POOL_OWNED",
            "GARUDA_DSTORAGE_STAGING_MB",
            "GARUDA_DSTORAGE_BUFFER_BUDGET",
            "GARUDA_COMPUTE_KEEP",
            "GARUDA_PIPELINE_WAIT_MS",
            "GARUDA_TEXTURE_STAGE_MS",
            "GARUDA_WC_NO_BACK",
            "GARUDA_WC_NO_BACK_MIN_KB",
            "GARUDA_BINDLESS_FEEDBACK",
            "GARUDA_SAMPLED_MARKS",
            "GARUDA_UAV_FOLD",
            "GARUDA_AMBIENT_ALPHA",
            "GARUDA_SKIN_FILL",
            "GARUDA_AMBIENT_SPECULAR_FILL",
            "GARUDA_AMBIENT_CHROMA_SCRUB",
            "GARUDA_SHADER_REPLACE",
            "GARUDA_JOIN_BARRIERS",
            "GARUDA_RESIDENT_LATER",
            "GARUDA_RIPE_BLOCKS",
            "GARUDA_WINDOW_CEILING_PCT",
            "GARUDA_SLOT_EVICT",
            "GARUDA_SLOT_EVICT_PERCENT",
            "GARUDA_SLOT_EVICT_LOW_PERCENT",
            "GARUDA_SLOT_EVICT_MB",
            "GARUDA_HEAP_FEED",
            "GARUDA_ROOT_EXACT",
            "GARUDA_TEXTURE_DROP",
            "GARUDA_CARD_COMPARE_EVERY",
            "GARUDA_PIPELINE_GRACE_FRAMES",
            "GARUDA_MASKED_FALLBACK_BASE",
            "GARUDA_TEXSPK_PASS_MS",
            "GARUDA_THIN_THREADS",
            "GARUDA_AMBIENT_ALPHA_FLOOR",
            "GARUDA_FILTER_3D",
            "GARUDA_MAP_ONCE",
            "GARUDA_HEAP_HOOKS",
            "GARUDA_HEAP_TWIN",
            "GARUDA_CBV_ALIGN",
            "GARUDA_WRITE_SITES",
            "GARUDA_TABLEFILL",
            "GARUDA_WC_ON_DEMAND",
            "GARUDA_ALIAS_ON_CARD",
            "GARUDA_DSTORAGE_CACHE",
            "GARUDA_RECORD_THREADS",
            "GARUDA_CORES",
            "GARUDA_STREAM_BUDGET_MB",
            "GARUDA_DLSS",
            "GARUDA_STREAMLINE_PRESENT",
            "GARUDA_AMBIENT",
            "GARUDA_AMBIENT_AIR",
            "GARUDA_SHADOW_LIFT",
            "GARUDA_PROBE_NEUTRAL",
            "GARUDA_WATER_LIGHT",
            "GARUDA_EARLY_DEPTH",
            "GARUDA_LEAVE_OUT",
            "GARUDA_FAST_CORES",
            "GARUDA_THIN",
            "GARUDA_SOFT_VIEWS",
            "GARUDA_INDIRECT_MERGE",
            "GARUDA_CARD_STEPS",
            "GARUDA_TEXTURE_NO_WAIT",
            "GARUDA_TEXTURE_CATCHUP",
            "GARUDA_NARROW_BARRIERS",
            "GARUDA_NATIVE_1080P",
            "GARUDA_CONTROLS",
            "GARUDA_PAD_BUTTONS",
            "GARUDA_MOUSE_INVERT_Y",
            "GARUDA_ADAPTER",
            "GARUDA_UPSCALER",
            "GARUDA_XESS",
            "GARUDA_XESS_FG",
            "GARUDA_XESS_PATH",
            "GARUDA_VSYNC",
            "GARUDA_NO_TEARING",
            "GARUDA_TEARING",
            "GARUDA_DRAW_SCALE",
            "GARUDA_CROWD_DENSITY",
            "GARUDA_TRAFFIC_DENSITY",
            "GARUDA_WEATHER_FIX",
            "GARUDA_PASS_TIMING",
            "GARUDA_QUEUE_GAPS",
            "GARUDA_RESIDENCY_TRACE",
            "GARUDA_BARRIER_STATS",
            "GARUDA_TIMER_LOG",
            "GARUDA_BENCH_CSV",
            "GARUDA_HITCH_MS",
            "GARUDA_D3D12_DRED",
            "GARUDA_STALL_SECS"
        };

        // Silent internal primary-GPU vendor check ONLY for XeSS FG 2x/4x clamp.
        // Never logged, never stored as strings, never displayed anywhere in UI or --check.
        private static int _intelPrimaryGpuCache = -1;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DXGI_ADAPTER_DESC1
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string Description;
            public uint VendorId;
            public uint DeviceId;
            public uint SubSysId;
            public uint Revision;
            public UIntPtr DedicatedVideoMemory;
            public UIntPtr DedicatedSystemMemory;
            public UIntPtr SharedSystemMemory;
            public uint AdapterLuidLow;
            public int AdapterLuidHigh;
            public uint Flags;
        }

        [ComImport, Guid("770aae78-f26f-4dba-a829-253c83d1b387"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IDXGIFactory1
        {
            [PreserveSig] int SetPrivateData(ref Guid name, uint dataSize, IntPtr data);
            [PreserveSig] int SetPrivateDataInterface(ref Guid name, IntPtr unk);
            [PreserveSig] int GetPrivateData(ref Guid name, ref uint dataSize, IntPtr data);
            [PreserveSig] int GetParent(ref Guid riid, out IntPtr parent);
            [PreserveSig] int EnumAdapters(uint adapter, out IntPtr ppAdapter);
            [PreserveSig] int MakeWindowAssociation(IntPtr hwnd, uint flags);
            [PreserveSig] int GetWindowAssociation(out IntPtr hwnd);
            [PreserveSig] int CreateSwapChain(IntPtr device, IntPtr desc, out IntPtr swapChain);
            [PreserveSig] int CreateSoftwareAdapter(IntPtr module, out IntPtr adapter);
            [PreserveSig] int EnumAdapters1(uint adapter, out IDXGIAdapter1 ppAdapter);
            [PreserveSig] int IsCurrent();
        }

        [ComImport, Guid("29038f61-3839-4626-91fd-086879011a05"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IDXGIAdapter1
        {
            [PreserveSig] int SetPrivateData(ref Guid name, uint dataSize, IntPtr data);
            [PreserveSig] int SetPrivateDataInterface(ref Guid name, IntPtr unk);
            [PreserveSig] int GetPrivateData(ref Guid name, ref uint dataSize, IntPtr data);
            [PreserveSig] int GetParent(ref Guid riid, out IntPtr parent);
            [PreserveSig] int EnumOutputs(uint output, out IntPtr ppOutput);
            [PreserveSig] int GetDesc(IntPtr desc);
            [PreserveSig] int CheckInterfaceSupport(ref Guid ifaceName, out long umdVersion);
            [PreserveSig] int GetDesc1(out DXGI_ADAPTER_DESC1 desc);
        }

        [DllImport("dxgi.dll")]
        private static extern int CreateDXGIFactory1(ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppFactory);

        public static bool IsIntelPrimaryGpu()
        {
            if (_intelPrimaryGpuCache >= 0) return _intelPrimaryGpuCache == 1;
            bool isIntel = false;
            object factoryObj = null;
            try
            {
                Guid iid = new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
                if (CreateDXGIFactory1(ref iid, out factoryObj) == 0 && factoryObj != null)
                {
                    var factory = (IDXGIFactory1)factoryObj;
                    ulong bestVram = 0;
                    uint bestVendor = 0;
                    bool foundAny = false;
                    for (uint i = 0; i < 16; i++)
                    {
                        IDXGIAdapter1 adapter = null;
                        try
                        {
                            int hr = factory.EnumAdapters1(i, out adapter);
                            if (hr != 0 || adapter == null) break;
                            DXGI_ADAPTER_DESC1 desc;
                            if (adapter.GetDesc1(out desc) == 0)
                            {
                                // Skip DXGI_ADAPTER_FLAG_SOFTWARE (0x2)
                                if ((desc.Flags & 2u) != 0) continue;
                                ulong vram = desc.DedicatedVideoMemory.ToUInt64();
                                if (!foundAny || vram > bestVram)
                                {
                                    foundAny = true;
                                    bestVram = vram;
                                    bestVendor = desc.VendorId;
                                }
                            }
                        }
                        catch { break; }
                        finally
                        {
                            if (adapter != null) try { Marshal.ReleaseComObject(adapter); } catch { }
                        }
                    }
                    isIntel = foundAny && (bestVendor == 0x8086u);
                }
            }
            catch { isIntel = false; }
            finally
            {
                if (factoryObj != null) try { Marshal.ReleaseComObject(factoryObj); } catch { }
            }
            _intelPrimaryGpuCache = isIntel ? 1 : 0;
            return isIntel;
        }

        public static string FindXeSSDir(string runnerPath)
        {
            var cands = new List<string>();
            cands.Add(Paths.IntelXeSSDir);
            try
            {
                if (!string.IsNullOrEmpty(runnerPath))
                {
                    string rDir = Path.GetDirectoryName(runnerPath);
                    if (!string.IsNullOrEmpty(rDir)) cands.Add(Path.Combine(rDir, "xess"));
                }
            }
            catch { }
            cands.Add(Path.Combine(Paths.RepoRoot, @"bin\xess"));
            for (int i = 0; i < cands.Count; i++)
            {
                try
                {
                    if (File.Exists(Path.Combine(cands[i], "libxess.dll")))
                        return cands[i];
                }
                catch { }
            }
            return "";
        }

        public static bool HasXeSSFgDlls(string xessDir)
        {
            if (string.IsNullOrEmpty(xessDir)) return false;
            try
            {
                return File.Exists(Path.Combine(xessDir, "libxess_fg.dll"))
                    && File.Exists(Path.Combine(xessDir, "libxell.dll"));
            }
            catch { return false; }
        }

        public static bool IsLauncherExe(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            try
            {
                string clean = path.Trim().Trim('"');
                string fn = Path.GetFileName(clean);
                if (string.Equals(fn, "Garuda-Launcher.exe", StringComparison.OrdinalIgnoreCase))
                    return true;
                string self = System.Reflection.Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(self))
                {
                    if (string.Equals(Path.GetFullPath(clean), Path.GetFullPath(self), StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            catch { }
            return false;
        }

        private static readonly object _atomicWriteLock = new object();

        public static byte[] ReadAllBytesWithRetry(string path)
        {
            const int MaxAttempts = 8;
            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                try
                {
                    using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    {
                        byte[] buf = new byte[fs.Length];
                        int read = 0;
                        while (read < buf.Length)
                        {
                            int n = fs.Read(buf, read, buf.Length - read);
                            if (n <= 0) break;
                            read += n;
                        }
                        if (read == buf.Length) return buf;
                        byte[] exact = new byte[read];
                        Buffer.BlockCopy(buf, 0, exact, 0, read);
                        return exact;
                    }
                }
                catch (IOException)
                {
                    if (attempt + 1 >= MaxAttempts) throw;
                    Thread.Sleep(20);
                }
                catch (UnauthorizedAccessException)
                {
                    if (attempt + 1 >= MaxAttempts) throw;
                    Thread.Sleep(20);
                }
            }
            return new byte[0];
        }

        public static void AtomicWriteAllText(string path, string content, Encoding encoding)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            byte[] preamble = encoding.GetPreamble();
            byte[] bytes = encoding.GetBytes(content ?? "");

            lock (_atomicWriteLock)
            {
                string tmp = path + "." + Process.GetCurrentProcess().Id.ToString(CultureInfo.InvariantCulture) + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
                    {
                        if (preamble != null && preamble.Length > 0)
                            fs.Write(preamble, 0, preamble.Length);
                        fs.Write(bytes, 0, bytes.Length);
                        fs.Flush();
                    }

                    const int MaxAttempts = 10;
                    for (int attempt = 0; attempt < MaxAttempts; attempt++)
                    {
                        try
                        {
                            if (File.Exists(path))
                            {
                                try
                                {
                                    File.Replace(tmp, path, null, true);
                                    return;
                                }
                                catch (IOException)
                                {
                                    File.Copy(tmp, path, true);
                                    return;
                                }
                                catch (UnauthorizedAccessException)
                                {
                                    File.Copy(tmp, path, true);
                                    return;
                                }
                            }
                            else
                            {
                                File.Move(tmp, path);
                                return;
                            }
                        }
                        catch (IOException)
                        {
                            if (attempt + 1 >= MaxAttempts) throw;
                            Thread.Sleep(20);
                        }
                        catch (UnauthorizedAccessException)
                        {
                            if (attempt + 1 >= MaxAttempts) throw;
                            Thread.Sleep(20);
                        }
                    }
                }
                finally
                {
                    try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
                }
            }
        }

        public static string DefaultReleaseRunner()
        {
            // GARUDA runs on its LARP engine build only (garuda_engine\bin\garuda.exe, larp.exe before the rename).
#if GARUDA_RELEASE
            return AmerBackend.FindRunner(null) ?? Path.Combine(Paths.RepoRoot, @"garuda_engine\bin\garuda.exe");
#else
            return AmerBackend.FindRunner(null) ?? @"F:\project_six\garuda_engine\bin\garuda.exe";
#endif
        }

        public static List<string> FindRunners()
        {
            var list = new List<string>();
            string amer = AmerBackend.FindRunner(null);
            list.Add(amer ?? DefaultReleaseRunner());
            string larp = AmerBackend.FindLarpRunner(null);
            if (!string.IsNullOrEmpty(larp) && !list.Any(x => string.Equals(x, larp, StringComparison.OrdinalIgnoreCase)))
                list.Add(larp);
            return list;
        }

        public static string DetectGameDir()
        {
            if (File.Exists(Paths.GameDirFile))
            {
                try
                {
                    string raw = File.ReadAllText(Paths.GameDirFile, Encoding.UTF8).Trim().Trim('"').TrimEnd('\\');
                    if (!string.IsNullOrEmpty(raw) && File.Exists(Path.Combine(raw, "game_scarlett_master.exe")))
                        return raw;
                }
                catch { }
            }
            string envDir = Environment.GetEnvironmentVariable("GARUDA_GAME_DIR");
            if (!string.IsNullOrEmpty(envDir))
            {
                envDir = envDir.Trim().Trim('"').TrimEnd('\\');
                if (File.Exists(Path.Combine(envDir, "game_scarlett_master.exe"))) return envDir;
            }
            string exeDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
            if (!string.IsNullOrEmpty(exeDir) && File.Exists(Path.Combine(exeDir, "game_scarlett_master.exe")))
                return exeDir;
            string[] guesses = new[]
            {
                @"C:\Games\project",
                @"D:\Games\project",
                @"F:\Games\project",
                @"G:\Games\project",
                Path.Combine(Path.GetDirectoryName(Paths.RepoRoot) ?? @"G:\", "GTA6.Xbox.v1.0.2.1")
            };
            foreach (string g in guesses)
            {
                if (File.Exists(Path.Combine(g, "game_scarlett_master.exe"))) return g;
            }
            return @"C:\Games\project";
        }

        public static void SaveGameDir(string dir)
        {
            if (string.IsNullOrEmpty(dir)) return;
            File.WriteAllText(Paths.GameDirFile, dir.Trim().Trim('"').TrimEnd('\\') + "\r\n", Paths.Utf8NoBom);
        }

        public static Dictionary<string, string> ReadSettingsMap()
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(Paths.SettingsFile)) return map;
            try
            {
                foreach (string line in File.ReadAllLines(Paths.SettingsFile, Encoding.UTF8))
                {
                    string t = line.Trim();
                    if (t.Length == 0 || t.StartsWith("#")) continue;
                    int eq = t.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = t.Substring(0, eq).Trim();
                    string v = t.Substring(eq + 1).Trim();
                    map[k] = v;
                }
            }
            catch { }
            return map;
        }

        /// <summary>
        /// Writes a text file so that it is either the old or the new one, never a cut-off mix: the new text goes
        /// to a temporary file beside it, which then replaces the old (a power cut mid-write leaves the old file).
        /// </summary>
        public static void WriteFileAtomic(string path, string text)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = path + ".tmp";
            using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                byte[] b = Paths.Utf8NoBom.GetBytes(text);
                fs.Write(b, 0, b.Length);
                fs.Flush(true);
            }
            if (File.Exists(path))
            {
                try { File.Replace(tmp, path, null); return; }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                File.Copy(tmp, path, true);
                File.Delete(tmp);
            }
            else
            {
                File.Move(tmp, path);
            }
        }

        public static void WriteSettingsKeys(IDictionary<string, string> updates, IEnumerable<string> removals = null)
        {
            Directory.CreateDirectory(Paths.GarudaAppData);
            var lines = new List<string>();
            if (File.Exists(Paths.SettingsFile))
                lines.AddRange(File.ReadAllLines(Paths.SettingsFile, Encoding.UTF8));
            else
                lines.Add("# Saved by Garuda Launcher & F1 menu (UTF-8).");

            var remaining = new Dictionary<string, string>(updates ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase);
            var removeSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (removals != null)
            {
                foreach (string r in removals)
                {
                    if (!string.IsNullOrEmpty(r) && !remaining.ContainsKey(r))
                        removeSet.Add(r);
                }
            }

            var output = new List<string>();
            for (int i = 0; i < lines.Count; i++)
            {
                string raw = lines[i];
                string t = raw.Trim();
                if (t.Length == 0 || t.StartsWith("#"))
                {
                    output.Add(raw);
                    continue;
                }
                int eq = t.IndexOf('=');
                if (eq <= 0)
                {
                    output.Add(raw);
                    continue;
                }
                string k = t.Substring(0, eq).Trim();
                if (removeSet.Contains(k))
                {
                    // Actively prune stale/defaulted key
                    continue;
                }
                string newVal;
                if (remaining.TryGetValue(k, out newVal))
                {
                    output.Add(k + "=" + (newVal ?? ""));
                    remaining.Remove(k);
                }
                else
                {
                    output.Add(raw);
                }
            }
            foreach (var kv in remaining)
                output.Add(kv.Key + "=" + (kv.Value ?? ""));

            WriteFileAtomic(Paths.SettingsFile, string.Join("\r\n", output.ToArray()) + "\r\n");
        }

        public static void RemoveSettingsKeys(IEnumerable<string> keys)
        {
            WriteSettingsKeys(new Dictionary<string, string>(), keys);
        }

        private static string Get(Dictionary<string, string> m, string k, string def)
        {
            string v;
            return m.TryGetValue(k, out v) ? v : def;
        }

        private static bool GetBool(Dictionary<string, string> m, string k, bool def)
        {
            string v;
            if (!m.TryGetValue(k, out v)) return def;
            v = v.Trim().ToLowerInvariant();
            if (v == "1" || v == "true" || v == "on") return true;
            if (v == "0" || v == "false" || v == "off" || v == "") return false;
            return def;
        }

        internal static IEnumerable<KeyValuePair<string, string>> ParseExtraOverrides(string extra)
        {
            var list = new List<KeyValuePair<string, string>>();
            if (string.IsNullOrWhiteSpace(extra)) return list;
            string[] chunks = extra.Split(new[] { ';', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string chunk in chunks)
            {
                string[] sub = chunk.Split(',');
                string pending = null;
                foreach (string part in sub)
                {
                    string p = part.Trim();
                    if (p.Length == 0) continue;
                    if (p.IndexOf('=') > 0)
                    {
                        if (!string.IsNullOrEmpty(pending))
                        {
                            int eqp = pending.IndexOf('=');
                            list.Add(new KeyValuePair<string, string>(pending.Substring(0, eqp).Trim(), pending.Substring(eqp + 1).Trim()));
                        }
                        pending = p;
                    }
                    else if (!string.IsNullOrEmpty(pending))
                    {
                        pending = pending + "," + p;
                    }
                }
                if (!string.IsNullOrEmpty(pending))
                {
                    int eqp = pending.IndexOf('=');
                    list.Add(new KeyValuePair<string, string>(pending.Substring(0, eqp).Trim(), pending.Substring(eqp + 1).Trim()));
                }
            }
            return list;
        }

        public static LauncherConfig LoadConfig()
        {
            var m = ReadSettingsMap();
            var cfg = new LauncherConfig();

            string lang = Get(m, "GARUDA_MENU_LANGUAGE", LauncherConfig.DefaultLanguage).Trim().ToLowerInvariant();
            cfg.Language = lang == "en" || lang == "id" ? lang : LauncherConfig.DefaultLanguage;
            bool hasLauncherProfile = m.ContainsKey("GARUDA_LAUNCHER_RES_MODE");
            cfg.Console = (Get(m, "GARUDA_MENU_CONSOLE", "series-s").ToLowerInvariant() == "series-x") ? "series-x" : "series-s";
            string dlss = Get(m, "GARUDA_MENU_DLSS", "off").ToLowerInvariant();
            cfg.DlssMode = LauncherConfig.IsValidDlssMode(dlss) ? dlss : "off";

            string defaultResMode;
            if (cfg.Console == "series-s")
            {
                string sRes = Get(m, "GARUDA_MENU_S_RES", "1080");
                if (cfg.DlssMode == "off")
                    defaultResMode = (sRes == "720") ? "ss_720_nat" : "ss_1080_nat";
                else
                    defaultResMode = LauncherConfig.DlssModeToSeriesSResMode(cfg.DlssMode);
            }
            else
            {
                string xRes = Get(m, "GARUDA_MENU_RES", "1080");
                if (xRes == "1080to1440") defaultResMode = "sx_1080_1440";
                else if (xRes == "1440") defaultResMode = "sx_1440";
                else if (xRes == "4k") defaultResMode = "sx_4k";
                else defaultResMode = LauncherConfig.DlssModeToSeriesXResMode(cfg.DlssMode);
            }
            cfg.ResMode = hasLauncherProfile ? Get(m, "GARUDA_LAUNCHER_RES_MODE", defaultResMode) : defaultResMode;

            // Preserve "" ("Default") without coercing to "e"; fresh configs default to "auto".
            if (m.ContainsKey("GARUDA_DLSS_PRESET"))
            {
                string rawPreset = Get(m, "GARUDA_DLSS_PRESET", "auto").Trim().ToLowerInvariant();
                if (rawPreset == "default") rawPreset = "";
                cfg.DlssPreset = LauncherConfig.IsValidDlssPreset(rawPreset) ? rawPreset : "auto";
            }
            else
            {
                cfg.DlssPreset = "auto";
            }

            string fg = Get(m, "GARUDA_LAUNCHER_FG", Get(m, "GARUDA_MENU_FRAMEGEN", "0")).Trim();
            cfg.FgMode = (fg == "2" || fg == "3" || fg == "4" || fg == "5" || fg == "6") ? fg : "0";
            string fgt = Get(m, "GARUDA_LAUNCHER_FG_TYPE", Get(m, "GARUDA_MENU_FG_TYPE", "auto")).Trim().ToLowerInvariant();
            cfg.FgType = (fgt == "dlss" || fgt == "fsr" || fgt == "xess" || fgt == "fsr4" || fgt == "auto") ? fgt : "auto";
            string ups = Get(m, "GARUDA_LAUNCHER_UPSCALER", Get(m, "GARUDA_UPSCALER", "auto")).Trim().ToLowerInvariant();
            cfg.Upscaler = LauncherConfig.IsValidUpscaler(ups) ? ups : "auto";
            cfg.MfgUnlocker = GetBool(m, "GARUDA_MFG_UNLOCKER", false);
            cfg.FgHudless = GetBool(m, "GARUDA_FRAMEGEN_HUDLESS", true);

            string fps = Get(m, "GARUDA_LAUNCHER_FPS", Get(m, "GARUDA_MENU_FPS", "30")).Trim();
            cfg.FpsCap = LauncherConfig.IsValidFpsCap(fps) ? fps : "30";
            cfg.DisplayMode = GetBool(m, "GARUDA_FULLSCREEN", false) ? "borderless" : "windowed";
            string ghz = Get(m, "GARUDA_LAUNCHER_REFRESH", "auto").Trim().ToLowerInvariant();
            cfg.GameRefresh = (ghz == "120" || ghz == "60") ? ghz : "auto";
            cfg.Vsync = GetBool(m, "GARUDA_VSYNC", false);
            bool noTear = GetBool(m, "GARUDA_NO_TEARING", false)
                || (m.ContainsKey("GARUDA_TEARING") && !GetBool(m, "GARUDA_TEARING", true));
            cfg.AllowTearing = !noTear;
            string fm = Get(m, "GARUDA_FPS_MODE", "").Trim();
            if (fm == "1" || fm == "2" || fm == "3" || fm == "4")
                cfg.FpsOverlayMode = fm;
            else
                cfg.FpsOverlayMode = GetBool(m, "GARUDA_FPS_LINE", false) ? "2" : "3";
            cfg.ShowPanel = GetBool(m, "GARUDA_PANEL", false);
            cfg.AutoMinimizeOnPlay = GetBool(m, "GARUDA_LAUNCHER_AUTOMIN", true);

            string cfgVer = Get(m, "GARUDA_LAUNCHER_CFG_VER", "");
            bool isV8 = (cfgVer == "8");
            bool isV7 = (cfgVer == "7" || isV8);
            cfg.SyncPresentFg = isV8 && GetBool(m, "GARUDA_LAUNCHER_SYNC_PRESENT", false);
            if (isV7)
            {
                cfg.Ambient = Get(m, "GARUDA_AMBIENT", "auto");
                cfg.AmbientAir = Get(m, "GARUDA_AMBIENT_AIR", "auto");
                cfg.ShadowLift = Get(m, "GARUDA_SHADOW_LIFT", "auto");
                cfg.WaterLightMode = m.ContainsKey("GARUDA_WATER_LIGHT") ? (GetBool(m, "GARUDA_WATER_LIGHT", true) ? "1" : "0") : "auto";
                cfg.AmbientSpecularMode = m.ContainsKey("GARUDA_AMBIENT_SPECULAR") ? (GetBool(m, "GARUDA_AMBIENT_SPECULAR", false) ? "1" : "0") : "auto";
                cfg.EarlyDepthMode = m.ContainsKey("GARUDA_EARLY_DEPTH") ? (GetBool(m, "GARUDA_EARLY_DEPTH", true) ? "1" : "0") : "auto";
                cfg.ProbeNeutral = Get(m, "GARUDA_PROBE_NEUTRAL", "") == "0.3";
                string lo = Get(m, "GARUDA_LEAVE_OUT", "").ToLowerInvariant();
                if (string.IsNullOrWhiteSpace(lo)) cfg.LeaveOutMode = "none";
                else if (lo.IndexOf("02384a60fda6f2d0") >= 0) cfg.LeaveOutMode = "default";
                else cfg.LeaveOutMode = "facefix";

                cfg.PerfMode = (Get(m, "GARUDA_LAUNCHER_PERF_MODE", "auto") == "custom") ? "custom" : "auto";
                cfg.TextureRoomPct = Get(m, "GARUDA_LAUNCHER_TEX_ROOM", "auto");
                cfg.CardWindowsMb = Get(m, "GARUDA_LAUNCHER_WIN_MB", "auto");
                cfg.TextureSoftMb = Get(m, "GARUDA_LAUNCHER_TEX_SOFT_MB", "auto");
                cfg.PageBuffers = Get(m, "GARUDA_LAUNCHER_PAGE_BUFFERS", "auto");
                cfg.DstoragePriority = Get(m, "GARUDA_LAUNCHER_DSTORAGE_PRIO", "auto");
                cfg.FastCores = Get(m, "GARUDA_LAUNCHER_FAST_CORES", "auto");
                cfg.ThinListsMode = Get(m, "GARUDA_LAUNCHER_THIN", "auto");
                cfg.SoftViewsMode = Get(m, "GARUDA_LAUNCHER_SOFT_VIEWS", "auto");
                cfg.WaitResidentMode = Get(m, "GARUDA_LAUNCHER_WAIT_RES", "auto");
                cfg.IndirectMergeMode = Get(m, "GARUDA_LAUNCHER_IND_MERGE", "auto");
                cfg.CardStepsMode = Get(m, "GARUDA_LAUNCHER_CARD_STEPS", "auto");
                cfg.TexNoWaitMode = Get(m, "GARUDA_LAUNCHER_TEX_NOWAIT", "auto");
                cfg.TexCatchupMode = Get(m, "GARUDA_LAUNCHER_TEX_CATCHUP", "auto");
                cfg.NarrowBarriersMode = Get(m, "GARUDA_LAUNCHER_NARROW_BARRIERS", "auto");
                cfg.SubrenderWorkers = LauncherConfig.NormalizeSubrenderWorkers(Get(m, "GARUDA_LAUNCHER_SUBRENDER", Get(m, "GARUDA_RECORD_THREADS", "auto")));
                cfg.HighPriority = GetBool(m, "GARUDA_LAUNCHER_HIGH_PRIO", false);
                cfg.AdapterName = Get(m, "GARUDA_LAUNCHER_ADAPTER", "");
                cfg.ExtraOverrides = Get(m, "GARUDA_LAUNCHER_EXTRA", "");
            }
            else
            {
                // Migrate pre-v7 configs cleanly to Engine Default (Auto)
                cfg.ResetVisualsToEngineDefault();
                cfg.ResetPerfToEngineDefault();
                cfg.FgHudless = true;
                cfg.SyncPresentFg = false;
                cfg.ExtraOverrides = Get(m, "GARUDA_LAUNCHER_EXTRA", "");
                cfg.AdapterName = Get(m, "GARUDA_ADAPTER", "");
            }

            cfg.WeatherFix = GetBool(m, "GARUDA_WEATHER_FIX", true);
            cfg.ParachuteGuard = GetBool(m, "GARUDA_PARACHUTE_GUARD", true);
            cfg.RainFix = GetBool(m, "GARUDA_RAIN_FIX", true);
            { string rs; cfg.RainStrength = m.TryGetValue("GARUDA_RAIN_STRENGTH", out rs) && (rs == "game" || rs == "clear" || rs == "heavy") ? rs : "clear"; }
            cfg.SyncAfterGuard = GetBool(m, "GARUDA_SYNC_AFTER_GUARD", false);
            cfg.FgFenceCap = GetBool(m, "GARUDA_FG_FENCE_CAP", false);
            cfg.SdlDirectInput = GetBool(m, "GARUDA_SDL_DIRECTINPUT", false);
            string ovl = Get(m, "GARUDA_OVERLAY_THEME", "").Trim().ToLowerInvariant();
            cfg.OverlayTheme = (ovl == "ember" || ovl == "whiskey" || ovl == "obsidian" || ovl == "zinc" || ovl == "ink" || ovl == "paper" || ovl == "chalk") ? ovl : "";
            cfg.LauncherPalette = ThemePalette.Normalize(Get(m, "GARUDA_LAUNCHER_PALETTE", "garuda"));
            cfg.LauncherSplash = GetBool(m, "GARUDA_LAUNCHER_SPLASH", true);
            string atd = Get(m, "GARUDA_AMER_TEXTURE_DETAIL", "full").Trim().ToLowerInvariant();
            cfg.AmerTextureDetail = (atd == "1" || atd == "2") ? atd : "full";
            // Default: every pipeline made at load on PCs with the RAM for it (about 16.5 GB for the engine);
            // the stall audit found the in-play waits gone with it (G5/G6/G10/G11: 0 waits).
            cfg.DlssRr = GetBool(m, "GARUDA_DLSS_RR", false);
            cfg.SubtitleLang = Get(m, "GARUDA_SUBTITLE_LANG", LauncherConfig.DefaultSubtitleLanguage).Trim().ToLowerInvariant() == "id"
                ? "id" : LauncherConfig.DefaultSubtitleLanguage;
            string pr = Get(m, "GARUDA_PROMPTS", "playstation").Trim().ToLowerInvariant();
            cfg.Prompts = (pr == "xbox" || pr == "auto" || pr == "keys") ? pr : "playstation";
            string apm = Get(m, "GARUDA_AMER_PIPELINES", AmerBackend.DefaultPipelineMode()).Trim().ToLowerInvariant();
            cfg.AmerPipelineMode = (apm == "all") ? "all" : "drawn";
            if (cfg.SubrenderWorkers == "auto" && m.ContainsKey("GARUDA_RECORD_THREADS"))
                cfg.SubrenderWorkers = LauncherConfig.NormalizeSubrenderWorkers(Get(m, "GARUDA_RECORD_THREADS", "auto"));

            string cm = Get(m, "GARUDA_CONTROLS", "").Trim().ToLowerInvariant();
            cfg.ControlsMode = (cm == "gamepad" || cm == "keyboard" || cm == "dualsense") ? cm : "auto";
            cfg.MnkEnabled = GetBool(m, "GARUDA_MNK", true);
            cfg.MouseCapture = GetBool(m, "GARUDA_MOUSE_CAPTURE", true);
            cfg.MouseInvertY = GetBool(m, "GARUDA_MOUSE_INVERT_Y", false);
            cfg.ImeEnglish = GetBool(m, "GARUDA_IME_ENGLISH", true);
            cfg.SaveLog = GetBool(m, "GARUDA_LAUNCHER_SAVE_LOG", false);

            cfg.GameDir = DetectGameDir();
            var runners = FindRunners();
            string savedRunner = Get(m, "GARUDA_LAUNCHER_RUNNER", "");
            bool isStaleCandidate = savedRunner.IndexOf("garuda-opt-", StringComparison.OrdinalIgnoreCase) >= 0
                || savedRunner.IndexOf("garuda-w", StringComparison.OrdinalIgnoreCase) >= 0
                || IsLauncherExe(savedRunner);
            if (isV7 && !isStaleCandidate && !string.IsNullOrEmpty(savedRunner) && File.Exists(savedRunner))
                cfg.RunnerPath = savedRunner;
            else
                cfg.RunnerPath = runners.Count > 0 ? runners[0] : DefaultReleaseRunner();
            cfg.EngineChoice = Get(m, "GARUDA_ENGINE_CHOICE", "garuda").Trim().ToLowerInvariant();
            if (cfg.EngineChoice != "larp") cfg.EngineChoice = "garuda";
            cfg.LarpRunnerPath = Get(m, "GARUDA_LARP_RUNNER", "").Trim();
            if (string.IsNullOrEmpty(cfg.LarpRunnerPath) || !File.Exists(cfg.LarpRunnerPath))
                cfg.LarpRunnerPath = AmerBackend.FindLarpRunner(cfg.LarpRunnerPath) ?? "";

            string amerRunner = AmerBackend.FindRunner(Get(m, AmerBackend.RunnerKey, ""));
            if (cfg.EngineChoice == "larp" && !string.IsNullOrEmpty(cfg.LarpRunnerPath) && File.Exists(cfg.LarpRunnerPath))
                cfg.RunnerPath = cfg.LarpRunnerPath;
            else
            {
                cfg.RunnerPath = amerRunner ?? DefaultReleaseRunner();
                if (AmerBackend.IsLarpEngine(cfg.RunnerPath))
                {
                    cfg.EngineChoice = "larp";
                    if (string.IsNullOrEmpty(cfg.LarpRunnerPath)) cfg.LarpRunnerPath = cfg.RunnerPath;
                }
            }

            // Mods (R1) & DLSS INT8 (M1-v2)
            cfg.ModsDisabled = GetBool(m, "GARUDA_NO_MODS", false);
            cfg.CustomModsDir = Get(m, "GARUDA_MODS_DIR", "").Trim();
            cfg.CustomCacheDir = Get(m, "GARUDA_CACHE_DIR", "").Trim();
            cfg.LarpCustomCacheDir = Get(m, "GARUDA_LARP_CACHE_DIR", "").Trim();
            cfg.MusicApp = Get(m, "GARUDA_MUSIC_APP", "all").Trim().ToLowerInvariant();
            if (cfg.MusicApp != "all" && cfg.MusicApp != "spotify" && cfg.MusicApp != "apple" && cfg.MusicApp != "ytmusic" && cfg.MusicApp != "off")
                cfg.MusicApp = "all";
            cfg.MusicRadio = Get(m, "GARUDA_MUSIC_RADIO", "ytmusic").Trim().ToLowerInvariant();
            if (cfg.MusicRadio != "spotify" && cfg.MusicRadio != "apple" && cfg.MusicRadio != "ytmusic")
                cfg.MusicRadio = "ytmusic";
            string int8 = Get(m, "GARUDA_DLSS_INT8", "off").Trim().ToLowerInvariant();
            cfg.DlssInt8 = LauncherConfig.IsValidDlssInt8(int8) ? int8 : "off";
            cfg.Ps5Pro = GetBool(m, "GARUDA_PS5PRO", false);
            cfg.OwnUltimateEdition = GetBool(m, "GARUDA_OWNED_ULTIMATE", false);
            cfg.OwnViceCityPack = GetBool(m, "GARUDA_OWNED_VICECITY", false);

            // Stage P4 Opt-In Diagnostics (all default OFF)
            cfg.DiagPassTiming = GetBool(m, "GARUDA_LAUNCHER_DIAG_PASS", false);
            cfg.DiagQueueGaps = GetBool(m, "GARUDA_LAUNCHER_DIAG_GAPS", false);
            cfg.DiagResidencyTrace = GetBool(m, "GARUDA_LAUNCHER_DIAG_RES", false);
            cfg.DiagBarrierStats = GetBool(m, "GARUDA_LAUNCHER_DIAG_BAR", false);
            cfg.DiagTimerLog = GetBool(m, "GARUDA_LAUNCHER_DIAG_TIMER", false);
            cfg.DiagBenchCsv = GetBool(m, "GARUDA_LAUNCHER_DIAG_CSV", false);
            cfg.DiagHitchMs = Get(m, "GARUDA_LAUNCHER_DIAG_HITCH_MS", "65").Trim();
            cfg.DiagDredMode = Get(m, "GARUDA_LAUNCHER_DIAG_DRED", "off").Trim().ToLowerInvariant();
            cfg.DiagStallSecs = Get(m, "GARUDA_LAUNCHER_DIAG_STALL_SECS", "20").Trim();

            // First-Person View (R2), Post-Processing / Screen Effects (R3), and World Sliders from <data_dir>\7952987A\settings.ini
            TitleSettingsIni.LoadInto(cfg);
            if (!File.Exists(Paths.TitleSettingsFile))
            {
                if (m.ContainsKey("GARUDA_DRAW_SCALE"))
                    cfg.DrawScale = LauncherConfig.NormalizeWorldScale(Get(m, "GARUDA_DRAW_SCALE", "default"), 0.2, 1.5);
                if (m.ContainsKey("GARUDA_CROWD_DENSITY"))
                    cfg.CrowdDensity = LauncherConfig.NormalizeWorldScale(Get(m, "GARUDA_CROWD_DENSITY", "default"), 0.0, 1.5);
                if (m.ContainsKey("GARUDA_TRAFFIC_DENSITY"))
                    cfg.TrafficDensity = LauncherConfig.NormalizeWorldScale(Get(m, "GARUDA_TRAFFIC_DENSITY", "default"), 0.0, 1.5);
            }

            cfg.NormalizeState();

            // Active v7 migration: prune stale polluted keys immediately if an older settings file exists
            if (!isV7 && File.Exists(Paths.SettingsFile))
            {
                SaveConfig(cfg);
            }
            return cfg;
        }

        public static void SaveConfig(LauncherConfig cfg, GamepadLayoutConfig padLayout = null)
        {
            cfg.NormalizeState();
            string iR, oR, sT, cliRes;
            cfg.GetResolutionInfo(out iR, out oR, out sT, out cliRes);
            bool ss1080 = (cfg.Console == "series-s") && (cfg.ResMode == "ss_1080_nat" || cfg.ResMode == "ss_1080_dlaa");
            string sResVal = "720";
            if (cfg.Console == "series-s")
            {
                if (ss1080) sResVal = "1080";
                else if (cfg.ResMode == "ss_626_dlss") sResVal = "626";
                else if (cfg.ResMode == "ss_540_dlss") sResVal = "540";
                else if (cfg.ResMode == "ss_360_dlss") sResVal = "360";
                else sResVal = "720";
            }

            var upd = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var rem = new HashSet<string>(StaleEngineKeys, StringComparer.OrdinalIgnoreCase);

            // Core launcher & menu metadata
            upd["GARUDA_LAUNCHER_CFG_VER"] = "8";
            upd["GARUDA_MENU_LANGUAGE"] = cfg.Language;
            upd["GARUDA_MENU_CONSOLE"] = cfg.Console;
            upd["GARUDA_MENU_RES"] = string.IsNullOrEmpty(cliRes) ? "1080" : cliRes;
            upd["GARUDA_MENU_S_RES"] = sResVal;
            if (ss1080 || (cfg.Console == "series-x" && cliRes == "1080"))
                upd["GARUDA_NATIVE_1080P"] = "1";
            upd["GARUDA_LAUNCHER_RES_MODE"] = cfg.ResMode;
            upd["GARUDA_LAUNCHER_UPSCALER"] = cfg.Upscaler;
            if (cfg.Upscaler != "auto")
                upd["GARUDA_UPSCALER"] = cfg.Upscaler;
            if (cfg.Upscaler == "xess")
                upd["GARUDA_XESS"] = "1";
            upd["GARUDA_MENU_DLSS"] = cfg.DlssMode;
            upd["GARUDA_DLSS_PRESET"] = cfg.DlssPreset;
            upd["GARUDA_MENU_FRAMEGEN"] = cfg.FgMode;
            upd["GARUDA_LAUNCHER_FG"] = cfg.FgMode;
            upd["GARUDA_MENU_FG_TYPE"] = cfg.FgType;
            upd["GARUDA_LAUNCHER_FG_TYPE"] = cfg.FgType;
            bool allowMfg = cfg.MfgUnlocker && LauncherConfig.IsMfgSupportedForBackend(cfg.FgType);
            upd["GARUDA_MFG_UNLOCKER"] = allowMfg ? "1" : "0";
            upd["GARUDA_FRAMEGEN_HUDLESS"] = cfg.FgHudless ? "1" : "0";
            upd["GARUDA_LAUNCHER_SYNC_PRESENT"] = cfg.SyncPresentFg ? "1" : "0";
            if (cfg.FgMode != "0")
            {
                upd["GARUDA_PRESENT_QUEUE"] = cfg.SyncPresentFg ? "0" : "1";
                if (cfg.FgType == "xess")
                    upd["GARUDA_XESS_FG"] = cfg.FgMode;
            }

            upd["GARUDA_MENU_FPS"] = cfg.FpsCap;
            upd["GARUDA_LAUNCHER_FPS"] = cfg.FpsCap;
            upd["GARUDA_FULLSCREEN"] = (cfg.DisplayMode == "borderless") ? "1" : "";
            upd["GARUDA_LAUNCHER_REFRESH"] = cfg.GameRefresh;
            if (cfg.Vsync)
                upd["GARUDA_VSYNC"] = "1";
            if (!cfg.AllowTearing)
            {
                upd["GARUDA_NO_TEARING"] = "1";
                upd["GARUDA_TEARING"] = "0";
            }
            upd["GARUDA_WEATHER_FIX"] = cfg.WeatherFix ? "1" : "0";
            upd["GARUDA_PARACHUTE_GUARD"] = cfg.ParachuteGuard ? "1" : "0";
            upd["GARUDA_RAIN_FIX"] = cfg.RainFix ? "1" : "0";
            upd["GARUDA_RAIN_STRENGTH"] = cfg.RainStrength ?? "clear";
            upd["GARUDA_AMER_TEXTURE_DETAIL"] = cfg.AmerTextureDetail;
            upd["GARUDA_AMER_PIPELINES"] = cfg.AmerPipelineMode;
            upd["GARUDA_DLSS_RR"] = cfg.DlssRr ? "1" : "0";
            upd["GARUDA_PS5PRO"] = cfg.Ps5Pro ? "1" : "0";
            upd["GARUDA_OWNED_ULTIMATE"] = cfg.OwnUltimateEdition ? "1" : "0";
            upd["GARUDA_OWNED_VICECITY"] = cfg.OwnViceCityPack ? "1" : "0";
            upd["GARUDA_SYNC_AFTER_GUARD"] = cfg.SyncAfterGuard ? "1" : "0";
            upd["GARUDA_FG_FENCE_CAP"] = cfg.FgFenceCap ? "1" : "0";
            upd["GARUDA_SDL_DIRECTINPUT"] = cfg.SdlDirectInput ? "1" : "0";
            upd["GARUDA_OVERLAY_THEME"] = cfg.OverlayTheme ?? "";
            upd["GARUDA_LAUNCHER_PALETTE"] = ThemePalette.Normalize(cfg.LauncherPalette);
            upd["GARUDA_LAUNCHER_SPLASH"] = cfg.LauncherSplash ? "1" : "0";
            upd["GARUDA_SUBTITLE_LANG"] = cfg.SubtitleLang;
            upd["GARUDA_PROMPTS"] = cfg.Prompts;
            if (cfg.DrawScale != "default")
                upd["GARUDA_DRAW_SCALE"] = cfg.DrawScale;
            if (cfg.CrowdDensity != "default")
                upd["GARUDA_CROWD_DENSITY"] = cfg.CrowdDensity;
            if (cfg.TrafficDensity != "default")
                upd["GARUDA_TRAFFIC_DENSITY"] = cfg.TrafficDensity;
            string fm = (cfg.FpsOverlayMode == "1" || cfg.FpsOverlayMode == "2" || cfg.FpsOverlayMode == "3" || cfg.FpsOverlayMode == "4") ? cfg.FpsOverlayMode : "3";
            upd["GARUDA_FPS_MODE"] = fm;
            upd["GARUDA_FPS_LINE"] = (fm == "3") ? "0" : "1";
            upd["GARUDA_PANEL"] = cfg.ShowPanel ? "1" : "0";
            upd["GARUDA_LAUNCHER_AUTOMIN"] = cfg.AutoMinimizeOnPlay ? "1" : "0";

            // Input (needed by gameinput.rs / lifecycle.rs)
            if (cfg.ControlsMode != "auto") upd["GARUDA_CONTROLS"] = cfg.ControlsMode;
            GamepadLayoutConfig effectivePad = padLayout ?? GamepadLayoutConfig.Load();
            if (effectivePad != null && effectivePad.UseCustomPadButtons)
            {
                string padEnv = effectivePad.FormatPadButtonsEnv();
                if (!string.IsNullOrEmpty(padEnv)) upd["GARUDA_PAD_BUTTONS"] = padEnv;
            }
            upd["GARUDA_MNK"] = cfg.MnkEnabled ? "1" : "0";
            upd["GARUDA_MOUSE_CAPTURE"] = cfg.MouseCapture ? "1" : "0";
            if (cfg.MouseInvertY) upd["GARUDA_MOUSE_INVERT_Y"] = "1";
            upd["GARUDA_IME_ENGLISH"] = cfg.ImeEnglish ? "1" : "0";

            // Visual overrides: ONLY write if non-auto
            if (cfg.Ambient != "auto") upd["GARUDA_AMBIENT"] = cfg.Ambient;
            if (cfg.AmbientAir != "auto") upd["GARUDA_AMBIENT_AIR"] = cfg.AmbientAir;
            if (cfg.ShadowLift != "auto") upd["GARUDA_SHADOW_LIFT"] = cfg.ShadowLift;
            if (cfg.WaterLightMode != "auto") upd["GARUDA_WATER_LIGHT"] = cfg.WaterLightMode;
            if (cfg.AmbientSpecularMode != "auto") upd["GARUDA_AMBIENT_SPECULAR"] = cfg.AmbientSpecularMode;
            if (cfg.EarlyDepthMode != "auto") upd["GARUDA_EARLY_DEPTH"] = cfg.EarlyDepthMode;
            if (cfg.ProbeNeutral) upd["GARUDA_PROBE_NEUTRAL"] = "0.3";
            if (cfg.LeaveOutMode != "none") upd["GARUDA_LEAVE_OUT"] = GetLeaveOutValue(cfg.LeaveOutMode);

            // Performance & Streaming: store launcher state, and write engine keys ONLY in custom mode when non-auto
            upd["GARUDA_LAUNCHER_PERF_MODE"] = cfg.PerfMode;
            upd["GARUDA_LAUNCHER_TEX_ROOM"] = cfg.TextureRoomPct;
            upd["GARUDA_LAUNCHER_WIN_MB"] = cfg.CardWindowsMb;
            upd["GARUDA_LAUNCHER_TEX_SOFT_MB"] = cfg.TextureSoftMb;
            upd["GARUDA_LAUNCHER_PAGE_BUFFERS"] = cfg.PageBuffers;
            upd["GARUDA_LAUNCHER_DSTORAGE_PRIO"] = cfg.DstoragePriority;
            upd["GARUDA_LAUNCHER_FAST_CORES"] = cfg.FastCores;
            upd["GARUDA_LAUNCHER_THIN"] = cfg.ThinListsMode;
            upd["GARUDA_LAUNCHER_SOFT_VIEWS"] = cfg.SoftViewsMode;
            upd["GARUDA_LAUNCHER_WAIT_RES"] = cfg.WaitResidentMode;
            upd["GARUDA_LAUNCHER_IND_MERGE"] = cfg.IndirectMergeMode;
            upd["GARUDA_LAUNCHER_CARD_STEPS"] = cfg.CardStepsMode;
            upd["GARUDA_LAUNCHER_TEX_NOWAIT"] = cfg.TexNoWaitMode;
            upd["GARUDA_LAUNCHER_TEX_CATCHUP"] = cfg.TexCatchupMode;
            upd["GARUDA_LAUNCHER_NARROW_BARRIERS"] = cfg.NarrowBarriersMode;
            upd["GARUDA_LAUNCHER_SUBRENDER"] = cfg.SubrenderWorkers;
            upd["GARUDA_LAUNCHER_HIGH_PRIO"] = cfg.HighPriority ? "1" : "0";
            if (cfg.SubrenderWorkers != "auto")
                upd["GARUDA_RECORD_THREADS"] = cfg.SubrenderWorkers;

            if (cfg.PerfMode == "custom")
            {
                if (cfg.TextureRoomPct != "auto") upd["GARUDA_TEXTURE_ROOM_PERCENT"] = cfg.TextureRoomPct;
                if (cfg.CardWindowsMb != "auto") upd["GARUDA_CARD_WINDOWS_MB"] = cfg.CardWindowsMb;
                if (cfg.TextureSoftMb != "auto") upd["GARUDA_TEXTURE_SOFT_MB"] = cfg.TextureSoftMb;
                if (cfg.PageBuffers != "auto") upd["GARUDA_PAGE_BUFFERS"] = cfg.PageBuffers;
                if (cfg.DstoragePriority != "auto") upd["GARUDA_DSTORAGE_PRIORITY"] = cfg.DstoragePriority;
                if (cfg.FastCores != "auto") upd["GARUDA_FAST_CORES"] = cfg.FastCores;
                if (cfg.ThinListsMode != "auto") upd["GARUDA_THIN"] = cfg.ThinListsMode;
                if (cfg.SoftViewsMode != "auto") upd["GARUDA_SOFT_VIEWS"] = cfg.SoftViewsMode;
                if (cfg.WaitResidentMode != "auto") upd["GARUDA_WAIT_RESIDENT"] = cfg.WaitResidentMode;
                if (cfg.IndirectMergeMode != "auto") upd["GARUDA_INDIRECT_MERGE"] = cfg.IndirectMergeMode;
                if (cfg.CardStepsMode != "auto") upd["GARUDA_CARD_STEPS"] = cfg.CardStepsMode;
                if (cfg.TexNoWaitMode != "auto") upd["GARUDA_TEXTURE_NO_WAIT"] = cfg.TexNoWaitMode;
                if (cfg.TexCatchupMode != "auto") upd["GARUDA_TEXTURE_CATCHUP"] = cfg.TexCatchupMode;
                if (cfg.NarrowBarriersMode != "auto") upd["GARUDA_NARROW_BARRIERS"] = cfg.NarrowBarriersMode;
            }

            if (!string.IsNullOrWhiteSpace(cfg.AdapterName))
                upd["GARUDA_ADAPTER"] = cfg.AdapterName;
            upd["GARUDA_LAUNCHER_ADAPTER"] = cfg.AdapterName ?? "";
            upd["GARUDA_LAUNCHER_SAVE_LOG"] = cfg.SaveLog ? "1" : "0";
            upd["GARUDA_LAUNCHER_EXTRA"] = cfg.ExtraOverrides ?? "";
            if (AmerBackend.IsAmer(cfg.RunnerPath))
                upd[AmerBackend.RunnerKey] = cfg.RunnerPath;
            else if (!string.IsNullOrEmpty(cfg.RunnerPath) && !IsLauncherExe(cfg.RunnerPath))
                upd["GARUDA_LAUNCHER_RUNNER"] = cfg.RunnerPath;

            // Mods (R1)
            if (cfg.ModsDisabled)
                upd["GARUDA_NO_MODS"] = "1";
            else
                rem.Add("GARUDA_NO_MODS");

            if (!string.IsNullOrWhiteSpace(cfg.CustomModsDir))
                upd["GARUDA_MODS_DIR"] = cfg.CustomModsDir.Trim();
            else
                rem.Add("GARUDA_MODS_DIR");

            if (!string.IsNullOrWhiteSpace(cfg.CustomCacheDir))
                upd["GARUDA_CACHE_DIR"] = cfg.CustomCacheDir.Trim();
            else
                rem.Add("GARUDA_CACHE_DIR");

            if (!string.IsNullOrWhiteSpace(cfg.LarpCustomCacheDir))
                upd["GARUDA_LARP_CACHE_DIR"] = cfg.LarpCustomCacheDir.Trim();
            else
                rem.Add("GARUDA_LARP_CACHE_DIR");

            if (cfg.EngineChoice == "larp") upd["GARUDA_ENGINE_CHOICE"] = "larp";
            else rem.Add("GARUDA_ENGINE_CHOICE");

            if (!string.IsNullOrWhiteSpace(cfg.LarpRunnerPath))
                upd["GARUDA_LARP_RUNNER"] = cfg.LarpRunnerPath.Trim();
            else
                rem.Add("GARUDA_LARP_RUNNER");

            if (cfg.MusicApp != "all") upd["GARUDA_MUSIC_APP"] = cfg.MusicApp;
            else rem.Add("GARUDA_MUSIC_APP");

            if (cfg.MusicRadio != "ytmusic") upd["GARUDA_MUSIC_RADIO"] = cfg.MusicRadio;
            else rem.Add("GARUDA_MUSIC_RADIO");

            if (cfg.DlssInt8 != "off")
                upd["GARUDA_DLSS_INT8"] = cfg.DlssInt8;
            else
                rem.Add("GARUDA_DLSS_INT8");

            // Stage P4 Opt-In Diagnostics (persist launcher state; write engine vars only when non-default)
            upd["GARUDA_LAUNCHER_DIAG_PASS"] = cfg.DiagPassTiming ? "1" : "0";
            upd["GARUDA_LAUNCHER_DIAG_GAPS"] = cfg.DiagQueueGaps ? "1" : "0";
            upd["GARUDA_LAUNCHER_DIAG_RES"] = cfg.DiagResidencyTrace ? "1" : "0";
            upd["GARUDA_LAUNCHER_DIAG_BAR"] = cfg.DiagBarrierStats ? "1" : "0";
            upd["GARUDA_LAUNCHER_DIAG_TIMER"] = cfg.DiagTimerLog ? "1" : "0";
            upd["GARUDA_LAUNCHER_DIAG_CSV"] = cfg.DiagBenchCsv ? "1" : "0";
            upd["GARUDA_LAUNCHER_DIAG_HITCH_MS"] = cfg.DiagHitchMs;
            upd["GARUDA_LAUNCHER_DIAG_DRED"] = cfg.DiagDredMode;
            upd["GARUDA_LAUNCHER_DIAG_STALL_SECS"] = cfg.DiagStallSecs;
            if (cfg.DiagPassTiming) upd["GARUDA_PASS_TIMING"] = "1";
            if (cfg.DiagQueueGaps) upd["GARUDA_QUEUE_GAPS"] = "1";
            if (cfg.DiagResidencyTrace) upd["GARUDA_RESIDENCY_TRACE"] = "1";
            if (cfg.DiagBarrierStats) upd["GARUDA_BARRIER_STATS"] = "1";
            if (cfg.DiagTimerLog) upd["GARUDA_TIMER_LOG"] = "1";
            if (cfg.DiagHitchMs != "65") upd["GARUDA_HITCH_MS"] = cfg.DiagHitchMs;
            if (cfg.DiagDredMode != "off") upd["GARUDA_D3D12_DRED"] = cfg.DiagDredMode;
            if (cfg.DiagStallSecs != "20") upd["GARUDA_STALL_SECS"] = cfg.DiagStallSecs;

            // Preserve any explicit ExtraOverrides keys from pruning
            foreach (var kv in ParseExtraOverrides(cfg.ExtraOverrides))
            {
                rem.Remove(kv.Key);
            }

            WriteSettingsKeys(upd, rem);
            TitleSettingsIni.SaveFrom(cfg);
            if (!string.IsNullOrEmpty(cfg.GameDir) && File.Exists(Path.Combine(cfg.GameDir, "game_scarlett_master.exe")))
                SaveGameDir(cfg.GameDir);
        }

        public static string RunQuickCmd(string file, string args, int timeoutMs)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = file,
                    Arguments = args,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8
                };
                using (var p = Process.Start(psi))
                {
                    if (p == null) return "";
                    string o = p.StandardOutput.ReadToEnd();
                    if (!p.WaitForExit(timeoutMs)) { try { p.Kill(); } catch { } }
                    return o.Trim();
                }
            }
            catch { return ""; }
        }

        // ---- NVIDIA shader heap (driver profile) ----------------------------------------------------
        // VODKA-based engines (vodka.exe, garuda.exe 2.x) put NVIDIA's shader heap bit (setting 0x001ABC0F |= 0x40000000)
        // into their own driver profile with `nvprofile`: exit 0 set, 1 failed, 2 needs administrator rights (= the bit
        // is missing), 3 nothing to do (not NVIDIA). The driver's compiled shaders depend on that bit: on 2026-12-17 the
        // driver database was rewritten at boot without it, and the next start recompiled all ~97k pipelines at ~8/s
        // (hours) instead of loading them from the warm cache in ~100 s. So every start checks it first.

        /// <summary>The runner has VODKA's `nvprofile` command (vodka.exe, Garuda's build from version 2 on).</summary>
        public static bool HasVodkaNvProfile(string runner)
        {
            return !string.IsNullOrEmpty(runner) && !IsLauncherExe(runner) && File.Exists(runner)
                && AmerBackend.ReadsBindingsIni(runner);
        }

        /// <summary>Runs `nvprofile` as the user (it writes nothing without administrator rights) and returns its exit
        /// code, -1 when it could not be run; <paramref name="text"/> gets its "NVIDIA driver profile" line.</summary>
        public static int NvProfileExitCode(string runner, int timeoutMs, out string text)
        {
            text = "";
            try
            {
                var psi = new ProcessStartInfo(runner, "nvprofile")
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8,
                    WorkingDirectory = Path.GetDirectoryName(runner)
                };
                using (var p = Process.Start(psi))
                {
                    if (p == null) return -1;
                    var outTask = p.StandardOutput.ReadToEndAsync();
                    var errTask = p.StandardError.ReadToEndAsync();
                    if (!p.WaitForExit(timeoutMs)) { try { p.Kill(); } catch { } return -1; }
                    p.WaitForExit();
                    string all = outTask.Result + "\n" + errTask.Result;
                    foreach (string line in all.Split('\n'))
                        if (line.IndexOf("NVIDIA driver profile", StringComparison.OrdinalIgnoreCase) >= 0) { text = line.Trim(); break; }
                    return p.ExitCode;
                }
            }
            catch { return -1; }
        }

        /// <summary>Runs `nvprofile` as administrator (one Windows UAC prompt), waits for it, then returns the code a
        /// plain check reports afterwards (0 = the bit is in the profile now).</summary>
        public static int RunNvProfileElevated(string runner, int timeoutMs)
        {
            try
            {
                var psi = new ProcessStartInfo(runner, "nvprofile")
                {
                    Verb = "runas",
                    UseShellExecute = true,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    WorkingDirectory = Path.GetDirectoryName(runner)
                };
                using (var p = Process.Start(psi)) { if (p != null) p.WaitForExit(timeoutMs); }
            }
            catch { }   // the UAC prompt was declined, or the start failed: the check below says so
            string text;
            return NvProfileExitCode(runner, 8000, out text);
        }

        public static SystemStatus ProbeSystem(string preferredRunner)
        {
            var st = new SystemStatus();
            st.Runners = FindRunners();

            // Streamline DLSS SDK
            string[] slCands = new[]
            {
                Path.Combine(Paths.GarudaAppData, @"nvidia-sdk\Streamline\bin\x64"),
                Path.Combine(Paths.RepoRoot, @"bin\dlss")
            };
            foreach (string s in slCands)
            {
                if (File.Exists(Path.Combine(s, "sl.interposer.dll"))) { st.StreamlineDir = s; break; }
            }

            // AMD FidelityFX FSR 3.1 SDK
            string[] fsrCands = new[]
            {
                Path.Combine(Paths.GarudaAppData, "amd-fidelityfx"),
                Path.Combine(Paths.RepoRoot, @"bin\fsr")
            };
            foreach (string f in fsrCands)
            {
                if (File.Exists(Path.Combine(f, "amd_fidelityfx_framegeneration_dx12.dll")) &&
                    File.Exists(Path.Combine(f, "amd_fidelityfx_loader_dx12.dll")))
                { st.FidelityFxDir = f; break; }
            }

            string r = (!string.IsNullOrEmpty(preferredRunner) && File.Exists(preferredRunner))
                ? preferredRunner
                : (st.Runners.Count > 0 ? st.Runners[0] : "");

            // Intel XeSS 3.0.2 SDK
            st.XeSSDir = FindXeSSDir(r);

            // NVIDIA shader heap via garuda nv-profile
            if (HasVodkaNvProfile(r))
            {
                string npText;
                int npCode = NvProfileExitCode(r, 4000, out npText);
                if (npCode == 0) st.NvHeapText = "0x40000000 (Active)";
                else if (npCode == 2) st.NvHeapText = "NOT SET - needs admin (pipelines would recompile)";
                else if (npCode == 3) st.NvHeapText = "n/a (not NVIDIA)";
                else st.NvHeapText = string.IsNullOrEmpty(npText) ? "unknown" : npText;
            }
            else if (!string.IsNullOrEmpty(r))
            {
                string np = RunQuickCmd(r, "nv-profile", 2500);
                if (np.IndexOf("2048 MiB", StringComparison.OrdinalIgnoreCase) >= 0) st.NvHeapText = "2048 MiB (Active)";
                else if (np.IndexOf("1024 MiB", StringComparison.OrdinalIgnoreCase) >= 0) st.NvHeapText = "1024 MiB (Active)";
                else if (np.IndexOf("512 MiB", StringComparison.OrdinalIgnoreCase) >= 0) st.NvHeapText = "512 MiB (default)";
                else if (!string.IsNullOrEmpty(np)) st.NvHeapText = np.Split('\n')[0].Trim();
            }

            DiagnosticsProbe.EnrichSystemStatus(st);
            return st;
        }

        public static string GetCacheDir(LauncherConfig cfg)
        {
            bool isLarp = cfg != null && (cfg.EngineChoice == "larp" || AmerBackend.IsLarpEngine(cfg.RunnerPath));
            if (isLarp)
            {
                if (!string.IsNullOrWhiteSpace(cfg.LarpCustomCacheDir))
                    return cfg.LarpCustomCacheDir.Trim().Trim('"');
                string envLarpCache = Environment.GetEnvironmentVariable("GARUDA_LARP_CACHE_DIR");
                if (!string.IsNullOrWhiteSpace(envLarpCache))
                    return envLarpCache.Trim().Trim('"');
                return AmerBackend.AutoDetectLarpCacheDir(!string.IsNullOrEmpty(cfg.LarpRunnerPath) ? cfg.LarpRunnerPath : cfg.RunnerPath);
            }
            if (cfg != null && !string.IsNullOrWhiteSpace(cfg.CustomCacheDir))
                return cfg.CustomCacheDir.Trim().Trim('"');
            string envCache = Environment.GetEnvironmentVariable("GARUDA_CACHE_DIR");
            if (!string.IsNullOrWhiteSpace(envCache))
                return envCache.Trim().Trim('"');
            if (cfg != null && AmerBackend.IsAmer(cfg.RunnerPath)) return AmerBackend.CacheDir(cfg.RunnerPath);
            string nvmeBase = @"F:\project_six\runtime";
            if (Directory.Exists(nvmeBase))
            {
                return (cfg != null && cfg.Console == "series-s")
                    ? Path.Combine(nvmeBase, "cache_manual_seriess")
                    : Path.Combine(nvmeBase, "cache_manual");
            }
            return Path.Combine(Paths.GarudaAppData, (cfg != null && cfg.Console == "series-s") ? "cache_seriess" : "cache");
        }

        public static void SetCustomCacheDirForActiveEngine(LauncherConfig cfg, string dir)
        {
            if (cfg == null) return;
            bool isLarp = cfg.EngineChoice == "larp" || AmerBackend.IsLarpEngine(cfg.RunnerPath);
            if (isLarp) cfg.LarpCustomCacheDir = (dir ?? "").Trim();
            else cfg.CustomCacheDir = (dir ?? "").Trim();
        }

        public static string GetLeaveOutValue(string mode)
        {
            if (mode == "none") return "";
            if (mode == "facefix") return "731a39171b568298";
            return "02384a60fda6f2d0,731a39171b568298";
        }

        private static string Quote(string s)
        {
            if (string.IsNullOrEmpty(s)) return "\"\"";
            if (s.IndexOfAny(new[] { ' ', '\t', '"', '&', '(', ')', '[', ']' }) >= 0)
                return "\"" + s.Replace("\"", "\\\"") + "\"";
            return s;
        }

        public static List<string> BuildArgs(LauncherConfig cfg, GamepadLayoutConfig padLayout = null)
        {
            if (AmerBackend.IsAmer(cfg.RunnerPath)) return AmerBackend.BuildArgs(cfg);
            cfg.NormalizeState();
            string iR, oR, sT, cliRes;
            cfg.GetResolutionInfo(out iR, out oR, out sT, out cliRes);
            var a = new List<string>();
            a.Add("play");
            a.Add(Path.Combine(cfg.GameDir ?? "", "game_scarlett_master.exe"));
            if (cfg.Console == "series-s") a.Add("--series-s");
            if (!string.IsNullOrEmpty(cliRes))
            {
                a.Add("--res"); a.Add(cliRes);
            }
            a.Add("--dlss"); a.Add(cfg.DlssMode);

            if (cfg.FgMode != "0")
            {
                a.Add("--framegen"); a.Add(cfg.FgMode);
                a.Add("--fg-type"); a.Add(cfg.FgType);
            }
            else
            {
                a.Add("--no-framegen-ready");
            }

            a.Add("--fps"); a.Add(cfg.FpsCap);

            Action<string, string> set = (k, v) => { a.Add("--set"); a.Add(k + "=" + v); };

            if (cfg.Console == "series-s")
            {
                string sRes = "720";
                if (cfg.ResMode == "ss_1080_nat" || cfg.ResMode == "ss_1080_dlaa") sRes = "1080";
                else if (cfg.ResMode == "ss_626_dlss") sRes = "626";
                else if (cfg.ResMode == "ss_540_dlss") sRes = "540";
                else if (cfg.ResMode == "ss_360_dlss") sRes = "360";
                set("GARUDA_MENU_S_RES", sRes);
            }
            else
            {
                set("GARUDA_MENU_CONSOLE", "series-x");
            }

            if (cfg.Upscaler != "auto")
                set("GARUDA_UPSCALER", cfg.Upscaler);
            if (cfg.Upscaler == "xess")
                set("GARUDA_XESS", "1");

            if (cfg.DlssMode != "off" && (cfg.Upscaler == "auto" || cfg.Upscaler == "dlss"))
                set("GARUDA_DLSS_PRESET", string.IsNullOrEmpty(cfg.DlssPreset) ? "default" : cfg.DlssPreset);

            string xessDirArg = FindXeSSDir(cfg.RunnerPath);
            if (!string.IsNullOrEmpty(xessDirArg))
                set("GARUDA_XESS_PATH", xessDirArg);

            set("GARUDA_MENU_LANGUAGE", cfg.Language);

            if (cfg.DisplayMode == "borderless") set("GARUDA_FULLSCREEN", "1");
            if (cfg.Vsync) set("GARUDA_VSYNC", "1");
            if (!cfg.AllowTearing)
            {
                set("GARUDA_NO_TEARING", "1");
                set("GARUDA_TEARING", "0");
            }
            if (cfg.WeatherFix) set("GARUDA_WEATHER_FIX", "1");

            if (cfg.FgMode != "0")
            {
                if (cfg.MfgUnlocker && LauncherConfig.IsMfgSupportedForBackend(cfg.FgType))
                    set("GARUDA_MFG_UNLOCKER", "1");
                if (cfg.FgType == "xess")
                    set("GARUDA_XESS_FG", cfg.FgMode);
                if (!cfg.FgHudless) set("GARUDA_FRAMEGEN_HUDLESS", "0");
                if (cfg.SyncPresentFg) set("GARUDA_PRESENT_QUEUE", "0");
                else set("GARUDA_PRESENT_QUEUE", "1");
            }

            string fm = (cfg.FpsOverlayMode == "1" || cfg.FpsOverlayMode == "2" || cfg.FpsOverlayMode == "3" || cfg.FpsOverlayMode == "4") ? cfg.FpsOverlayMode : "3";
            set("GARUDA_FPS_MODE", fm);
            set("GARUDA_FPS_LINE", (fm == "3") ? "0" : "1");
            if (cfg.ShowPanel) set("GARUDA_PANEL", "1");

            if (!string.IsNullOrWhiteSpace(cfg.AdapterName))
                set("GARUDA_ADAPTER", cfg.AdapterName);

            // Visual overrides (only when not Engine Default / auto)
            if (cfg.Ambient != "auto") set("GARUDA_AMBIENT", cfg.Ambient);
            if (cfg.AmbientAir != "auto") set("GARUDA_AMBIENT_AIR", cfg.AmbientAir);
            if (cfg.ShadowLift != "auto") set("GARUDA_SHADOW_LIFT", cfg.ShadowLift);
            if (cfg.WaterLightMode != "auto") set("GARUDA_WATER_LIGHT", cfg.WaterLightMode);
            if (cfg.AmbientSpecularMode != "auto") set("GARUDA_AMBIENT_SPECULAR", cfg.AmbientSpecularMode == "1" ? "1" : "");
            if (cfg.EarlyDepthMode != "auto") set("GARUDA_EARLY_DEPTH", cfg.EarlyDepthMode == "1" ? "1" : "0");
            if (cfg.ProbeNeutral) set("GARUDA_PROBE_NEUTRAL", "0.3");
            if (cfg.LeaveOutMode != "none") set("GARUDA_LEAVE_OUT", GetLeaveOutValue(cfg.LeaveOutMode));

            // Input
            if (cfg.ControlsMode != "auto") set("GARUDA_CONTROLS", cfg.ControlsMode);
            GamepadLayoutConfig effectivePad = padLayout ?? GamepadLayoutConfig.Load();
            if (effectivePad != null && effectivePad.UseCustomPadButtons)
            {
                string padEnv = effectivePad.FormatPadButtonsEnv();
                if (!string.IsNullOrEmpty(padEnv)) set("GARUDA_PAD_BUTTONS", padEnv);
            }
            set("GARUDA_MNK", cfg.MnkEnabled ? "1" : "0");
            set("GARUDA_MOUSE_CAPTURE", cfg.MouseCapture ? "1" : "0");
            if (cfg.MouseInvertY) set("GARUDA_MOUSE_INVERT_Y", "1");
            set("GARUDA_IME_ENGLISH", cfg.ImeEnglish ? "1" : "0");

            // Performance & Streaming overrides (ONLY when Custom Override is selected and field != auto)
            if (cfg.PerfMode == "custom")
            {
                if (cfg.TextureRoomPct != "auto") set("GARUDA_TEXTURE_ROOM_PERCENT", cfg.TextureRoomPct);
                if (cfg.CardWindowsMb != "auto") set("GARUDA_CARD_WINDOWS_MB", cfg.CardWindowsMb);
                if (cfg.TextureSoftMb != "auto") set("GARUDA_TEXTURE_SOFT_MB", cfg.TextureSoftMb);
                if (cfg.PageBuffers != "auto") set("GARUDA_PAGE_BUFFERS", cfg.PageBuffers);
                if (cfg.DstoragePriority != "auto") set("GARUDA_DSTORAGE_PRIORITY", cfg.DstoragePriority);
                if (cfg.FastCores != "auto") set("GARUDA_FAST_CORES", cfg.FastCores);
                if (cfg.ThinListsMode != "auto") set("GARUDA_THIN", cfg.ThinListsMode);
                if (cfg.SoftViewsMode != "auto") set("GARUDA_SOFT_VIEWS", cfg.SoftViewsMode);
                if (cfg.WaitResidentMode != "auto") set("GARUDA_WAIT_RESIDENT", cfg.WaitResidentMode);
                if (cfg.IndirectMergeMode != "auto") set("GARUDA_INDIRECT_MERGE", cfg.IndirectMergeMode);
                if (cfg.CardStepsMode != "auto") set("GARUDA_CARD_STEPS", cfg.CardStepsMode);
                if (cfg.TexNoWaitMode != "auto") set("GARUDA_TEXTURE_NO_WAIT", cfg.TexNoWaitMode);
                if (cfg.TexCatchupMode != "auto") set("GARUDA_TEXTURE_CATCHUP", cfg.TexCatchupMode);
                if (cfg.NarrowBarriersMode != "auto") set("GARUDA_NARROW_BARRIERS", cfg.NarrowBarriersMode);
            }
            if (cfg.SubrenderWorkers != "auto") set("GARUDA_RECORD_THREADS", cfg.SubrenderWorkers);

            // R1 Mods, World Sliders & R2/R3 First-Person / PostFX / DLSS INT8 overrides (only emit when non-default)
            if (cfg.ModsDisabled) set("GARUDA_NO_MODS", "1");
            if (!string.IsNullOrWhiteSpace(cfg.CustomModsDir)) set("GARUDA_MODS_DIR", cfg.CustomModsDir.Trim());
            if (cfg.DlssInt8 != "off") set("GARUDA_DLSS_INT8", cfg.DlssInt8);
            if (cfg.DrawScale != "default") set("GARUDA_DRAW_SCALE", cfg.DrawScale);
            if (cfg.CrowdDensity != "default") set("GARUDA_CROWD_DENSITY", cfg.CrowdDensity);
            if (cfg.TrafficDensity != "default") set("GARUDA_TRAFFIC_DENSITY", cfg.TrafficDensity);
            if (cfg.FirstPerson) set("GARUDA_FIRST_PERSON", "on");
            if (!cfg.MotionBlur) set("GARUDA_MOTION_BLUR", "off");
            if (!cfg.DepthOfField) set("GARUDA_DEPTH_OF_FIELD", "off");
            if (!cfg.Vignette) set("GARUDA_VIGNETTE", "off");
            if (!cfg.AimVignette) set("GARUDA_AIM_VIGNETTE", "off");
            if (!cfg.DarkEdges) set("GARUDA_DARK_EDGES", "off");
            if (!cfg.HeatHaze) set("GARUDA_HEAT_HAZE", "off");

            // Stage P4 Opt-In Diagnostics (emit ONLY when explicitly non-default)
            if (cfg.DiagPassTiming) set("GARUDA_PASS_TIMING", "1");
            if (cfg.DiagQueueGaps) set("GARUDA_QUEUE_GAPS", "1");
            if (cfg.DiagResidencyTrace) set("GARUDA_RESIDENCY_TRACE", "1");
            if (cfg.DiagBarrierStats) set("GARUDA_BARRIER_STATS", "1");
            if (cfg.DiagTimerLog) set("GARUDA_TIMER_LOG", "1");
            if (cfg.DiagBenchCsv)
            {
                string csvPath = Path.Combine(Paths.LogsDir, "bench-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".csv");
                set("GARUDA_BENCH_CSV", csvPath);
            }
            if (cfg.DiagHitchMs != "65") set("GARUDA_HITCH_MS", cfg.DiagHitchMs);
            if (cfg.DiagDredMode != "off") set("GARUDA_D3D12_DRED", cfg.DiagDredMode);
            if (cfg.DiagStallSecs != "20") set("GARUDA_STALL_SECS", cfg.DiagStallSecs);

            foreach (var kv in ParseExtraOverrides(cfg.ExtraOverrides))
            {
                set(kv.Key, kv.Value);
            }
            if (!a.Any(x => x.StartsWith("GARUDA_PRELOAD_JOBS=", StringComparison.OrdinalIgnoreCase)))
                set("GARUDA_PRELOAD_JOBS", RecommendedPreloadJobs().ToString(CultureInfo.InvariantCulture));
            return a;
        }

        public sealed class CpuPrecompileProfile
        {
            public string CpuName = "CPU";
            public int PhysicalCores = 4;
            public int LogicalThreads = 4;
            public double RamGb = 16;
            public bool IsAmdGpu = false;
            public int RecommendedJobs = 4;
            public string PrepareMode = "balanced";
        }

        public static CpuPrecompileProfile DetectCpuPrecompileProfile(LauncherConfig cfg)
        {
            var p = new CpuPrecompileProfile();
            p.LogicalThreads = Math.Max(2, Environment.ProcessorCount);
            p.PhysicalCores = p.LogicalThreads;
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                    if (k != null) p.CpuName = Convert.ToString(k.GetValue("ProcessorNameString") ?? "").Trim();
            }
            catch { }
            try
            {
                using (var s = new System.Management.ManagementObjectSearcher("SELECT NumberOfCores FROM Win32_Processor"))
                {
                    int c = 0;
                    foreach (System.Management.ManagementObject o in s.Get())
                        c += Convert.ToInt32(o["NumberOfCores"], CultureInfo.InvariantCulture);
                    if (c > 0) p.PhysicalCores = c;
                }
            }
            catch { }
            try
            {
                var rep = AutoTune.Last;
                if (rep != null && rep.Facts != null)
                {
                    if (rep.Facts.RamGb > 0) p.RamGb = rep.Facts.RamGb;
                    p.IsAmdGpu = string.Equals(rep.Facts.GpuVendor, "amd", StringComparison.OrdinalIgnoreCase);
                }
                else
                {
                    using (var s = new System.Management.ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem"))
                    {
                        foreach (System.Management.ManagementObject o in s.Get())
                        {
                            ulong bytes = Convert.ToUInt64(o["TotalPhysicalMemory"], CultureInfo.InvariantCulture);
                            if (bytes > 0) p.RamGb = bytes / 1073741824.0;
                            break;
                        }
                    }
                    p.IsAmdGpu = !AmerBackend.IsNvidia();
                }
            }
            catch { }

            int cap = p.RamGb >= 24 ? 24 : (p.RamGb >= 15 ? 12 : 6);
            if (p.IsAmdGpu) cap = Math.Min(cap, 8);
            p.RecommendedJobs = Math.Max(2, Math.Min(cap, p.LogicalThreads));
            p.PrepareMode = "balanced";
            return p;
        }

        public static int RecommendedPreloadJobs()
        {
            return DetectCpuPrecompileProfile(null).RecommendedJobs;
        }

        public static string BuildArgsString(LauncherConfig cfg, GamepadLayoutConfig padLayout = null)
        {
            return string.Join(" ", BuildArgs(cfg, padLayout).Select(Quote).ToArray());
        }

        public const int KeptEngineLogs = 15;

        // Leaves the newest `keep` engine session logs (amer-*.log) in the logs folder.
        static void PruneEngineLogs(int keep)
        {
            try
            {
                var old = new DirectoryInfo(Paths.LogsDir).GetFiles("amer-*.log")
                    .OrderByDescending(f => f.LastWriteTimeUtc).Skip(Math.Max(0, keep)).ToList();
                foreach (var f in old) { try { f.Delete(); } catch { } }
            }
            catch { }
        }

        public static string LaunchGame(LauncherConfig cfg, SystemStatus st, GamepadLayoutConfig padLayout = null)
        {
            Process proc;
            return LaunchGameWithCapture(cfg, st, padLayout, null, null, out proc);
        }

        public static string LaunchGameWithCapture(
            LauncherConfig cfg,
            SystemStatus st,
            GamepadLayoutConfig padLayout,
            Action<string, string> onOutput,
            Action<int> onExit,
            out Process startedProcess)
        {
            startedProcess = null;
            if (IsLauncherExe(cfg.RunnerPath))
                return Strings.Get(cfg.Language, "err_self_spawn");
            if (string.IsNullOrEmpty(cfg.RunnerPath) || !File.Exists(cfg.RunnerPath))
                return Strings.Get(cfg.Language, "err_norunner");
            string gameExe = Path.Combine(cfg.GameDir ?? "", "game_scarlett_master.exe");
            if (!File.Exists(gameExe))
                return Strings.Get(cfg.Language, "err_nogame");
            if (cfg.Upscaler == "xess" && string.IsNullOrEmpty(st.XeSSDir))
                return Strings.Get(cfg.Language, "err_noxess");
            if (cfg.DlssMode != "off")
            {
                if (cfg.Upscaler == "fsr" && string.IsNullOrEmpty(st.FidelityFxDir))
                    return Strings.Get(cfg.Language, "err_nofsr");
                if ((cfg.Upscaler == "auto" || cfg.Upscaler == "dlss") && string.IsNullOrEmpty(st.StreamlineDir))
                    return Strings.Get(cfg.Language, "err_nodlss");
            }
            if (cfg.FgMode != "0" && (cfg.FgType == "fsr" || cfg.FgType == "fsr4") && string.IsNullOrEmpty(st.FidelityFxDir))
                return Strings.Get(cfg.Language, "err_nofsr");
            if (cfg.FgMode != "0" && cfg.FgType == "xess" && !HasXeSSFgDlls(st.XeSSDir))
                return Strings.Get(cfg.Language, "err_noxess_fg");

            SaveConfig(cfg, padLayout);
            string cacheDir = GetCacheDir(cfg);
            Directory.CreateDirectory(cacheDir);
            AmerBackend.SyncModsAcrossEngines(cfg);
            ApplyMusicAppState(cfg);
            string argsStr = BuildArgsString(cfg, padLayout);

            // GARUDA_TEST_MUTED=1 (test harnesses): the game stays muted, so the launcher does not unmute it.
            bool testMuted = Environment.GetEnvironmentVariable("GARUDA_TEST_MUTED") == "1";
            if (!testMuted) AudioUnmuter.ClearPersistedMuteForExe(cfg.RunnerPath);

            string launcherPid = Process.GetCurrentProcess().Id.ToString(CultureInfo.InvariantCulture);
            string preloadJobs = RecommendedPreloadJobs().ToString(CultureInfo.InvariantCulture);
            bool captureConsole = (onOutput != null || onExit != null);

            var psi = new ProcessStartInfo
            {
                FileName = cfg.RunnerPath,
                Arguments = argsStr,
                WorkingDirectory = Paths.RepoRoot,
                UseShellExecute = false,
                RedirectStandardOutput = captureConsole || cfg.SaveLog,
                RedirectStandardError = captureConsole || cfg.SaveLog,
                CreateNoWindow = captureConsole || cfg.SaveLog,
                WindowStyle = ProcessWindowStyle.Normal
            };
            if (psi.RedirectStandardOutput) psi.StandardOutputEncoding = Encoding.UTF8;
            if (psi.RedirectStandardError) psi.StandardErrorEncoding = Encoding.UTF8;

            bool amer = AmerBackend.IsAmer(cfg.RunnerPath);
            bool isLarpExt = AmerBackend.IsLarpEngine(cfg.RunnerPath);
            if (amer)
            {
                AmerBackend.BackupSaveOnce(cfg.Language);
                string wfErr = AmerBackend.EnsureWeatherMod(cfg);
                if (AmerBackend.ReadsBindingsIni(cfg.RunnerPath) && File.Exists(Paths.BindingsFile))
                {
                    // VODKA reads the launcher's own bindings.ini format (Darner): the Controls tab applies there too.
                    try { File.Copy(Paths.BindingsFile, Path.Combine(Path.GetDirectoryName(cfg.RunnerPath), "bindings.ini"), true); } catch { }
                }
                if (wfErr != null && onOutput != null) { try { onOutput("stderr", wfErr); } catch { } }
                psi.WorkingDirectory = Path.GetDirectoryName(cfg.RunnerPath);
                foreach (string k in psi.EnvironmentVariables.Keys.Cast<string>().ToList())
                    if ((k.StartsWith("GARUDA_", StringComparison.OrdinalIgnoreCase) || k.StartsWith("LARP_", StringComparison.OrdinalIgnoreCase))
                        && !string.Equals(k, "LARP_INPUT_SCRIPT", StringComparison.OrdinalIgnoreCase))   // kept for scripted test runs
                        psi.EnvironmentVariables.Remove(k);
                foreach (var kv in AmerBackend.BuildEnv(cfg, st, false))
                    psi.EnvironmentVariables[kv.Key] = kv.Value;
                if (isLarpExt && !cfg.ModsDisabled)
                {
                    // Prepend <larp-bin>\mods to PATH so AppleMusicVI.asi resolves ViceHook.dll cleanly (avoids Windows error 126).
                    string larpMods = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(cfg.RunnerPath)), "mods");
                    if (Directory.Exists(larpMods))
                    {
                        string curPath = psi.EnvironmentVariables["PATH"] ?? "";
                        psi.EnvironmentVariables["PATH"] = larpMods + ";" + curPath;
                    }
                }
                // (2026.12.19.8) the engine's log of this play, for later bug audits (the 3 newest kept, EngineCheck.cs)
                string engineLog = EngineLogs.NextPath();
                if (engineLog != null) psi.EnvironmentVariables["LARP_LOG_FILE"] = engineLog;
            }
            psi.EnvironmentVariables["GARUDA_LAUNCHER_PID"] = launcherPid;
            // A Windows compatibility mode on the launcher (Properties > Compatibility, the compatibility troubleshooter)
            // reaches the game through __COMPAT_LAYER. On 2026-12-17 "~ WIN8RTM" on Garuda-Launcher.exe put AcLayers.dll
            // into garuda.exe: its pipeline workers spent ~90% of their time in stack unwinds and lock waits, ~30k cached
            // pipelines were made at ~60/s and the title sat 7+ minutes in its loading screen. The game never needs one.
            psi.EnvironmentVariables.Remove("__COMPAT_LAYER");
            if (!amer) {
            psi.EnvironmentVariables["GARUDA_CACHE_DIR"] = cacheDir;
            psi.EnvironmentVariables["GARUDA_PRELOAD_JOBS"] = preloadJobs;
            bool allowMfgEnv = cfg.MfgUnlocker && LauncherConfig.IsMfgSupportedForBackend(cfg.FgType);
            psi.EnvironmentVariables["GARUDA_MFG_UNLOCKER"] = allowMfgEnv ? "1" : "0";
            if (!string.IsNullOrEmpty(st.StreamlineDir))
                psi.EnvironmentVariables["GARUDA_STREAMLINE_DIR"] = st.StreamlineDir;
            if (!string.IsNullOrEmpty(st.FidelityFxDir))
                targetPsiSet(psi, "GARUDA_FIDELITYFX_DIR", st.FidelityFxDir);
            if (!string.IsNullOrEmpty(st.XeSSDir))
                psi.EnvironmentVariables["GARUDA_XESS_PATH"] = st.XeSSDir;
            if (cfg.Upscaler != "auto")
                psi.EnvironmentVariables["GARUDA_UPSCALER"] = cfg.Upscaler;
            if (cfg.Upscaler == "xess")
                psi.EnvironmentVariables["GARUDA_XESS"] = "1";
            if (cfg.FgMode != "0" && cfg.FgType == "xess")
                psi.EnvironmentVariables["GARUDA_XESS_FG"] = cfg.FgMode;
            if (cfg.Vsync)
                psi.EnvironmentVariables["GARUDA_VSYNC"] = "1";
            if (!cfg.AllowTearing)
            {
                psi.EnvironmentVariables["GARUDA_NO_TEARING"] = "1";
                psi.EnvironmentVariables["GARUDA_TEARING"] = "0";
            }
            if (cfg.WeatherFix)
                psi.EnvironmentVariables["GARUDA_WEATHER_FIX"] = "1";
            if (cfg.SubrenderWorkers != "auto")
                psi.EnvironmentVariables["GARUDA_RECORD_THREADS"] = cfg.SubrenderWorkers;
            if (cfg.DrawScale != "default")
                psi.EnvironmentVariables["GARUDA_DRAW_SCALE"] = cfg.DrawScale;
            if (cfg.CrowdDensity != "default")
                psi.EnvironmentVariables["GARUDA_CROWD_DENSITY"] = cfg.CrowdDensity;
            if (cfg.TrafficDensity != "default")
                psi.EnvironmentVariables["GARUDA_TRAFFIC_DENSITY"] = cfg.TrafficDensity;
            if (cfg.DlssInt8 != "off")
            {
                psi.EnvironmentVariables["GARUDA_DLSS_INT8"] = cfg.DlssInt8;
                psi.EnvironmentVariables["GARUDA_DLSS_INT8_DIR"] = Paths.GetDlssInt8Dir(cfg.RunnerPath);
            }
            if (cfg.ModsDisabled)
                psi.EnvironmentVariables["GARUDA_NO_MODS"] = "1";
            if (!string.IsNullOrWhiteSpace(cfg.CustomModsDir))
                psi.EnvironmentVariables["GARUDA_MODS_DIR"] = cfg.CustomModsDir.Trim();
            if (cfg.FirstPerson)
                psi.EnvironmentVariables["GARUDA_FIRST_PERSON"] = "on";
            if (!cfg.MotionBlur)
                psi.EnvironmentVariables["GARUDA_MOTION_BLUR"] = "off";
            if (!cfg.DepthOfField)
                psi.EnvironmentVariables["GARUDA_DEPTH_OF_FIELD"] = "off";
            if (!cfg.Vignette)
                psi.EnvironmentVariables["GARUDA_VIGNETTE"] = "off";
            if (!cfg.AimVignette)
                psi.EnvironmentVariables["GARUDA_AIM_VIGNETTE"] = "off";
            if (!cfg.DarkEdges)
                psi.EnvironmentVariables["GARUDA_DARK_EDGES"] = "off";
            if (!cfg.HeatHaze)
                psi.EnvironmentVariables["GARUDA_HEAT_HAZE"] = "off";
            }

            StreamWriter logWriter = null;
            // Engine sessions always keep their log (gameplay audits read it after the game closes); the last
            // KeptEngineLogs stay, older ones go. Save Log still covers the other runners.
            if (cfg.SaveLog || (amer && psi.RedirectStandardOutput))
            {
                try
                {
                    Directory.CreateDirectory(Paths.LogsDir);
                    if (amer) PruneEngineLogs(KeptEngineLogs - 1);
                    string logFile = Path.Combine(Paths.LogsDir, (amer ? "amer-" : "garuda-") + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".log");
                    logWriter = new StreamWriter(logFile, false, Paths.Utf8NoBom);
                    logWriter.AutoFlush = true;
                }
                catch { logWriter = null; }
            }

            var p = new Process();
            p.StartInfo = psi;
            p.EnableRaisingEvents = true;
            object logLock = new object();
            if (psi.RedirectStandardOutput)
            {
                p.OutputDataReceived += delegate(object s, DataReceivedEventArgs ev)
                {
                    if (ev.Data == null) return;
                    if (logWriter != null) { lock (logLock) { try { logWriter.WriteLine(ev.Data); } catch { } } }
                    if (onOutput != null) onOutput("stdout", ev.Data);
                };
            }
            if (psi.RedirectStandardError)
            {
                p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs ev)
                {
                    if (ev.Data == null) return;
                    if (logWriter != null) { lock (logLock) { try { logWriter.WriteLine("[ERR] " + ev.Data); } catch { } } }
                    if (onOutput != null) onOutput("stderr", ev.Data);
                };
            }
            p.Exited += delegate
            {
                int code = 0;
                try { code = p.ExitCode; } catch { }
                DisplayRefresh.Restore();   // back to the desktop's own refresh rate as soon as the game is gone
                if (logWriter != null) { lock (logLock) { try { logWriter.Dispose(); } catch { } logWriter = null; } }
                if (amer) CachePrefetch.StartBackground(GetCacheDir(cfg));   // the game pushed the cache out of memory: warm it for the next start
                if (onExit != null) onExit(code);
            };

            // Game-only refresh rate: a temporary mode (never saved), undone on game exit, or by Windows if the launcher dies.
            Action<string> hzLog = delegate(string note)
            {
                lock (logLock) { if (logWriter != null) { try { logWriter.WriteLine("[launcher] " + note); } catch { } } }
                if (onOutput != null) { try { onOutput("stdout", "[launcher] " + note); } catch { } }
            };
            string hzNote = DisplayRefresh.Apply(cfg.GameRefresh, hzLog);
            if (hzNote != null) hzLog(hzNote);
            bool started = false;
            try { started = p.Start(); }
            finally { if (!started) DisplayRefresh.Restore(); }
            if (started)
            {
                startedProcess = p;
                if (psi.RedirectStandardOutput) p.BeginOutputReadLine();
                if (psi.RedirectStandardError) p.BeginErrorReadLine();
                if (cfg.HighPriority)
                {
                    try { p.PriorityClass = ProcessPriorityClass.High; } catch { }
                }
                StartPreloadHeadroomThread(p.Id, Path.GetFileNameWithoutExtension(cfg.RunnerPath));
                if (!testMuted) AudioUnmuter.StartUnmutePidThread(p.Id, Path.GetFileNameWithoutExtension(cfg.RunnerPath));
                if (amer) AmerBackend.StartTitleThread(p, isLarpExt);
            }
            else if (logWriter != null)
            {
                try { logWriter.Dispose(); } catch { }
            }
            return "";
        }

        private static void targetPsiSet(ProcessStartInfo psi, string k, string v)
        {
            psi.EnvironmentVariables[k] = v;
        }

        public static Process PreloadShaders(LauncherConfig cfg, SystemStatus st)
        {
            return PreloadShadersWithCapture(cfg, st, null, null);
        }

        public static Process PreloadShadersWithCapture(
            LauncherConfig cfg,
            SystemStatus st,
            Action<string, string> onOutput,
            Action<int> onExit)
        {
            if (IsLauncherExe(cfg.RunnerPath))
                return null;
            if (string.IsNullOrEmpty(cfg.RunnerPath) || !File.Exists(cfg.RunnerPath))
                return null;
            string gameDir = cfg.GameDir ?? "";
            if (!File.Exists(Path.Combine(gameDir, "game_scarlett_master.exe")))
                return null;

            var cpuProf = DetectCpuPrecompileProfile(cfg);
            int jobs = cpuProf.RecommendedJobs;
            string cacheDir = GetCacheDir(cfg);
            Directory.CreateDirectory(cacheDir);
            bool amer = AmerBackend.IsAmer(cfg.RunnerPath);
            bool isLarpExt = AmerBackend.IsLarpEngine(cfg.RunnerPath);
            bool hasPrepareCmd = !isLarpExt && (AmerBackend.IsVodka(cfg.RunnerPath) || AmerBackend.HasXess(cfg.RunnerPath));
            string consoleArg = (cfg.Console == "series-x") ? "series-x" : "series-s";
            string args;
            if (isLarpExt)
            {
                // LARP More Better uses `larp.exe precompile --cache-dir <dir>` when a recipe catalog exists, else `run` with LARP_PRELOAD=1.
                var cacheSnap = StorageProbe.InspectShaderCache(cacheDir);
                if (cacheSnap.LarpPackOrCatalogCount > 0)
                {
                    int procs = Math.Max(1, Math.Min(4, jobs / 4));
                    int perProc = Math.Max(2, jobs / procs);
                    args = string.Format(CultureInfo.InvariantCulture, "precompile --cache-dir {0} --procs {1} --threads {2} --tier full", Quote(cacheDir), procs, perProc);
                }
                else
                {
                    args = string.Join(" ", AmerBackend.BuildArgs(cfg).Select(Quote).ToArray());
                }
            }
            else if (hasPrepareCmd)
            {
                args = string.Format(CultureInfo.InvariantCulture, "prepare-shaders {0} --console {1} --prepare-mode {2} --jobs {3}", Quote(gameDir), consoleArg, cpuProf.PrepareMode, jobs);
            }
            else if (amer)
            {
                args = string.Join(" ", AmerBackend.BuildArgs(cfg).Select(Quote).ToArray());
            }
            else
            {
                args = string.Format(CultureInfo.InvariantCulture, "preload {0} --all --jobs {1}", Quote(gameDir), jobs);
            }
            bool captureConsole = (onOutput != null || onExit != null);
            var psi = new ProcessStartInfo
            {
                FileName = cfg.RunnerPath,
                Arguments = args,
                WorkingDirectory = Paths.RepoRoot,
                UseShellExecute = false,
                RedirectStandardOutput = captureConsole,
                RedirectStandardError = captureConsole,
                CreateNoWindow = captureConsole,
                WindowStyle = ProcessWindowStyle.Normal
            };
            if (captureConsole)
            {
                psi.StandardOutputEncoding = Encoding.UTF8;
                psi.StandardErrorEncoding = Encoding.UTF8;
            }
            psi.EnvironmentVariables["GARUDA_LAUNCHER_PID"] = Process.GetCurrentProcess().Id.ToString(CultureInfo.InvariantCulture);
            if (amer)
            {
                psi.WorkingDirectory = Path.GetDirectoryName(cfg.RunnerPath);
                foreach (var kv in AmerBackend.BuildEnv(cfg, st, true))
                    psi.EnvironmentVariables[kv.Key] = kv.Value;
            }
            psi.EnvironmentVariables["GARUDA_CACHE_DIR"] = cacheDir;
            psi.EnvironmentVariables["GARUDA_PRELOAD_JOBS"] = jobs.ToString(CultureInfo.InvariantCulture);
            if (st != null && !string.IsNullOrEmpty(st.StreamlineDir))
                psi.EnvironmentVariables["GARUDA_STREAMLINE_DIR"] = st.StreamlineDir;
            if (st != null && !string.IsNullOrEmpty(st.FidelityFxDir))
                psi.EnvironmentVariables["GARUDA_FIDELITYFX_DIR"] = st.FidelityFxDir;
            if (st != null && !string.IsNullOrEmpty(st.XeSSDir))
                psi.EnvironmentVariables["GARUDA_XESS_PATH"] = st.XeSSDir;

            var p = new Process();
            p.StartInfo = psi;
            p.EnableRaisingEvents = true;
            if (captureConsole)
            {
                p.OutputDataReceived += delegate(object s, DataReceivedEventArgs ev)
                {
                    if (ev.Data != null && onOutput != null) onOutput("stdout", ev.Data);
                };
                p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs ev)
                {
                    if (ev.Data != null && onOutput != null) onOutput("stderr", ev.Data);
                };
            }
            p.Exited += delegate
            {
                int code = 0;
                try { code = p.ExitCode; } catch { }
                if (onExit != null) onExit(code);
            };
            if (p.Start())
            {
                if (captureConsole)
                {
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                }
                try { p.PriorityClass = amer ? ProcessPriorityClass.Normal : ProcessPriorityClass.BelowNormal; } catch { }
                if (amer) AmerBackend.StartTitleThread(p, isLarpExt);
                StartPreloadHeadroomThread(p.Id, Path.GetFileNameWithoutExtension(cfg.RunnerPath));
                return p;
            }
            return null;
        }

        public static void KillProcessTree(int pid)
        {
            if (pid <= 0) return;
            try
            {
                var psi = new ProcessStartInfo("taskkill", "/PID " + pid.ToString(CultureInfo.InvariantCulture) + " /T /F")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (var tk = Process.Start(psi))
                {
                    if (tk != null) tk.WaitForExit(3000);
                }
            }
            catch { }
            try
            {
                using (var p = Process.GetProcessById(pid))
                {
                    if (!p.HasExited) p.Kill();
                }
            }
            catch { }
        }

        public static string DiagnoseExitCode(string kind, int exitCode, string consoleTail)
        {
            return DiagnoseExitCode(kind, exitCode, consoleTail, "en");
        }

        public static string DiagnoseExitCode(string kind, int exitCode, string consoleTail, string lang)
        {
            if (exitCode == 0) return "";
            bool isEn = string.Equals(lang, "en", StringComparison.OrdinalIgnoreCase);
            string tail = (consoleTail ?? "").ToLowerInvariant();
            uint ucode = (uint)exitCode;

            // 1. Pagefile / LLVM OOM (os error 1455)
            if (tail.IndexOf("os error 1455", StringComparison.Ordinal) >= 0 ||
                tail.IndexOf("paging file is too small", StringComparison.Ordinal) >= 0 ||
                tail.IndexOf("llvm error: out of memory", StringComparison.Ordinal) >= 0)
            {
                return isEn
                    ? "Pagefile Out-of-Memory (os error 1455 / LLVM OOM): Set Windows Virtual Memory / Pagefile to System Managed and ensure 20+ GB free disk space, then retry."
                    : "Kehabisan Pagefile (os error 1455 / LLVM OOM): Atur Virtual Memory / Pagefile Windows ke System Managed dan pastikan ruang kosong disk minimal 20+ GB, lalu coba lagi.";
            }

            // 2. D3D12 Agility SDK / XDXR device error (0x887E0003)
            if (tail.IndexOf("d3d12 xdxr error", StringComparison.Ordinal) >= 0 ||
                tail.IndexOf("887e0003", StringComparison.Ordinal) >= 0)
            {
                return isEn
                    ? "Direct3D 12 Agility SDK / Device Error (887E0003): Verify Direct3D 12 Agility SDK in the Runtimes tab and set garuda.exe to High Performance GPU in Windows Graphics Settings."
                    : "Error Direct3D 12 Agility SDK / Perangkat (887E0003): Verifikasi Direct3D 12 Agility SDK di tab Runtimes dan atur garuda.exe ke High Performance GPU di Windows Graphics Settings.";
            }

            // 3. Access Violation (0xC0000005)
            if (ucode == 0xC0000005u)
            {
                if (string.Equals(kind, "shaders", StringComparison.OrdinalIgnoreCase))
                {
                    return isEn
                        ? "Prepare Shaders Access Violation (0xC0000005): Re-run Prepare Shaders — compiled shaders are already saved to cache and progress is resumable."
                        : "Access Violation saat Prepare Shaders (0xC0000005): Jalankan ulang Prepare Shaders — shader yang sudah selesai tersimpan di cache dan proses otomatis melanjutkan.";
                }
                if (tail.IndexOf("+0x2215c35", StringComparison.Ordinal) >= 0 ||
                    tail.IndexOf("+0x23cf683", StringComparison.Ordinal) >= 0)
                {
                    return isEn
                        ? "30-Second Hang Watchdog Crash (0xC0000005): The title's hang watchdog fired during a stall. Run Prepare Shaders first or lower Crowd/Traffic density."
                        : "Crash 30-Second Hang Watchdog (0xC0000005): Watchdog game terpicu akibat stall panjang. Jalankan Prepare Shaders terlebih dahulu atau turunkan kepadatan Crowd/Traffic.";
                }
                if (tail.IndexOf("amdxc64.dll", StringComparison.Ordinal) >= 0)
                {
                    return isEn
                        ? "AMD Shader Compiler Crash (0xC0000005 in amdxc64.dll): Update the AMD graphics driver or re-run Prepare Shaders."
                        : "Crash Compiler Shader AMD (0xC0000005 di amdxc64.dll): Perbarui driver grafis AMD atau jalankan ulang Prepare Shaders.";
                }
                if (tail.IndexOf("nvwgf2umx.dll", StringComparison.Ordinal) >= 0 ||
                    tail.IndexOf("sl.interposer", StringComparison.Ordinal) >= 0 ||
                    tail.IndexOf("mfgunlocker", StringComparison.Ordinal) >= 0)
                {
                    return isEn
                        ? "NVIDIA Driver / FrameGen Crash (0xC0000005): Check NVIDIA Shader Heap (Tools tab, 1024/2048 MiB), try disabling MFG Unlocker, or switch FrameGen backend."
                        : "Crash Driver NVIDIA / FrameGen (0xC0000005): Cek NVIDIA Shader Heap (tab Backup & Alat, 1024/2048 MiB), coba nonaktifkan MFG Unlocker, atau ganti backend FrameGen.";
                }
                return isEn
                    ? "Access Violation (0xC0000005): Inspect the Console tab log, verify Runtimes, or run Prepare Shaders."
                    : "Access Violation (0xC0000005): Periksa log di tab Konsol, verifikasi Runtimes, atau jalankan Prepare Shaders.";
            }

            return "";
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

        [DllImport("ntdll.dll")]
        private static extern int NtQueryInformationProcess(IntPtr processHandle, int processInformationClass, IntPtr processInformation, uint processInformationLength, out uint returnLength);

        private static string GetProcessCommandLine(int pid)
        {
            IntPtr hProc = OpenProcess(0x1000u, false, pid); // PROCESS_QUERY_LIMITED_INFORMATION
            if (hProc == IntPtr.Zero) return "";
            try
            {
                uint needed = 0;
                NtQueryInformationProcess(hProc, 60, IntPtr.Zero, 0, out needed); // ProcessCommandLineInformation
                if (needed == 0 || needed > 65536) return "";
                IntPtr buf = Marshal.AllocHGlobal((int)needed);
                try
                {
                    if (NtQueryInformationProcess(hProc, 60, buf, needed, out needed) == 0)
                    {
                        ushort lenBytes = (ushort)Marshal.ReadInt16(buf, 0);
                        IntPtr strPtr = Marshal.ReadIntPtr(buf, IntPtr.Size == 8 ? 8 : 4);
                        if (lenBytes > 0 && strPtr != IntPtr.Zero)
                            return Marshal.PtrToStringUni(strPtr, lenBytes / 2) ?? "";
                    }
                }
                finally { Marshal.FreeHGlobal(buf); }
            }
            catch { }
            finally { CloseHandle(hProc); }
            return "";
        }

        private static void StartPreloadHeadroomThread(int rootPid, string runnerBaseName)
        {
            var th = new Thread(delegate()
            {
                try
                {
                    string matchName = runnerBaseName ?? "garuda";
                    var seen = new HashSet<int>();
                    for (int attempt = 0; attempt < 180; attempt++)
                    {
                        bool rootAlive = false;
                        try
                        {
                            using (var rp = Process.GetProcessById(rootPid))
                                rootAlive = !rp.HasExited;
                        }
                        catch { }
                        if (!rootAlive && attempt > 4) break;

                        IntPtr snap = CreateToolhelp32Snapshot(0x00000002u, 0);
                        if (snap != IntPtr.Zero && snap != new IntPtr(-1))
                        {
                            try
                            {
                                var pids = new HashSet<int> { rootPid };
                                var children = new List<KeyValuePair<int, int>>();
                                var names = new Dictionary<int, string>();
                                var pe = new PROCESSENTRY32W();
                                pe.dwSize = (uint)Marshal.SizeOf(typeof(PROCESSENTRY32W));
                                if (Process32FirstW(snap, ref pe))
                                {
                                    do
                                    {
                                        int pid = (int)pe.th32ProcessID;
                                        int ppid = (int)pe.th32ParentProcessID;
                                        names[pid] = pe.szExeFile ?? "";
                                        children.Add(new KeyValuePair<int, int>(pid, ppid));
                                    } while (Process32NextW(snap, ref pe));
                                }

                                // Collect descendants of rootPid so both `preload` and its `warm` workers get BelowNormal.
                                bool added = true;
                                while (added)
                                {
                                    added = false;
                                    foreach (var kv in children)
                                    {
                                        string nm;
                                        if (pids.Contains(kv.Value) && !pids.Contains(kv.Key) &&
                                            names.TryGetValue(kv.Key, out nm) &&
                                            nm.IndexOf(matchName, StringComparison.OrdinalIgnoreCase) >= 0)
                                        {
                                            pids.Add(kv.Key);
                                            added = true;
                                        }
                                    }
                                }

                                foreach (int pid in pids)
                                {
                                    if (pid == rootPid || seen.Contains(pid)) continue;
                                    seen.Add(pid);
                                    try
                                    {
                                        string cmd = GetProcessCommandLine(pid);
                                        if (cmd.IndexOf(" preload", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                            cmd.IndexOf(" warm", StringComparison.OrdinalIgnoreCase) >= 0)
                                        {
                                            using (var pr = Process.GetProcessById(pid))
                                                pr.PriorityClass = ProcessPriorityClass.BelowNormal;
                                        }
                                    }
                                    catch { }
                                }
                            }
                            finally { CloseHandle(snap); }
                        }
                        Thread.Sleep(1000);
                    }
                }
                catch { }
            });
            th.IsBackground = true;
            th.Start();
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateToolhelp32Snapshot(uint dwFlags, uint th32ProcessID);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool Process32FirstW(IntPtr hSnapshot, ref PROCESSENTRY32W lppe);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool Process32NextW(IntPtr hSnapshot, ref PROCESSENTRY32W lppe);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct PROCESSENTRY32W
        {
            public uint dwSize;
            public uint cntUsage;
            public uint th32ProcessID;
            public UIntPtr th32DefaultHeapID;
            public uint th32ModuleID;
            public uint cntThreads;
            public uint th32ParentProcessID;
            public int pcPriClassBase;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szExeFile;
        }

        private static void StartHighPriorityChildThread(int cmdPid, string runnerBaseName)
        {
            var th = new Thread(delegate()
            {
                try
                {
                    for (int attempt = 0; attempt < 30; attempt++)
                    {
                        IntPtr snap = CreateToolhelp32Snapshot(0x00000002u, 0);
                        if (snap != IntPtr.Zero && snap != new IntPtr(-1))
                        {
                            try
                            {
                                var pe = new PROCESSENTRY32W();
                                pe.dwSize = (uint)Marshal.SizeOf(typeof(PROCESSENTRY32W));
                                if (Process32FirstW(snap, ref pe))
                                {
                                    do
                                    {
                                        if ((int)pe.th32ParentProcessID == cmdPid &&
                                            !string.IsNullOrEmpty(pe.szExeFile) &&
                                            pe.szExeFile.IndexOf(runnerBaseName ?? "garuda", StringComparison.OrdinalIgnoreCase) >= 0)
                                        {
                                            try
                                            {
                                                using (var pr = Process.GetProcessById((int)pe.th32ProcessID))
                                                    pr.PriorityClass = ProcessPriorityClass.High;
                                                return;
                                            }
                                            catch { }
                                        }
                                    } while (Process32NextW(snap, ref pe));
                                }
                            }
                            finally { CloseHandle(snap); }
                        }
                        Thread.Sleep(150);
                    }
                }
                catch { }
            });
            th.IsBackground = true;
            th.Start();
        }

        public static bool SetHighPerformancePowerPlan()
        {
            try
            {
                var psi = new ProcessStartInfo("powercfg", "/setactive 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (var p = Process.Start(psi))
                {
                    if (p != null && p.WaitForExit(3000))
                        return p.ExitCode == 0;
                }
            }
            catch { }
            return false;
        }

        public static string BackupSaves(string lang)
        {
            string[] sources = new[]
            {
                Path.Combine(Paths.GarudaAppData, "data"),
                Path.Combine(Paths.GarudaAppData, "saves"),
#if !GARUDA_RELEASE
                @"F:\project_six\runtime\_seed_data"
#endif
            };
            string src = sources.FirstOrDefault(Directory.Exists);
            if (string.IsNullOrEmpty(src))
                return Strings.Fmt(lang, "msg_backup_none", Paths.GarudaAppData);

            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            string dst = Path.Combine(Paths.SaveBackupsDir, "saves-" + stamp);
            Directory.CreateDirectory(dst);
            var manifest = new List<string>();
            int count = 0;
            using (var sha = SHA256.Create())
            {
                foreach (string f in Directory.GetFiles(src, "*", SearchOption.AllDirectories))
                {
                    string rel = f.Substring(src.Length).TrimStart('\\', '/');
                    string outF = Path.Combine(dst, rel);
                    Directory.CreateDirectory(Path.GetDirectoryName(outF));
                    File.Copy(f, outF, true);
                    byte[] hash = sha.ComputeHash(File.ReadAllBytes(outF));
                    manifest.Add(BitConverter.ToString(hash).Replace("-", "") + "  " + rel);
                    count++;
                }
            }
            File.WriteAllLines(Path.Combine(dst, "MANIFEST.sha256"), manifest.ToArray(), Encoding.ASCII);
            SaveStore.PruneBackups(dst);   // keep only the newest backup (the user's rule, 2026-12-19)
            return Strings.Fmt(lang, "msg_backup_ok", dst, count);
        }

        public static void RunNvProfileAdmin(string runner, int mb)
        {
            if (!string.IsNullOrEmpty(runner) && !IsLauncherExe(runner) && File.Exists(runner))
            {
                // VODKA's `nvprofile` takes no size (it sets bit 0x40000000 and reports in one run); `--mb` is the
                // retired AMER-era command and is refused by garuda.exe 2.x ("unexpected argument '--mb'").
                string cmd = HasVodkaNvProfile(runner)
                    ? string.Format("/k \"\"{0}\" nvprofile & echo. & pause\"", runner)
                    : string.Format("/k \"\"{0}\" nv-profile --mb {1} & echo. & \"{0}\" nv-profile & pause\"", runner, mb);
                var psi = new ProcessStartInfo("cmd.exe", cmd)
                {
                    Verb = "runas",
                    UseShellExecute = true
                };
                Process.Start(psi);
            }
        }

        public static List<string> GetModSearchDirs(LauncherConfig cfg)
        {
            var dirs = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Action<string> addDir = delegate(string candidate)
            {
                if (string.IsNullOrWhiteSpace(candidate)) return;
                try
                {
                    string clean = Path.GetFullPath(candidate.Trim().Trim('"')).TrimEnd('\\', '/');
                    if (clean.Length > 0 && seen.Add(clean))
                        dirs.Add(clean);
                }
                catch { }
            };

            // AMER loads .dll/.asi only from mods\ beside larp.exe (no folder override), so that is the one folder shown.
            if (cfg != null && AmerBackend.IsAmer(cfg.RunnerPath ?? ""))
            {
                try { addDir(Path.Combine(Path.GetDirectoryName(cfg.RunnerPath), "mods")); } catch { }
                return dirs;
            }

            if (cfg != null && !string.IsNullOrWhiteSpace(cfg.CustomModsDir))
            {
                addDir(cfg.CustomModsDir);
                return dirs;
            }

            addDir(Paths.DefaultModsDir);
            if (cfg != null && !string.IsNullOrWhiteSpace(cfg.RunnerPath))
            {
                try
                {
                    string rDir = Path.GetDirectoryName(cfg.RunnerPath);
                    if (!string.IsNullOrEmpty(rDir)) addDir(Path.Combine(rDir, "mods"));
                }
                catch { }
            }
            string exeDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
            if (!string.IsNullOrEmpty(exeDir))
            {
                string exeMods = Path.Combine(exeDir, "mods");
                if (Directory.Exists(exeMods) || dirs.Count == 1)
                    addDir(exeMods);
            }
            return dirs;
        }

        public static string GetPrimaryModsFolderToOpen(LauncherConfig cfg)
        {
            if (cfg != null && AmerBackend.IsAmer(cfg.RunnerPath ?? ""))
            {
                try { return Path.Combine(Path.GetDirectoryName(cfg.RunnerPath), "mods"); } catch { }
            }
            if (cfg != null && !string.IsNullOrWhiteSpace(cfg.CustomModsDir))
                return cfg.CustomModsDir.Trim().Trim('"');
            return Paths.DefaultModsDir;
        }

        internal static string BundledMusicRoot(LauncherConfig cfg)
        {
            if (cfg == null || !AmerBackend.IsAmer(cfg.RunnerPath)) return null;
            string[] roots = new[]
            {
                Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(cfg.RunnerPath))) ?? "", "music-apps"),
                Path.Combine(Paths.RepoRoot, @"garuda_engine\music-apps"),
                Path.Combine(Paths.GarudaAppData, @"garuda_engine\music-apps")
            };
            foreach (string root in roots)
            {
                if (string.IsNullOrEmpty(root)) continue;
                if (Directory.Exists(Path.Combine(root, "combined")) ||
                    (File.Exists(Path.Combine(root, "spotify", "xinput1_4.dll")) &&
                     File.Exists(Path.Combine(root, "apple", "AppleMusicVI.asi"))))
                    return root;
            }
            return null;
        }

        internal static string BundledMusicFolder(LauncherConfig cfg)
        {
            if (cfg.ModsDisabled || cfg.MusicApp == "off" || !string.IsNullOrWhiteSpace(cfg.CustomModsDir)) return null;
            string root = BundledMusicRoot(cfg);
            if (root == null) return null;

            // A legacy music installation remains under the user's control. Running either
            // bundled radio beside it can install the same radio hook twice.
            string bin = Path.GetDirectoryName(cfg.RunnerPath);
            string mods = Path.Combine(bin, "mods");
            if (File.Exists(Path.Combine(mods, "vise_loader.dll")) ||
                File.Exists(Path.Combine(mods, "AppleMusicVI.asi")) ||
                File.Exists(Path.Combine(mods, "spotify_phone.asi")) ||
                File.Exists(Path.Combine(mods, "vi_radio.asi")) ||
                File.Exists(Path.Combine(mods, "ytm_radio.asi")) ||
                File.Exists(Path.Combine(bin, "vise_core.dll"))) return null;

            if (cfg.MusicApp == "all" && Directory.Exists(Path.Combine(root, "combined")))
                return Path.Combine(root, "combined");
            if (cfg.MusicApp == "apple" && Directory.Exists(Path.Combine(root, "apple")))
                return Path.Combine(root, "apple");
            if (cfg.MusicApp == "ytmusic" && Directory.Exists(Path.Combine(root, "ytmusic")))
                return Path.Combine(root, "ytmusic");
            if (Directory.Exists(Path.Combine(root, "spotify")))
                return Path.Combine(root, "spotify");
            return null;
        }

        private static readonly string[] MusicAppleFiles = new[]
        {
            "AppleMusicVI.asi",
            @"VISE\scripts\apple_music_tile.luau",
            @"scripts\apple_music_tile.luau"
        };

        private static readonly string[] MusicSpotifyFiles = new[]
        {
            @"VISE\plugins\spotify_phone.asi",
            @"plugins\spotify_phone.asi",
            @"VISE\plugins\vi_radio.asi",
            @"plugins\vi_radio.asi",
            @"VISE\scripts\spotify_phone.luau",
            @"scripts\spotify_phone.luau"
        };

        private static readonly string[] MusicYtFiles = new[]
        {
            @"VISE\plugins\ytm_radio.asi",
            @"plugins\ytm_radio.asi",
            @"VISE\scripts\yt_music.luau",
            @"scripts\yt_music.luau",
            @"VISE\scripts\youtube_music_phone.luau",
            @"scripts\youtube_music_phone.luau"
        };

        private static readonly string[] MusicHubFiles = new[]
        {
            @"VISE\scripts\music_hub.luau",
            @"scripts\music_hub.luau"
        };

        private static List<string> CollectManagedModsDirs(LauncherConfig cfg)
        {
            var dirs = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Action<string> addRunner = delegate(string runner)
            {
                if (string.IsNullOrWhiteSpace(runner)) return;
                try
                {
                    string bin = Path.GetDirectoryName(Path.GetFullPath(runner));
                    if (string.IsNullOrEmpty(bin)) return;
                    string m = Path.Combine(bin, "mods");
                    if (Directory.Exists(m) && seen.Add(Path.GetFullPath(m)))
                        dirs.Add(m);
                }
                catch { }
            };

            if (cfg != null) addRunner(cfg.RunnerPath);
            // Only cross-manage main Garuda + LARP engine folders when not in an isolated GARUDA_LAUNCHER_HOME profile.
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GARUDA_LAUNCHER_HOME")))
            {
                addRunner(AmerBackend.FindPerformanceRunner());
                addRunner(AmerBackend.FindLarpRunner(cfg != null ? cfg.LarpRunnerPath : null));
            }
            return dirs;
        }

        private static bool SetMusicFileEnabled(string activePath, bool enable)
        {
            try
            {
                string disabledPath = activePath + ".disabled";
                bool hasActive = File.Exists(activePath);
                bool hasDisabled = File.Exists(disabledPath);
                if (enable)
                {
                    if (!hasActive && hasDisabled)
                    {
                        File.Move(disabledPath, activePath);
                        return true;
                    }
                    if (hasActive && hasDisabled)
                    {
                        try { File.Delete(disabledPath); } catch { }
                    }
                }
                else
                {
                    if (hasActive)
                    {
                        if (hasDisabled)
                        {
                            try { File.Delete(disabledPath); } catch { }
                        }
                        File.Move(activePath, disabledPath);
                        return true;
                    }
                }
            }
            catch { }
            return false;
        }

        internal static bool HasInstalledMusicMods(LauncherConfig cfg)
        {
            if (BundledMusicRoot(cfg) != null) return true;
            var dirs = CollectManagedModsDirs(cfg);
            var groups = new[] { MusicAppleFiles, MusicSpotifyFiles, MusicYtFiles, MusicHubFiles };
            for (int d = 0; d < dirs.Count; d++)
            {
                for (int g = 0; g < groups.Length; g++)
                {
                    string[] files = groups[g];
                    for (int i = 0; i < files.Length; i++)
                    {
                        string p = Path.Combine(dirs[d], files[i]);
                        if (File.Exists(p) || File.Exists(p + ".disabled"))
                            return true;
                    }
                }
            }
            return false;
        }

        public static int ApplyMusicAppState(LauncherConfig cfg)
        {
            if (cfg == null) return 0;
            string mode = (cfg.MusicApp ?? "all").Trim().ToLowerInvariant();
            bool wantApple = (mode == "all" || mode == "apple");
            bool wantSpotify = (mode == "all" || mode == "spotify");
            bool wantYt = (mode == "all" || mode == "ytmusic");
            bool wantHub = (mode == "all");

            int changed = 0;
            var dirs = CollectManagedModsDirs(cfg);
            for (int d = 0; d < dirs.Count; d++)
            {
                string modsDir = dirs[d];
                for (int i = 0; i < MusicAppleFiles.Length; i++)
                    if (SetMusicFileEnabled(Path.Combine(modsDir, MusicAppleFiles[i]), wantApple)) changed++;
                for (int i = 0; i < MusicSpotifyFiles.Length; i++)
                    if (SetMusicFileEnabled(Path.Combine(modsDir, MusicSpotifyFiles[i]), wantSpotify)) changed++;
                for (int i = 0; i < MusicYtFiles.Length; i++)
                    if (SetMusicFileEnabled(Path.Combine(modsDir, MusicYtFiles[i]), wantYt)) changed++;
                for (int i = 0; i < MusicHubFiles.Length; i++)
                    if (SetMusicFileEnabled(Path.Combine(modsDir, MusicHubFiles[i]), wantHub)) changed++;
            }
            return changed;
        }

        // Uses GARUDA_* variables (never LARP_*) so VODKA's warm pipeline manifest identity stays 100% identical.
        internal static Dictionary<string, string> BundledMusicEnv(LauncherConfig cfg)
        {
            var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (cfg == null || cfg.ModsDisabled || cfg.MusicApp == "off") return env;
            string folder = BundledMusicFolder(cfg);
            bool localCombinedMods = false;
            if (folder == null && !string.IsNullOrEmpty(cfg.RunnerPath))
            {
                try
                {
                    string bin = Path.GetDirectoryName(Path.GetFullPath(cfg.RunnerPath));
                    if (!string.IsNullOrEmpty(bin) &&
                        (File.Exists(Path.Combine(bin, @"mods\VISE\scripts\music_hub.luau")) ||
                         File.Exists(Path.Combine(bin, @"mods\scripts\music_hub.luau"))))
                        localCombinedMods = true;
                }
                catch { }
            }
            if (folder == null && !localCombinedMods) return env;
            if (cfg.MusicApp == "all")
            {
                env["GARUDA_MUSIC_COMBINED"] = "1";
                string radio = (cfg.MusicRadio ?? "ytmusic").Trim().ToLowerInvariant();
                env["GARUDA_SPOTIFY_RADIO"] = (radio == "spotify") ? "1" : "0";
                env["GARUDA_APPLE_RADIO"] = (radio == "apple") ? "1" : "0";
            }
            else if (cfg.MusicApp == "spotify")
            {
                env["GARUDA_SPOTIFY_RADIO"] = "1";
            }
            else if (cfg.MusicApp == "apple")
            {
                env["GARUDA_APPLE_RADIO"] = "1";
            }
            return env;
        }

        public static List<ModEntry> DiscoverMods(LauncherConfig cfg)
        {
            var result = new List<ModEntry>();
            var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var dirs = GetModSearchDirs(cfg);

            foreach (string dir in dirs)
            {
                if (!Directory.Exists(dir)) continue;
                try
                {
                    string sourceTag = string.Equals(dir, Paths.DefaultModsDir, StringComparison.OrdinalIgnoreCase)
                        ? "%LOCALAPPDATA%\\" + Path.GetFileName(Paths.GarudaAppData) + "\\mods"
                        : dir;

                    var dirMods = new Dictionary<string, ModEntry>(StringComparer.OrdinalIgnoreCase);
                    foreach (string file in Directory.GetFiles(dir))
                    {
                        string fileName = Path.GetFileName(file);
                        if (string.IsNullOrEmpty(fileName)) continue;

                        bool disabled = false;
                        string baseName = fileName;
                        if (fileName.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase))
                        {
                            disabled = true;
                            baseName = fileName.Substring(0, fileName.Length - ".disabled".Length);
                        }

                        string ext = Path.GetExtension(baseName);
                        if (!string.Equals(ext, ".dll", StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(ext, ".asi", StringComparison.OrdinalIgnoreCase))
                            continue;

                        ModEntry existing;
                        if (dirMods.TryGetValue(baseName, out existing))
                        {
                            // Prefer enabled file over stale .disabled duplicate in same folder
                            if (!existing.Enabled && !disabled)
                            {
                                existing.FullPath = file;
                                existing.Enabled = true;
                            }
                            continue;
                        }

                        dirMods[baseName] = new ModEntry
                        {
                            BaseName = baseName,
                            FullPath = file,
                            DirectoryPath = dir,
                            Extension = ext.ToLowerInvariant(),
                            Enabled = !disabled,
                            IsAsiHost = string.Equals(baseName, "vicehook.dll", StringComparison.OrdinalIgnoreCase),
                            SourceTag = sourceTag
                        };
                    }

                    var sorted = dirMods.Values.OrderBy(delegate(ModEntry m)
                    {
                        if (m.IsAsiHost) return 0;
                        return (m.Extension == ".dll") ? 1 : 2;
                    }).ThenBy(delegate(ModEntry m) { return m.BaseName; }, StringComparer.OrdinalIgnoreCase);

                    foreach (ModEntry mod in sorted)
                    {
                        if (seenNames.Add(mod.BaseName))
                            result.Add(mod);
                    }
                }
                catch { }
            }
            return result;
        }

        public static bool ToggleModEnabled(ModEntry mod, bool enable, out string error)
        {
            error = "";
            if (mod == null || string.IsNullOrEmpty(mod.FullPath))
            {
                error = "Invalid mod entry.";
                return false;
            }
            try
            {
                string curPath = mod.FullPath;
                if (!File.Exists(curPath))
                {
                    error = "File not found: " + curPath;
                    return false;
                }
                string targetPath = enable
                    ? Path.Combine(mod.DirectoryPath, mod.BaseName)
                    : Path.Combine(mod.DirectoryPath, mod.BaseName + ".disabled");

                if (string.Equals(curPath, targetPath, StringComparison.OrdinalIgnoreCase))
                {
                    mod.Enabled = enable;
                    return true;
                }

                if (File.Exists(targetPath))
                {
                    // Replace stale collision file with the active file being toggled
                    File.Delete(targetPath);
                }
                File.Move(curPath, targetPath);
                mod.FullPath = targetPath;
                mod.Enabled = enable;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }

    public sealed class ModEntry
    {
        public string BaseName;
        public string FullPath;
        public string DirectoryPath;
        public string Extension;
        public bool Enabled;
        public bool IsAsiHost;
        public string SourceTag;
    }

    public static class TitleSettingsIni
    {
        private static readonly string[] ValidBlurLimits = new[] { "4", "8", "12", "16", "24", "32" };
        private static readonly string[] ValidBlurScales = new[] { "0.25", "0.5", "0.75", "1", "1.5", "2" };
        private static readonly HashSet<string> ManagedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "first_person",
            "motion_blur",
            "motion_blur_limit",
            "motion_blur_scale",
            "depth_of_field",
            "vignette",
            "aim_vignette",
            "dark_edges",
            "heat_haze",
            "draw_scale",
            "crowd_density",
            "traffic_density"
        };

        private static bool TryParseEntry(string line, out string key, out string value)
        {
            key = null;
            value = null;
            if (string.IsNullOrEmpty(line)) return false;
            string t = line.Trim();
            if (t.Length == 0 || t.StartsWith(";") || t.StartsWith("#") || t.StartsWith("["))
                return false;
            int eq = t.IndexOf('=');
            if (eq <= 0) return false;
            key = t.Substring(0, eq).Trim();
            string rawVal = t.Substring(eq + 1);
            int commentIdx = rawVal.IndexOfAny(new[] { ';', '#' });
            if (commentIdx >= 0) rawVal = rawVal.Substring(0, commentIdx);
            value = rawVal.Trim();
            return key.Length > 0;
        }

        private static bool ParseSwitch(string value, bool defaultValue)
        {
            if (string.IsNullOrEmpty(value)) return defaultValue;
            string v = value.Trim().ToLowerInvariant();
            if (v == "default") return defaultValue;
            if (v == "on" || v == "1" || v == "true") return true;
            if (v == "off" || v == "0" || v == "false") return false;
            double num;
            if (double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out num))
            {
                if (Math.Abs(num - 1.0) < 1e-4) return true;
                if (Math.Abs(num) < 1e-4) return false;
            }
            return defaultValue;
        }

        private static string ParseChoice(string value, string[] validChoices)
        {
            if (string.IsNullOrWhiteSpace(value)) return "default";
            string v = value.Trim();
            if (string.Equals(v, "default", StringComparison.OrdinalIgnoreCase)) return "default";
            for (int i = 0; i < validChoices.Length; i++)
            {
                if (string.Equals(v, validChoices[i], StringComparison.OrdinalIgnoreCase))
                    return validChoices[i];
            }
            double num;
            if (double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out num))
            {
                for (int i = 0; i < validChoices.Length; i++)
                {
                    double c;
                    if (double.TryParse(validChoices[i], NumberStyles.Float, CultureInfo.InvariantCulture, out c) &&
                        Math.Abs(num - c) < 1e-4)
                        return validChoices[i];
                }
            }
            return "default";
        }

        private static string ExtractInlineCommentOnly(string line)
        {
            int eq = line.IndexOf('=');
            if (eq < 0) return null;
            string rhs = line.Substring(eq + 1);
            int commentIdx = rhs.IndexOfAny(new[] { ';', '#' });
            if (commentIdx < 0) return null;
            int leadLen = 0;
            while (leadLen < line.Length && char.IsWhiteSpace(line[leadLen])) leadLen++;
            return line.Substring(0, leadLen) + rhs.Substring(commentIdx);
        }

        private static string RewriteLinePreservingComment(string line, string newValue)
        {
            int eq = line.IndexOf('=');
            string prefix = line.Substring(0, eq);
            string rhs = line.Substring(eq + 1);
            int wsLen = 0;
            while (wsLen < rhs.Length && char.IsWhiteSpace(rhs[wsLen])) wsLen++;
            string whitespace = rhs.Substring(0, wsLen);
            string afterIndent = rhs.Substring(wsLen);
            string suffix = "";
            int commentIdx = afterIndent.IndexOfAny(new[] { ';', '#' });
            if (commentIdx >= 0)
            {
                string beforeComment = afterIndent.Substring(0, commentIdx).TrimEnd();
                suffix = afterIndent.Substring(beforeComment.Length);
                if (suffix.Length > 0 && (suffix[0] == ';' || suffix[0] == '#'))
                    suffix = " " + suffix;
            }
            return prefix + "=" + whitespace + newValue + suffix;
        }

        private static readonly object _iniLock = new object();

        private static bool IsPictureSectionHeader(string line)
        {
            if (line == null) return false;
            int commentIdx = line.IndexOfAny(new[] { ';', '#' });
            string stripped = (commentIdx >= 0 ? line.Substring(0, commentIdx) : line).Trim();
            return string.Equals(stripped, "[picture]", StringComparison.OrdinalIgnoreCase);
        }

        private static readonly HashSet<string> PictureKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "frame_rate", "upscaler", "upscaler_mode", "frame_generation", "frame_generator", "texture_detail"
        };

        /// <summary>F10's picture choices (or the launcher's own, written before the start) back into the
        /// launcher's settings. "default" (the title's own) and words the launcher has no setting for are passed over.</summary>
        static void LoadPicture(LauncherConfig cfg, Dictionary<string, string> values)
        {
            string v;
            if (values.TryGetValue("frame_rate", out v) && (v == "20" || v == "30" || v == "40" || v == "60"))
                cfg.FpsCap = v;
            if (values.TryGetValue("frame_generation", out v))
            {
                if (v == "off") cfg.FgMode = "0";
                else if (v.Length == 2 && v[1] == 'x' && v[0] >= '2' && v[0] <= '6') cfg.FgMode = v.Substring(0, 1);
            }
            // Only FSR comes back: "dlss"/"mvfg" are what the launcher already picks on cards that have them (auto),
            // and a stale "dlss" from F10 on an RTX 20/30 must not turn the launcher's choice into one that falls back.
            // The launcher writes "fsr" itself where the user's DLSS-G / XeSS FG falls back to FSR on this PC (no RTX 40,
            // no INT8 package, no XeSS FG files): that "fsr" is not an F10 choice and must not replace the user's pick.
            if (values.TryGetValue("frame_generator", out v) && v == "fsr" && cfg.FgType != "fsr4" && cfg.FgType != "auto")
            {
                int fgNow = 0;
                int.TryParse(cfg.FgMode ?? "0", NumberStyles.Integer, CultureInfo.InvariantCulture, out fgNow);
                if (AmerBackend.FgGenerator(cfg, fgNow) != "fsr") cfg.FgType = "fsr";
            }
            if (values.TryGetValue("texture_detail", out v))
            {
                if (v == "full") cfg.AmerTextureDetail = "full";
                else if (v == "1 level down") cfg.AmerTextureDetail = "1";
                else if (v == "2 levels down") cfg.AmerTextureDetail = "2";
            }
            string up = null, mode = null;
            values.TryGetValue("upscaler", out up);
            values.TryGetValue("upscaler_mode", out mode);
            if (up == "dlss" && cfg.Upscaler != "auto") cfg.Upscaler = "dlss";
            else if (up == "fsr") cfg.Upscaler = "fsr";
            string dlss = null;
            if (up == "off") dlss = "off";
            else if (up == "dlss" || up == "fsr" || up == null || up == "default")
            {
                switch (mode)
                {
                    case "native": dlss = "dlaa"; break;
                    case "quality": dlss = "quality"; break;
                    case "balanced": dlss = "balanced"; break;
                    case "performance": dlss = "performance"; break;
                    case "ultra performance": dlss = "ultraperformance"; break;
                }
                if (up == null || up == "default") dlss = null;   // the title's own upscaler: no launcher mode to set
            }
            if (dlss == null) return;
            string rm = cfg.ResMode ?? "";
            bool output1080 = rm.EndsWith("_1080_nat") || rm.EndsWith("_1080_dlaa") || rm.EndsWith("_720_dlss")
                || rm.EndsWith("_626_dlss") || rm.EndsWith("_540_dlss") || rm.EndsWith("_360_dlss");
            if (output1080)
                cfg.ResMode = cfg.Console == "series-x" ? LauncherConfig.DlssModeToSeriesXResMode(dlss) : LauncherConfig.DlssModeToSeriesSResMode(dlss);
            else if (rm != "ss_720_nat")
                cfg.DlssMode = dlss;
        }

        public static void LoadInto(LauncherConfig cfg)
        {
            if (cfg == null) return;
            string path = Paths.TitleSettingsFile;
            if (!File.Exists(path))
            {
                cfg.ResetPostFxAndFpvToDefault();
                return;
            }
            string raw;
            try
            {
                byte[] rawBytes = CoreServices.ReadAllBytesWithRetry(path);
                bool hasBom = (rawBytes.Length >= 3 && rawBytes[0] == 0xEF && rawBytes[1] == 0xBB && rawBytes[2] == 0xBF);
                int offset = hasBom ? 3 : 0;
                raw = Encoding.UTF8.GetString(rawBytes, offset, rawBytes.Length - offset);
            }
            catch
            {
                // Preserve in-memory configuration if file read transiently fails
                return;
            }

            try
            {
                cfg.ResetPostFxAndFpvToDefault();
                if (raw.Length > 0 && raw[0] == '\uFEFF') raw = raw.Substring(1);
                string[] lines = raw.Replace("\r\n", "\n").Split('\n');
                var lastValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < lines.Length; i++)
                {
                    string k, v;
                    if (TryParseEntry(lines[i], out k, out v) && (ManagedKeys.Contains(k) || PictureKeys.Contains(k)))
                        lastValues[k] = v;
                }
                LoadPicture(cfg, lastValues);

                string val;
                if (lastValues.TryGetValue("first_person", out val))
                    cfg.FirstPerson = ParseSwitch(val, false);
                if (lastValues.TryGetValue("motion_blur", out val))
                    cfg.MotionBlur = ParseSwitch(val, true);
                if (lastValues.TryGetValue("motion_blur_limit", out val))
                    cfg.MotionBlurLimit = ParseChoice(val, ValidBlurLimits);
                if (lastValues.TryGetValue("motion_blur_scale", out val))
                    cfg.MotionBlurScale = ParseChoice(val, ValidBlurScales);
                if (lastValues.TryGetValue("depth_of_field", out val))
                    cfg.DepthOfField = ParseSwitch(val, true);
                if (lastValues.TryGetValue("vignette", out val))
                    cfg.Vignette = ParseSwitch(val, true);
                if (lastValues.TryGetValue("aim_vignette", out val))
                    cfg.AimVignette = ParseSwitch(val, true);
                if (lastValues.TryGetValue("dark_edges", out val))
                    cfg.DarkEdges = ParseSwitch(val, true);
                if (lastValues.TryGetValue("heat_haze", out val))
                    cfg.HeatHaze = ParseSwitch(val, true);
                if (lastValues.TryGetValue("draw_scale", out val))
                    cfg.DrawScale = LauncherConfig.NormalizeWorldScale(val, 0.2, 1.5);
                if (lastValues.TryGetValue("crowd_density", out val))
                    cfg.CrowdDensity = LauncherConfig.NormalizeWorldScale(val, 0.0, 1.5);
                if (lastValues.TryGetValue("traffic_density", out val))
                    cfg.TrafficDensity = LauncherConfig.NormalizeWorldScale(val, 0.0, 1.5);
            }
            catch { }
        }

        /// <summary>Keys of an older engine template that garuda.exe (VODKA 0.7.7/0.8.0 base) knows under another
        /// name. Same values; renamed in place so they work again instead of logging "unknown key ..., ignored".</summary>
        static readonly Dictionary<string, string> RenamedKeys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "decoration_texture_shift", "decoration_resolution_shift" },
            { "object_detail_distance", "lod_scale" },
            { "people_texture_limit", "ped_max_texture_quality" },
            { "people_props_texture_limit", "ped_prop_max_texture_quality" },
            { "vehicle_texture_limit", "vehicle_max_texture_quality" },
            { "weapon_texture_limit", "weapon_max_texture_quality" },
            { "texture_distance_all", "tex_lod_scale_global" },
            { "texture_distance_high_mat", "tex_lod_scale_mat_high" },
            { "texture_distance_medium_mat", "tex_lod_scale_mat_med" },
            { "texture_distance_low_mat", "tex_lod_scale_mat_low" },
            { "texture_distance_buildings", "tex_lod_scale_buildings" },
            { "texture_distance_objects", "tex_lod_scale_objects" },
            { "texture_distance_hd_models", "tex_lod_scale_hd" },
            { "texture_distance_lone_hd", "tex_lod_scale_orphan_hd" },
            { "texture_distance_distant", "tex_lod_scale_lod" },
            { "texture_distance_far_1", "tex_lod_scale_slod1" },
            { "texture_distance_far_2", "tex_lod_scale_slod2" },
            { "texture_distance_far_3", "tex_lod_scale_slod3" },
            { "texture_distance_far_4", "tex_lod_scale_slod4" },
            { "texture_level_bias", "manual_mip_bias" },
            { "texture_upgrades_a_frame", "max_tex_upgrades_per_frame" },
        };

        /// <summary>Keys of another fork the engine has no equivalent for in settings.ini: language, pipeline cache
        /// and pipeline retention are set by the launcher; exposure, HUD scale/placement and NVAPI CVV do not exist
        /// in this engine. Removed only while they hold "default" (then they never changed anything).</summary>
        static readonly HashSet<string> DeadKeys = new HashSet<string>(new[]
        {
            "exposure", "hud_placement", "hud_scale", "keep_graphics_pipelines", "language", "nvapi_cvv", "pipeline_cache_dir"
        }, StringComparer.OrdinalIgnoreCase);

        public static List<string> MigrateStaleKeys(List<string> lines)
        {
            var present = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var l in lines) { string k, v; if (TryParseEntry(l, out k, out v)) present.Add(k); }
            var drop = new bool[lines.Count];
            var outLines = new List<string>(lines);
            bool any = false;
            for (int i = 0; i < lines.Count; i++)
            {
                string k, v;
                if (!TryParseEntry(lines[i], out k, out v)) continue;
                string nk;
                if (RenamedKeys.TryGetValue(k, out nk) && !present.Contains(nk))
                {
                    int at = lines[i].IndexOf(k, StringComparison.OrdinalIgnoreCase);
                    outLines[i] = lines[i].Substring(0, at) + nk + lines[i].Substring(at + k.Length);
                    present.Add(nk); any = true;
                    continue;
                }
                bool dead = DeadKeys.Contains(k) && string.Equals((v ?? "").Trim(), "default", StringComparison.OrdinalIgnoreCase);
                if (!dead && !RenamedKeys.ContainsKey(k)) continue;   // a renamed key whose new name is already set: drop the old one
                drop[i] = true; any = true;
                int j = i - 1;
                while (j >= 0 && lines[j].TrimStart().StartsWith(";")) { drop[j] = true; j--; }
                if (j >= 0 && lines[j].Trim().Length == 0) drop[j] = true;   // the blank line before the block
            }
            if (!any) return lines;
            var kept = new List<string>(lines.Count);
            for (int i = 0; i < outLines.Count; i++) if (!drop[i]) kept.Add(outLines[i]);
            return kept;
        }

        public static void SaveFrom(LauncherConfig cfg)
        {
            if (cfg == null) return;
            cfg.NormalizeState();
            lock (_iniLock)
            {
                string path = Paths.TitleSettingsFile;
                bool fileExists = File.Exists(path);

                var desired = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                desired["first_person"] = cfg.FirstPerson ? "on" : "default";
                desired["motion_blur"] = cfg.MotionBlur ? "default" : "off";
                desired["motion_blur_limit"] = (cfg.MotionBlurLimit == "default") ? "default" : cfg.MotionBlurLimit;
                desired["motion_blur_scale"] = (cfg.MotionBlurScale == "default") ? "default" : cfg.MotionBlurScale;
                desired["depth_of_field"] = cfg.DepthOfField ? "default" : "off";
                desired["vignette"] = cfg.Vignette ? "default" : "off";
                desired["aim_vignette"] = cfg.AimVignette ? "default" : "off";
                desired["dark_edges"] = cfg.DarkEdges ? "default" : "off";
                desired["heat_haze"] = cfg.HeatHaze ? "default" : "off";
                desired["draw_scale"] = (cfg.DrawScale == "default") ? "default" : cfg.DrawScale;
                desired["crowd_density"] = (cfg.CrowdDensity == "default") ? "default" : cfg.CrowdDensity;
                desired["traffic_density"] = (cfg.TrafficDensity == "default") ? "default" : cfg.TrafficDensity;

                // The picture settings F10 also changes (engine runners only): written here instead of the
                // environment so F10 can change them; F10's changes come back through LoadInto.
                var managed = new HashSet<string>(ManagedKeys, StringComparer.OrdinalIgnoreCase);
                var picture = AmerBackend.PictureValues(cfg);
                foreach (var kv in picture)
                {
                    desired[kv.Key] = kv.Value;
                    managed.Add(kv.Key);
                }

                // PS5 Pro (VODKA v0.8.0): its detail overrides live in [untested]. Turned off again, only the keys that
                // still hold the profile's value go back to default (a later F10 change of the player's stays).
                var pro = AmerBackend.Ps5ProValues(cfg);
                foreach (var kv in pro)
                {
                    desired[kv.Key] = kv.Value;
                    managed.Add(kv.Key);
                }
                bool proRevert = pro.Count == 0 && Ps5ProMarker.Has(path);

                bool anyNonDefault = false;
                foreach (var kv in desired)
                {
                    if (!string.Equals(kv.Value, "default", StringComparison.OrdinalIgnoreCase))
                    {
                        anyNonDefault = true;
                        break;
                    }
                }
                if (!fileExists && !anyNonDefault) return;

                string before = "";
                bool hasBom = false;
                if (fileExists)
                {
                    try
                    {
                        byte[] rawBytes = CoreServices.ReadAllBytesWithRetry(path);
                        hasBom = (rawBytes.Length >= 3 && rawBytes[0] == 0xEF && rawBytes[1] == 0xBB && rawBytes[2] == 0xBF);
                        int offset = hasBom ? 3 : 0;
                        before = Encoding.UTF8.GetString(rawBytes, offset, rawBytes.Length - offset);
                    }
                    catch { before = ""; hasBom = false; }
                }

                string source = (before.Length > 0 && before[0] == '\uFEFF') ? before.Substring(1) : before;
                string newline = (source.IndexOf("\r\n", StringComparison.Ordinal) >= 0 || source.Length == 0) ? "\r\n" : "\n";

                var lines = new List<string>();
                if (source.Length > 0)
                {
                    string norm = source.Replace("\r\n", "\n");
                    string[] split = norm.Split('\n');
                    int count = split.Length;
                    if (count > 0 && split[count - 1].Length == 0) count--;
                    for (int i = 0; i < count; i++) lines.Add(split[i]);
                }

                if (proRevert)
                {
                    var current = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < lines.Count; i++)
                    {
                        string ck, cv;
                        if (TryParseEntry(lines[i], out ck, out cv)) current[ck] = cv;
                    }
                    foreach (var kv in AmerBackend.Ps5ProDetail)
                    {
                        string cur;
                        if (current.TryGetValue(kv.Key, out cur) && string.Equals(cur, kv.Value, StringComparison.OrdinalIgnoreCase))
                        {
                            desired[kv.Key] = "default";
                            managed.Add(kv.Key);
                        }
                    }
                }

                // Keys an older engine template wrote that the current engine does not know ("unknown key ..., ignored"
                // at each start): renamed ones get their current name back, dead ones at "default" are removed.
                lines = MigrateStaleKeys(lines);

                var lastIdx = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < lines.Count; i++)
                {
                    string k, v;
                    if (TryParseEntry(lines[i], out k, out v) && managed.Contains(k))
                        lastIdx[k] = i;
                }

                var written = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var output = new List<string>(lines.Count + managed.Count);

                for (int i = 0; i < lines.Count; i++)
                {
                    string line = lines[i];
                    string k, v;
                    if (!TryParseEntry(line, out k, out v) || !managed.Contains(k))
                    {
                        output.Add(line);
                        continue;
                    }

                    string targetVal = desired[k];
                    int last;
                    if (targetVal != "default" && lastIdx.TryGetValue(k, out last) && last == i)
                    {
                        output.Add(RewriteLinePreservingComment(line, targetVal));
                        written.Add(k);
                    }
                    else
                    {
                        string commentOnly = ExtractInlineCommentOnly(line);
                        if (commentOnly != null) output.Add(commentOnly);
                    }
                }

                var orderedKeys = new[]
                {
                    "first_person",
                    "motion_blur",
                    "motion_blur_limit",
                    "motion_blur_scale",
                    "depth_of_field",
                    "vignette",
                    "aim_vignette",
                    "dark_edges",
                    "heat_haze",
                    "draw_scale",
                    "crowd_density",
                    "traffic_density",
                    "frame_rate",
                    "upscaler",
                    "upscaler_mode",
                    "upscaler_sharpening",
                    "frame_generation",
                    "frame_generator",
                    "reflex",
                    "texture_detail"
                };
                var additions = new List<string>();
                for (int i = 0; i < orderedKeys.Length; i++)
                {
                    string k = orderedKeys[i];
                    if (!desired.ContainsKey(k)) continue;
                    string targetVal = desired[k];
                    if (targetVal != "default" && !written.Contains(k))
                        additions.Add(k + " = " + targetVal);
                }

                if (additions.Count > 0)
                {
                    int picStart = -1;
                    for (int i = output.Count - 1; i >= 0; i--)
                    {
                        if (IsPictureSectionHeader(output[i]))
                        {
                            picStart = i;
                            break;
                        }
                    }

                    if (picStart >= 0)
                    {
                        int picEnd = output.Count;
                        for (int i = picStart + 1; i < output.Count; i++)
                        {
                            if (output[i].TrimStart().StartsWith("["))
                            {
                                picEnd = i;
                                break;
                            }
                        }
                        int insertAfter = picStart;
                        for (int i = picEnd - 1; i > picStart; i--)
                        {
                            string ek, ev;
                            if (TryParseEntry(output[i], out ek, out ev))
                            {
                                insertAfter = i;
                                break;
                            }
                        }
                        output.InsertRange(insertAfter + 1, additions);
                    }
                    else
                    {
                        if (output.Count > 0 && output[output.Count - 1].Length > 0)
                            output.Add("");
                        output.Add("[picture]");
                        output.AddRange(additions);
                    }
                }

                // PS5 Pro keys a file does not hold yet go to the end of [untested] (the engine matches keys, not sections).
                var untestedAdds = new List<string>();
                foreach (var kv in pro)
                    if (kv.Value != "default" && !written.Contains(kv.Key)) untestedAdds.Add(kv.Key + " = " + kv.Value);
                if (untestedAdds.Count > 0)
                {
                    int uStart = -1;
                    for (int i = 0; i < output.Count; i++)
                        if (string.Equals(output[i].Trim(), "[untested]", StringComparison.OrdinalIgnoreCase)) { uStart = i; break; }
                    if (uStart >= 0)
                    {
                        int uEnd = output.Count;
                        for (int i = uStart + 1; i < output.Count; i++)
                            if (output[i].TrimStart().StartsWith("[")) { uEnd = i; break; }
                        int insertAfter = uStart;
                        for (int i = uEnd - 1; i > uStart; i--)
                        {
                            string ek, ev;
                            if (TryParseEntry(output[i], out ek, out ev)) { insertAfter = i; break; }
                        }
                        output.InsertRange(insertAfter + 1, untestedAdds);
                    }
                    else
                    {
                        if (output.Count > 0 && output[output.Count - 1].Length > 0) output.Add("");
                        output.Add("[untested]");
                        output.AddRange(untestedAdds);
                    }
                }

                string after = (output.Count == 0)
                    ? ""
                    : (string.Join(newline, output.ToArray()) + newline);

                if (!fileExists || !string.Equals(source, after, StringComparison.Ordinal))
                    CoreServices.AtomicWriteAllText(path, after, hasBom ? Encoding.UTF8 : Paths.Utf8NoBom);
                if (pro.Count > 0) Ps5ProMarker.Set(path, true);
                else if (proRevert) Ps5ProMarker.Set(path, false);
            }
        }
    }

    /// <summary>Which title settings files the PS5 Pro profile was written into (a list in the launcher's own folder,
    /// never beside the save), so turning it off resets exactly those.</summary>
    public static class Ps5ProMarker
    {
        static string ListFile { get { return Path.Combine(Paths.GarudaAppData, "ps5pro-applied.txt"); } }

        static List<string> Read()
        {
            try { return File.Exists(ListFile) ? File.ReadAllLines(ListFile).Where(l => l.Trim().Length > 0).ToList() : new List<string>(); }
            catch { return new List<string>(); }
        }

        public static bool Has(string iniPath)
        {
            string full = Path.GetFullPath(iniPath);
            return Read().Any(l => string.Equals(l.Trim(), full, StringComparison.OrdinalIgnoreCase));
        }

        public static void Set(string iniPath, bool on)
        {
            try
            {
                string full = Path.GetFullPath(iniPath);
                var list = Read().Where(l => !string.Equals(l.Trim(), full, StringComparison.OrdinalIgnoreCase)).ToList();
                if (on) list.Add(full);
                if (list.Count == 0) { if (File.Exists(ListFile)) File.Delete(ListFile); return; }
                Directory.CreateDirectory(Paths.GarudaAppData);
                File.WriteAllLines(ListFile, list.ToArray(), Paths.Utf8NoBom);
            }
            catch { }
        }
    }

    public enum RuntimeState
    {
        Verified, // All files present and every SHA-256 matches pinned hash
        Present,  // All files present, unpinned/different SHA-256 (working Garuda SDK copy)
        Missing   // One or more required files are absent
    }

    public sealed class RuntimeMember
    {
        public string RelPath;
        public string ArchiveEntry;
        public string[] KnownSha256s;

        public RuntimeMember(string relPath, string archiveEntry, params string[] knownSha256s)
        {
            RelPath = relPath;
            ArchiveEntry = archiveEntry;
            KnownSha256s = knownSha256s ?? new string[0];
        }
    }

    public sealed class RuntimePackageStatus
    {
        public string Id;
        public string Title;
        public string Tag;
        public string FolderHint;
        public string DescriptionId;
        public string DescriptionEn;
        public string ResolvedDir;
        public RuntimeState State;
        public List<string> MissingFiles = new List<string>();
        public List<string> UnpinnedFiles = new List<string>();
        public string FirstShaPrefix = "";
        public string SourceUrl = "";
        public string ArchivePin = "";
        public List<RuntimeMember> Members = new List<RuntimeMember>();
    }

    public enum RuntimeInstallStage
    {
        Preparing,
        Downloading,
        Extracting,
        Verifying,
        Installing
    }

    public static class RuntimeManager
    {
        private const string InstallStagePrefix = "GARUDA_RUNTIME_STAGE=";

        private sealed class PackageDef
        {
            public string Id;
            public string Title;
            public string Tag;
            public string FolderHint;
            public string DescriptionId;
            public string DescriptionEn;
            public string SourceUrl;
            public string ArchivePin;
            public bool IsFilesSource;
            public Func<LauncherConfig, string> ResolveDir;
            public RuntimeMember[] Members;
        }

        private static readonly PackageDef[] Packages = new[]
        {
            new PackageDef
            {
                Id = "agility",
                Title = "Direct3D 12 Agility SDK 1.620.2",
                Tag = "Core D3D12",
                FolderHint = @"D3D12\",
                DescriptionId = "Runtime Direct3D 12 Microsoft (mendukung Shader Model 6.6 pada Windows 10/11).",
                DescriptionEn = "Microsoft's Direct3D 12 runtime (Shader Model 6.6 support).",
                SourceUrl = "https://api.nuget.org/v3-flatcontainer/microsoft.direct3d.d3d12/1.620.2/microsoft.direct3d.d3d12.1.620.2.nupkg",
                ArchivePin = "",
                IsFilesSource = false,
                ResolveDir = delegate(LauncherConfig cfg) { return Paths.GetD3D12Dir(cfg != null ? cfg.RunnerPath : ""); },
                Members = new[]
                {
                    new RuntimeMember("D3D12Core.dll", "build/native/bin/x64/D3D12Core.dll",
                        "70A6D47D335B4A15180544C01A35B84474522A369DC582D85FE057313A3AEAA0",
                        "8A23D826B25B4329522FF451CB52B7F2B34D7F2913CFEB878371CE8BD765FE2D")
                }
            },
            new PackageDef
            {
                Id = "dlss",
                Title = "NVIDIA DLSS 310.9.16",
                Tag = "RTX Upscaling",
                FolderHint = @"nvidia-sdk\Streamline\bin\x64\",
                DescriptionId = "DLSS Super Resolution (nvngx_dlss.dll) untuk GPU GeForce RTX.",
                DescriptionEn = "DLSS upscaling for GeForce RTX.",
                SourceUrl = "https://github.com/NVIDIA/DLSS/raw/9981c6350dc58c0ce21f024fd65e31e851c31689/lib/Windows_x86_64/rel",
                ArchivePin = "",
                IsFilesSource = true,
                ResolveDir = delegate(LauncherConfig cfg) { return ResolveStreamlineBinDir(); },
                Members = new[]
                {
                    new RuntimeMember("nvngx_dlss.dll", "",
                        "d00b5b0ab29c3ca101b70c3a5ecb3a01b7ef33766a3383a28a18623083e6123e")
                }
            },
            new PackageDef
            {
                Id = "dlss-rr",
                Title = "NVIDIA DLSS Ray Reconstruction 310.9.16",
                Tag = "RTX Ray Reconstruction",
                FolderHint = @"nvidia-sdk\Streamline\bin\x64\",
                DescriptionId = "Denoiser DLSS Ray Reconstruction (nvngx_dlssd.dll) — eksperimental, memerlukan Hardware Ray Tracing.",
                DescriptionEn = "DLSS Ray Reconstruction denoiser (nvngx_dlssd.dll) — experimental; requires Hardware Ray Tracing.",
                SourceUrl = "https://github.com/NVIDIA/DLSS/raw/9981c6350dc58c0ce21f024fd65e31e851c31689/lib/Windows_x86_64/rel",
                ArchivePin = "",
                IsFilesSource = true,
                ResolveDir = delegate(LauncherConfig cfg) { return ResolveStreamlineBinDir(); },
                Members = new[]
                {
                    new RuntimeMember("nvngx_dlssd.dll", "",
                        "b49435ae346f227feafe7bbe937d88277ea0ee7323975ec06488f377fdb46cee")
                }
            },
            new PackageDef
            {
                Id = "dlss-int8",
                Title = "DLSS INT8 Accelerator 0.4.3-bugfix2",
                Tag = "RTX 20/30 INT8 Acceleration",
                FolderHint = @"dlss-int8\",
                DescriptionId = "Akselerasi Tensor Core INT8 untuk DLSS SR & Ray Reconstruction pada RTX 20/30 (sdli1995/dlssg_for_sm86).",
                DescriptionEn = "Hardware INT8 Tensor Core acceleration for DLSS SR & Ray Reconstruction on GeForce RTX 20/30 (sdli1995/dlssg_for_sm86).",
                SourceUrl = "https://github.com/sdli1995/dlssg_for_sm86/releases/download/0.4.3-bugfix2/dlssg-release-0.4.3-bugfix2-x64.zip",
                ArchivePin = "032735c063d372d52961ca4583d449fa2f800be74d5d6373da3ee9b574bc0860",
                IsFilesSource = false,
                ResolveDir = delegate(LauncherConfig cfg) { return Paths.GetDlssInt8Dir(cfg != null ? cfg.RunnerPath : ""); },
                Members = new[]
                {
                    new RuntimeMember("dlssg_sm86.dll", "version.dll", "898190fe1521027cd6b3a2a881a2558a993be7dbf9c94ec90c6128e36f634a56"),
                    new RuntimeMember(@"dlssg_sm86\backend\sm86_backend.dll", "dlssg_sm86/backend/sm86_backend.dll", "2e73ff16db16cf75bd9aecfdbe918520c112db4595572602bab0be311e472fdb"),
                    new RuntimeMember(@"dlssg_sm86\kernels\fg_kernels.dll", "dlssg_sm86/kernels/fg_kernels.dll", "1b98a185873edefbfac0fbc2874b1da85289b84c963d340f87c7cc5e7eaff7b3"),
                    new RuntimeMember(@"dlssg_sm86\runtime\nvngx_dlssg.dll", "dlssg_sm86/runtime/nvngx_dlssg.dll", "cadee1aa6db3907babdc3285da2aebc4553d92b89c38ba3eae8abd8bba1bea72"),
                    new RuntimeMember(@"dlssg_sm86\sr\nvngx_dlss.dll", "dlssg_sm86/sr/nvngx_dlss.dll", "858ccff96360c3098db9264cd6f13d04a027e09b6ce7ad5bbc297570e824b4f2"),
                    new RuntimeMember(@"dlssg_sm86\sr\sr_kernels.dll", "dlssg_sm86/sr/sr_kernels.dll", "da77fb2ee39137145545511b68a179c85942b32615ddc615dcc4807a9c48801c"),
                    new RuntimeMember(@"dlssg_sm86\rr\nvngx_dlssd.dll", "dlssg_sm86/rr/nvngx_dlssd.dll", "8be37e0da7a04852a84e45315f7d231ca59a3c3c71f6b4ea9680e883966b3cbf"),
                    new RuntimeMember(@"dlssg_sm86\rr\rr_kernels.dll", "dlssg_sm86/rr/rr_kernels.dll", "66450c1e516c8341323adb95eb4b872b8165ee6bec0edc0c7919368c94d4cc7a"),
                    new RuntimeMember("THIRD_PARTY_NOTICES.txt", "THIRD_PARTY_NOTICES.txt", "4963071aad4988b4b2323a35eb36ae0fbb23faba3d50be03cf0d85313f5206b9")
                }
            },
            new PackageDef
            {
                Id = "fsr",
                Title = "AMD FidelityFX 2.4.0",
                Tag = "Universal FSR",
                FolderHint = @"amd-fidelityfx\",
                DescriptionId = "Upscaling FSR & Frame Generation 2x universal untuk semua GPU Direct3D 12.",
                DescriptionEn = "FSR upscaling and universal 2x frame generation for any Direct3D 12 GPU.",
                SourceUrl = "https://github.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK/raw/7539ae8b6568ad29ed78a753404351daf3b5cca7/Kits/FidelityFX/signedbin",
                ArchivePin = "",
                IsFilesSource = true,
                ResolveDir = delegate(LauncherConfig cfg) { return ResolveFidelityFxDir(); },
                Members = new[]
                {
                    new RuntimeMember("amd_fidelityfx_loader_dx12.dll", "", "e2191d3c0828be45eb8affd4e3ec0378f2293adc345b772a7170edcf3b021ecb"),
                    new RuntimeMember("amd_fidelityfx_upscaler_dx12.dll", "", "aad4fccccb29084a655f9a4f9f613bd22c8c03fb4a0f8840148cc6543b4ccace"),
                    new RuntimeMember("amd_fidelityfx_framegeneration_dx12.dll", "", "e6843252f58b0341a0d80f6a20bc0d840643ee95bc48c22cac08745344577bb6")
                }
            },
            new PackageDef
            {
                Id = "xess",
                Title = "Intel XeSS 3.0.2",
                Tag = "XeSS SR + FG + XeLL",
                FolderHint = @"xess\",
                DescriptionId = "Intel XeSS Super Resolution & Frame Generation + XeLL (2x pada NVIDIA/AMD, 2x-4x pada Intel Arc).",
                DescriptionEn = "Intel XeSS Super Resolution and Frame Generation + XeLL (2x on NVIDIA/AMD, 2x-4x on Intel Arc).",
                SourceUrl = "https://github.com/intel/xess/releases/download/v3.0.2/XeSS_SDK_3.0.2.zip",
                ArchivePin = "88b8a373f30e33f3558a77a93e634f11b8132fc3047ea1a8edeead32b8471990",
                IsFilesSource = false,
                ResolveDir = delegate(LauncherConfig cfg) { return Paths.IntelXeSSDir; },
                Members = new[]
                {
                    new RuntimeMember("libxess.dll", "bin/libxess.dll", "251659dd84a3e84de67c886a4186e01f3eca49b00641906fe38bb6b807e5d5b7"),
                    new RuntimeMember("libxess_fg.dll", "bin/libxess_fg.dll", "ec5e0c65e075570c6ede72618bb666d0be0c2e10b2ea9762c0fe8cb8e375ab27"),
                    new RuntimeMember("libxell.dll", "bin/libxell.dll", "d2030dcd694fda8f2ec7e044b13e6db8f0b56d4ba9113a5efad334e3f3ded8c7"),
                    new RuntimeMember("LICENSE.txt", "LICENSE.txt", "784be42c39a4a4d03cf85d88e15e59d75828fca773ce45b8dbfffbd7eaf208df")
                }
            },
            new PackageDef
            {
                Id = "streamline",
                Title = "NVIDIA Streamline 2.14.16",
                Tag = "DLSS Frame Gen + Reflex",
                FolderHint = @"nvidia-sdk\Streamline\bin\x64\",
                DescriptionId = "DLSS Frame Generation & Reflex native (RTX 40/50 native; RTX 20/30 dengan MFG-Unlocker).",
                DescriptionEn = "Native DLSS frame generation and Reflex (RTX 40/50 native; RTX 20/30 with MFG-Unlocker).",
                SourceUrl = "https://github.com/NVIDIA-RTX/Streamline/releases/download/v2.14.16/streamline-sdk-v2.14.16.zip",
                ArchivePin = "32041e51db0cab709a271b72a352281b690c2abbd669a827809401a5dd23956b",
                IsFilesSource = false,
                ResolveDir = delegate(LauncherConfig cfg) { return ResolveStreamlineBinDir(); },
                Members = new[]
                {
                    new RuntimeMember("sl.interposer.dll", "bin/x64/sl.interposer.dll", "b1d7395aebd7b9722841d64dcf7433680020b6a8e421f851c16d5ba0c2182edf"),
                    new RuntimeMember("sl.common.dll", "bin/x64/sl.common.dll", "38eea3b4209afc455636ea372b5933d65fcc13becec6c84d101dcfc4d8648f75"),
                    new RuntimeMember("sl.dlss_g.dll", "bin/x64/sl.dlss_g.dll", "3ed9538df724993bea8a050195a6a78b9c8c8a566d5b05ade477aab3c390e90f"),
                    new RuntimeMember("sl.reflex.dll", "bin/x64/sl.reflex.dll", "443577e869352436ff7ec8f4d9c90418d3e95368436ce219261e0f4f07a38122"),
                    new RuntimeMember("sl.pcl.dll", "bin/x64/sl.pcl.dll", "5698c38e722318681f215c9fe68e45b9bedd51378acc699d8eee26e961e57770"),
                    new RuntimeMember("nvngx_dlssg.dll", "bin/x64/nvngx_dlssg.dll", "8d59d49b36410dd6b62fef2503a5871d347415bd85d943fa0848563a95dd50c7")
                }
            },
            new PackageDef
            {
                Id = "mfg",
                Title = "Universal MFG-Unlocker 1.7.3",
                Tag = "RTX 20/30/40 DLSS FG Unlocker",
                FolderHint = @"mfg-unlocker\",
                DescriptionId = "Membuka native Streamline DLSS Frame Generation (2x-4x) pada GPU GeForce RTX 20/30/40 (dashdogy/MFG-Unlocker).",
                DescriptionEn = "Unlocks native Streamline DLSS Frame Generation (2x-4x) on GeForce RTX 20/30/40 series (dashdogy/MFG-Unlocker).",
                SourceUrl = "https://github.com/dashdogy/MFG-Unlocker/releases/download/v1.7.3/MFGUnlocker-v1.7.3.zip",
                ArchivePin = "004a22747fd00aa0ea906b5d9a6f2f7ef35578631b7f3849da73cba811cd1222",
                IsFilesSource = false,
                ResolveDir = delegate(LauncherConfig cfg) { return Paths.MfgUnlockerDir; },
                Members = new[]
                {
                    new RuntimeMember("MFGUnlocker.dll", "MFGUnlocker.dll",
                        "ae31d1d40ad47c017e7a61c94b40ee828475ebc544bf4a84711c70b7fa46db7c",
                        "A9B1C01727FA72763BEF8F604E44EC165CE1C98272DE00719572B766A11CF28F")
                }
            }
        };

        private static string ResolveStreamlineBinDir()
        {
            if (File.Exists(Path.Combine(Paths.NvidiaSdkBinDir, "sl.interposer.dll")) ||
                Directory.Exists(Paths.NvidiaSdkBinDir))
                return Paths.NvidiaSdkBinDir;
            string repoDlss = Path.Combine(Paths.RepoRoot, @"bin\dlss");
            if (File.Exists(Path.Combine(repoDlss, "sl.interposer.dll"))) return repoDlss;
            return Paths.NvidiaSdkBinDir;
        }

        private static string ResolveFidelityFxDir()
        {
            if (File.Exists(Path.Combine(Paths.AmdFidelityFxDir, "amd_fidelityfx_loader_dx12.dll")) ||
                Directory.Exists(Paths.AmdFidelityFxDir))
                return Paths.AmdFidelityFxDir;
            string repoFsr = Path.Combine(Paths.RepoRoot, @"bin\fsr");
            if (File.Exists(Path.Combine(repoFsr, "amd_fidelityfx_loader_dx12.dll"))) return repoFsr;
            return Paths.AmdFidelityFxDir;
        }

        private static string ComputeFileSha256(string filePath)
        {
            try
            {
                using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var sha = SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(fs);
                    var sb = new StringBuilder(hash.Length * 2);
                    for (int i = 0; i < hash.Length; i++)
                        sb.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
                    return sb.ToString();
                }
            }
            catch { return ""; }
        }

        /// <summary>
        /// 100% READ-ONLY inspection of all 8 Garuda runtime packages (including Intel XeSS 3.0.2). Never writes, modifies, or creates directories/files.
        /// </summary>
        public static List<RuntimePackageStatus> InspectAll(LauncherConfig cfg)
        {
            var list = new List<RuntimePackageStatus>();
            bool amerEng = cfg != null && AmerBackend.IsAmer(cfg.RunnerPath ?? "");
            for (int i = 0; i < Packages.Length; i++)
            {
                PackageDef def = Packages[i];
                // The performance engine reads no INT8 accelerator, XeSS or Ray Reconstruction: not listed there.
                if (amerEng && !AmerBackend.IsVodka(cfg.RunnerPath) && (def.Id == "dlss-int8" || def.Id == "dlss-rr" || (def.Id == "xess" && !AmerBackend.HasXess(cfg.RunnerPath)))) continue;
                string dir = def.ResolveDir(cfg);
                var st = new RuntimePackageStatus
                {
                    Id = def.Id,
                    Title = def.Title,
                    Tag = def.Tag,
                    FolderHint = def.FolderHint,
                    DescriptionId = def.DescriptionId,
                    DescriptionEn = def.DescriptionEn,
                    ResolvedDir = dir,
                    SourceUrl = def.SourceUrl,
                    ArchivePin = def.ArchivePin
                };
                for (int m = 0; m < def.Members.Length; m++)
                {
                    RuntimeMember mem = def.Members[m];
                    st.Members.Add(mem);
                    string full = Path.Combine(dir, mem.RelPath);
                    if (!File.Exists(full))
                    {
                        st.MissingFiles.Add(mem.RelPath);
                    }
                    else
                    {
                        string sha = ComputeFileSha256(full);
                        if (string.IsNullOrEmpty(st.FirstShaPrefix) && sha.Length >= 8)
                            st.FirstShaPrefix = sha.Substring(0, 8);
                        bool matched = false;
                        for (int k = 0; k < mem.KnownSha256s.Length; k++)
                        {
                            if (string.Equals(sha, mem.KnownSha256s[k], StringComparison.OrdinalIgnoreCase))
                            {
                                matched = true;
                                break;
                            }
                        }
                        if (!matched) st.UnpinnedFiles.Add(mem.RelPath);
                    }
                }

                if (st.MissingFiles.Count > 0)
                    st.State = RuntimeState.Missing;
                else if (st.UnpinnedFiles.Count > 0)
                    st.State = RuntimeState.Present;
                else
                    st.State = RuntimeState.Verified;

                list.Add(st);
            }
            return list;
        }

        private static string PsEscape(string s)
        {
            return "'" + (s ?? "").Replace("'", "''") + "'";
        }

        private static bool RunPsScript(string scriptBody, Action<string> log)
        {
            string tmp = Path.Combine(Path.GetTempPath(), "garuda_rt_" + Guid.NewGuid().ToString("N") + ".ps1");
            try
            {
                File.WriteAllText(tmp, scriptBody, Encoding.UTF8);
                var psi = new ProcessStartInfo("powershell.exe",
                    // (A command line takes double quotes: single quotes would stay part of the path for -File.)
                    "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + tmp + "\"")
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };
                using (var p = new Process())
                {
                    p.StartInfo = psi;
                    p.OutputDataReceived += delegate(object s, DataReceivedEventArgs ev)
                    {
                        if (ev.Data != null && log != null) log(ev.Data);
                    };
                    p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs ev)
                    {
                        if (ev.Data != null && log != null) log("[ERR] " + ev.Data);
                    };
                    if (!p.Start()) return false;
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    p.WaitForExit();
                    return p.ExitCode == 0;
                }
            }
            catch (Exception ex)
            {
                if (log != null) log("[ERR] " + ex.Message);
                return false;
            }
            finally
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            }
        }

        /// <summary>
        /// Installs or repairs a single runtime package ONLY when explicitly requested by user click.
        /// </summary>
        public static bool InstallPackage(RuntimePackageStatus pkg, LauncherConfig cfg, Action<string> log,
            Action<RuntimeInstallStage> progress = null)
        {
            if (pkg == null) return false;
            PackageDef def = null;
            for (int i = 0; i < Packages.Length; i++)
            {
                if (Packages[i].Id == pkg.Id) { def = Packages[i]; break; }
            }
            if (def == null) return false;

            string dir = pkg.ResolvedDir;
            if (log != null) log("Installing " + pkg.Title + " -> " + dir);

            var sb = new StringBuilder();
            sb.AppendLine("$ErrorActionPreference = 'Stop'");
            sb.AppendLine("$ProgressPreference = 'SilentlyContinue'");
            sb.AppendLine("[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12");
            sb.AppendLine("$dest = " + PsEscape(dir));
            sb.AppendLine("New-Item -ItemType Directory -Force -Path $dest | Out-Null");
            sb.AppendLine("function Get-RuntimeDownload([string]$url, [string]$file) {");
            sb.AppendLine("  Write-Output '" + InstallStagePrefix + "Downloading'");
            sb.AppendLine("  if (Get-Command curl.exe -ErrorAction SilentlyContinue) {");
            sb.AppendLine("    & curl.exe --location --fail --silent --show-error --connect-timeout 20 --max-time 600 --retry 2 --retry-max-time 600 --output $file $url");
            sb.AppendLine("    if ($LASTEXITCODE -ne 0) { throw ('Download failed: ' + $url) }");
            sb.AppendLine("  } else { Invoke-WebRequest -Uri $url -OutFile $file -UseBasicParsing -TimeoutSec 600 }");
            sb.AppendLine("}");
            sb.AppendLine("$stagingDir = Join-Path $dest ('.garuda-stage-' + [Guid]::NewGuid().ToString('N'))");
            sb.AppendLine("New-Item -ItemType Directory -Path $stagingDir | Out-Null");
            sb.AppendLine("$changes = New-Object 'System.Collections.Generic.List[object]'");
            sb.AppendLine("try {");
            if (!def.IsFilesSource)
            {
                sb.AppendLine("  Add-Type -AssemblyName System.IO.Compression.FileSystem");
                sb.AppendLine("  $archive = Join-Path $stagingDir 'runtime.zip'");
                sb.AppendLine("  Write-Output ('Downloading archive: ' + " + PsEscape(def.SourceUrl) + ")");
                sb.AppendLine("  Get-RuntimeDownload " + PsEscape(def.SourceUrl) + " $archive");
                if (!string.IsNullOrEmpty(def.ArchivePin))
                {
                    sb.AppendLine("  Write-Output '" + InstallStagePrefix + "Verifying'");
                    sb.AppendLine("  $hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash");
                    sb.AppendLine("  if ($hash -ne " + PsEscape(def.ArchivePin) + ") { throw ('Archive SHA-256 mismatch: ' + $hash) }");
                }
                sb.AppendLine("  $zip = [IO.Compression.ZipFile]::OpenRead($archive)");
            }

            foreach (RuntimeMember m in def.Members)
            {
                sb.AppendLine("  $from = Join-Path $stagingDir " + PsEscape(m.RelPath));
                sb.AppendLine("  New-Item -ItemType Directory -Force -Path (Split-Path $from) | Out-Null");
                if (def.IsFilesSource)
                {
                    string fileUrl = def.SourceUrl.TrimEnd('/') + "/" + m.RelPath.Replace('\\', '/');
                    sb.AppendLine("  Write-Output ('Downloading ' + " + PsEscape(m.RelPath) + ")");
                    sb.AppendLine("  Get-RuntimeDownload " + PsEscape(fileUrl) + " $from");
                }
                else
                {
                    sb.AppendLine("  Write-Output '" + InstallStagePrefix + "Extracting'");
                    sb.AppendLine("  $entry = $zip.Entries | Where-Object { $_.FullName -eq " + PsEscape(m.ArchiveEntry) + " } | Select-Object -First 1");
                    sb.AppendLine("  if (-not $entry) { throw ('Missing archive member: ' + " + PsEscape(m.ArchiveEntry) + ") }");
                    sb.AppendLine("  [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $from)");
                }
                sb.AppendLine("  Write-Output '" + InstallStagePrefix + "Verifying'");
                sb.AppendLine("  $hash = (Get-FileHash -LiteralPath $from -Algorithm SHA256).Hash");
                sb.AppendLine("  if (@(" + string.Join(", ", m.KnownSha256s.Select(PsEscape)) + ") -notcontains $hash) { throw ('SHA-256 mismatch for ' + " + PsEscape(m.RelPath) + " + ': ' + $hash) }");
                sb.AppendLine("  $changes.Add([pscustomobject]@{ From = $from; To = (Join-Path $dest " + PsEscape(m.RelPath) + "); Backup = $null; Installed = $false })");
            }
            // Keep the installed package intact until every download has passed verification.
            sb.AppendLine("  if ($zip) { $zip.Dispose(); $zip = $null }");
            sb.AppendLine("  Write-Output '" + InstallStagePrefix + "Installing'");
            sb.AppendLine("  $lockFile = [IO.File]::Open((Join-Path $dest '.garuda-runtime-lock'), 'OpenOrCreate', 'ReadWrite', 'None')");
            sb.AppendLine("  foreach ($change in $changes) {");
            sb.AppendLine("    New-Item -ItemType Directory -Force -Path (Split-Path $change.To) | Out-Null");
            sb.AppendLine("    if ([IO.File]::Exists($change.To)) {");
            sb.AppendLine("      $backup = $change.To + '.old.' + [Guid]::NewGuid().ToString('N')");
            sb.AppendLine("      [IO.File]::Move($change.To, $backup)");
            sb.AppendLine("      $change.Backup = $backup");
            sb.AppendLine("    }");
            sb.AppendLine("    [IO.File]::Move($change.From, $change.To)");
            sb.AppendLine("    $change.Installed = $true");
            sb.AppendLine("  }");
            sb.AppendLine("  foreach ($change in $changes) {");
            sb.AppendLine("    if ($change.Backup) { Remove-Item -LiteralPath $change.Backup -Force -ErrorAction SilentlyContinue }");
            sb.AppendLine("  }");
            sb.AppendLine("} catch {");
            sb.AppendLine("  for ($i = $changes.Count - 1; $i -ge 0; $i--) {");
            sb.AppendLine("    $change = $changes[$i]");
            sb.AppendLine("    try {");
            sb.AppendLine("      if ($change.Installed) { [IO.File]::Delete($change.To) }");
            sb.AppendLine("      if ($change.Backup) { [IO.File]::Move($change.Backup, $change.To) }");
            sb.AppendLine("    } catch { Write-Output ('[ERR] Could not restore ' + $change.To + ': ' + $_.Exception.Message) }");
            sb.AppendLine("  }");
            sb.AppendLine("  throw");
            sb.AppendLine("} finally {");
            sb.AppendLine("  if ($zip) { $zip.Dispose() }");
            sb.AppendLine("  if ($lockFile) { $lockFile.Dispose() }");
            sb.AppendLine("  Remove-Item -LiteralPath $stagingDir -Recurse -Force -ErrorAction SilentlyContinue");
            sb.AppendLine("}");
            sb.AppendLine("Write-Output ('Installed ' + " + PsEscape(pkg.Title) + ")");
            return RunPsScript(sb.ToString(), delegate(string line)
            {
                if (line.StartsWith(InstallStagePrefix, StringComparison.Ordinal))
                {
                    RuntimeInstallStage stage;
                    if (progress != null && Enum.TryParse(line.Substring(InstallStagePrefix.Length), out stage))
                        progress(stage);
                    return;
                }
                if (log != null) log(line);
            });
        }

        /// <summary>
        /// Imports local files or ZIP/NUPKG archive into the package directory ONLY on explicit user selection.
        /// </summary>
        public static bool ImportPackageFiles(RuntimePackageStatus pkg, string[] files, Action<string> log)
        {
            if (pkg == null || files == null || files.Length == 0) return false;
            PackageDef def = null;
            for (int i = 0; i < Packages.Length; i++)
            {
                if (Packages[i].Id == pkg.Id) { def = Packages[i]; break; }
            }
            if (def == null) return false;

            string dir = pkg.ResolvedDir;
            try { Directory.CreateDirectory(dir); }
            catch (Exception ex) { if (log != null) log("[ERR] " + ex.Message); return false; }

            bool anyOk = false;
            for (int i = 0; i < files.Length; i++)
            {
                string src = files[i];
                if (string.IsNullOrEmpty(src) || !File.Exists(src)) continue;
                string ext = Path.GetExtension(src);
                if (string.Equals(ext, ".zip", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(ext, ".nupkg", StringComparison.OrdinalIgnoreCase))
                {
                    var sb = new StringBuilder();
                    sb.AppendLine("$ErrorActionPreference = 'Stop'");
                    sb.AppendLine("Add-Type -AssemblyName System.IO.Compression.FileSystem");
                    sb.AppendLine("$zip = [IO.Compression.ZipFile]::OpenRead(" + PsEscape(src) + ")");
                    sb.AppendLine("try {");
                    foreach (RuntimeMember m in def.Members)
                    {
                        if (string.IsNullOrEmpty(m.ArchiveEntry)) continue;
                        string target = Path.Combine(dir, m.RelPath);
                        sb.AppendLine("  $entry = $zip.Entries | Where-Object { $_.FullName -eq " + PsEscape(m.ArchiveEntry) + " -or $_.Name -eq " + PsEscape(Path.GetFileName(m.RelPath)) + " } | Select-Object -First 1");
                        sb.AppendLine("  if ($entry) {");
                        sb.AppendLine("    $t = " + PsEscape(target));
                        sb.AppendLine("    New-Item -ItemType Directory -Force -Path (Split-Path $t) | Out-Null");
                        sb.AppendLine("    [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $t, $true)");
                        sb.AppendLine("    Write-Output ('Imported ' + " + PsEscape(m.RelPath) + ")");
                        sb.AppendLine("  }");
                    }
                    sb.AppendLine("} finally { $zip.Dispose() }");
                    if (RunPsScript(sb.ToString(), log)) anyOk = true;
                }
                else
                {
                    string srcName = Path.GetFileName(src);
                    string sha = ComputeFileSha256(src);
                    RuntimeMember matched = null;
                    for (int m = 0; m < def.Members.Length; m++)
                    {
                        for (int k = 0; k < def.Members[m].KnownSha256s.Length; k++)
                        {
                            if (string.Equals(sha, def.Members[m].KnownSha256s[k], StringComparison.OrdinalIgnoreCase))
                            {
                                matched = def.Members[m];
                                break;
                            }
                        }
                        if (matched != null) break;
                    }
                    if (matched == null)
                    {
                        for (int m = 0; m < def.Members.Length; m++)
                        {
                            if (string.Equals(Path.GetFileName(def.Members[m].RelPath), srcName, StringComparison.OrdinalIgnoreCase))
                            {
                                matched = def.Members[m];
                                break;
                            }
                        }
                    }
                    if (matched != null)
                    {
                        string dst = Path.Combine(dir, matched.RelPath);
                        Directory.CreateDirectory(Path.GetDirectoryName(dst));
                        File.Copy(src, dst, true);
                        if (log != null) log("Imported " + matched.RelPath + " -> " + dst);
                        anyOk = true;
                    }
                    else
                    {
                        if (log != null) log("[WARN] Skipped unrecognized file: " + srcName);
                    }
                }
            }
            return anyOk;
        }
    }

    public sealed class BindingItem
    {
        public string Key;
        public string LabelId;
        public string LabelEn;
        public string Value;
        public string DefaultValue;
        public double PinX;
        public double PinY;
        public double BoxX;
        public double BoxY;
        public int XInputMask;
        public string SpecialTag;
    }

    public static class BindingsStore
    {
        public static List<BindingItem> CreateDefaults()
        {
            return new List<BindingItem>
            {
                new BindingItem { Key="LT", LabelId="LT (Bidik / Rem)", LabelEn="LT (Aim / Brake)", DefaultValue="Mouse2", PinX=175, PinY=72, BoxX=10, BoxY=16, SpecialTag="LT" },
                new BindingItem { Key="LB", LabelId="LB (Senjata / Radio)", LabelEn="LB (Weapon / Radio)", DefaultValue="Tab", PinX=165, PinY=104, BoxX=10, BoxY=54, XInputMask=0x0100 },
                new BindingItem { Key="MoveUp", LabelId="Stick Kiri Atas", LabelEn="Left Stick Up", DefaultValue="W", PinX=170, PinY=150, BoxX=10, BoxY=102, SpecialTag="LS_U" },
                new BindingItem { Key="MoveLeft", LabelId="Stick Kiri Kiri", LabelEn="Left Stick Left", DefaultValue="A", PinX=148, PinY=170, BoxX=10, BoxY=136, SpecialTag="LS_L" },
                new BindingItem { Key="MoveDown", LabelId="Stick Kiri Bawah", LabelEn="Left Stick Down", DefaultValue="S", PinX=170, PinY=190, BoxX=10, BoxY=170, SpecialTag="LS_D" },
                new BindingItem { Key="MoveRight", LabelId="Stick Kiri Kanan", LabelEn="Left Stick Right", DefaultValue="D", PinX=192, PinY=170, BoxX=10, BoxY=204, SpecialTag="LS_R" },
                new BindingItem { Key="LS", LabelId="LS (Klik Stick / Jongkok)", LabelEn="LS (Stick Click / Stealth)", DefaultValue="Ctrl", PinX=170, PinY=170, BoxX=10, BoxY=242, XInputMask=0x0040 },
                new BindingItem { Key="DpadUp", LabelId="D-Pad Atas (HP)", LabelEn="D-Pad Up (Phone)", DefaultValue="Up", PinX=222, PinY=216, BoxX=10, BoxY=282, XInputMask=0x0001 },
                new BindingItem { Key="DpadLeft", LabelId="D-Pad Kiri", LabelEn="D-Pad Left", DefaultValue="Left", PinX=206, PinY=232, BoxX=10, BoxY=316, XInputMask=0x0004 },
                new BindingItem { Key="DpadDown", LabelId="D-Pad Bawah", LabelEn="D-Pad Down", DefaultValue="Down", PinX=222, PinY=248, BoxX=124, BoxY=316, XInputMask=0x0002 },
                new BindingItem { Key="DpadRight", LabelId="D-Pad Kanan", LabelEn="D-Pad Right", DefaultValue="Right", PinX=238, PinY=232, BoxX=238, BoxY=316, XInputMask=0x0008 },
                new BindingItem { Key="View", LabelId="View (Kamera)", LabelEn="View (Camera)", DefaultValue="V", PinX=246, PinY=166, BoxX=195, BoxY=16, XInputMask=0x0020 },
                new BindingItem { Key="Menu", LabelId="Menu (Pause)", LabelEn="Menu (Pause)", DefaultValue="Esc", PinX=314, PinY=166, BoxX=305, BoxY=16, XInputMask=0x0010 },
                new BindingItem { Key="RT", LabelId="RT (Tembak / Gas)", LabelEn="RT (Fire / Gas)", DefaultValue="Mouse1", PinX=385, PinY=72, BoxX=450, BoxY=16, SpecialTag="RT" },
                new BindingItem { Key="RB", LabelId="RB (Cover / Rem Tangan)", LabelEn="RB (Cover / Handbrake)", DefaultValue="Q", PinX=395, PinY=104, BoxX=450, BoxY=54, XInputMask=0x0200 },
                new BindingItem { Key="Y", LabelId="Y (Masuk Kendaraan)", LabelEn="Y (Enter Vehicle)", DefaultValue="F", PinX=390, PinY=144, BoxX=450, BoxY=106, XInputMask=0x8000 },
                new BindingItem { Key="X", LabelId="X (Lompat / Panjat)", LabelEn="X (Jump / Climb)", DefaultValue="Space", PinX=366, PinY=168, BoxX=450, BoxY=146, XInputMask=0x4000 },
                new BindingItem { Key="B", LabelId="B (Reload / Batal)", LabelEn="B (Reload / Back)", DefaultValue="R, Backspace", PinX=414, PinY=168, BoxX=450, BoxY=186, XInputMask=0x2000 },
                new BindingItem { Key="A", LabelId="A (Lari / Pilih)", LabelEn="A (Sprint / Accept)", DefaultValue="Shift, Enter", PinX=390, PinY=192, BoxX=450, BoxY=226, XInputMask=0x1000 },
                new BindingItem { Key="RS", LabelId="RS (Lihat Belakang)", LabelEn="RS (Look Behind)", DefaultValue="Mouse3", PinX=338, PinY=232, BoxX=450, BoxY=282, XInputMask=0x0080 }
            };
        }

        public static void Load(List<BindingItem> items, out double sensitivity)
        {
            sensitivity = 0.135;
            foreach (var it in items) it.Value = it.DefaultValue;

            string path = File.Exists(Paths.BindingsFile)
                ? Paths.BindingsFile
                : Path.Combine(Paths.RepoRoot, "bindings.ini");
            if (!File.Exists(path)) return;

            byte[] rawBytes = CoreServices.ReadAllBytesWithRetry(path);
            bool hasBom = (rawBytes.Length >= 3 && rawBytes[0] == 0xEF && rawBytes[1] == 0xBB && rawBytes[2] == 0xBF);
            string text = Encoding.UTF8.GetString(rawBytes, hasBom ? 3 : 0, rawBytes.Length - (hasBom ? 3 : 0));
            foreach (string raw in text.Replace("\r\n", "\n").Split('\n'))
            {
                int commentIdx = raw.IndexOfAny(new[] { '#', ';' });
                string noComment = (commentIdx >= 0 ? raw.Substring(0, commentIdx) : raw).Trim();
                if (noComment.Length == 0 || noComment[0] == '[') continue;
                int eq = noComment.IndexOf('=');
                if (eq <= 0) continue;
                string k = noComment.Substring(0, eq).Trim();
                string v = noComment.Substring(eq + 1).Trim();
                if (string.Equals(k, "Sensitivity", StringComparison.OrdinalIgnoreCase))
                {
                    double s;
                    if (double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out s) && s >= 0.01 && s <= 2.0)
                        sensitivity = s;
                }
                else
                {
                    var it = items.FirstOrDefault(x => string.Equals(x.Key, k, StringComparison.OrdinalIgnoreCase));
                    if (it != null) it.Value = v;
                }
            }
        }

        private static readonly object _bindingsLock = new object();

        public static void Save(List<BindingItem> items, double sensitivity)
        {
            lock (_bindingsLock)
            {
                string outDir = Path.GetDirectoryName(Paths.BindingsFile);
                if (!string.IsNullOrEmpty(outDir)) Directory.CreateDirectory(outDir);

                var desired = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                var orderedKeys = new List<string>();
                desired["Sensitivity"] = sensitivity.ToString("0.000", CultureInfo.InvariantCulture);
                orderedKeys.Add("Sensitivity");
                if (items != null)
                {
                    for (int i = 0; i < items.Count; i++)
                    {
                        BindingItem it = items[i];
                        if (it == null || string.IsNullOrEmpty(it.Key)) continue;
                        if (!desired.ContainsKey(it.Key)) orderedKeys.Add(it.Key);
                        desired[it.Key] = (it.Value ?? "").Trim();
                    }
                }

                string seedPath = File.Exists(Paths.BindingsFile)
                    ? Paths.BindingsFile
                    : Path.Combine(Paths.RepoRoot, "bindings.ini");
                bool hasSeed = File.Exists(seedPath);
                bool hasBom = false;
                string source = "";
                if (hasSeed)
                {
                    try
                    {
                        byte[] rawBytes = CoreServices.ReadAllBytesWithRetry(seedPath);
                        hasBom = rawBytes.Length >= 3 && rawBytes[0] == 0xEF && rawBytes[1] == 0xBB && rawBytes[2] == 0xBF;
                        int offset = hasBom ? 3 : 0;
                        source = Encoding.UTF8.GetString(rawBytes, offset, rawBytes.Length - offset);
                    }
                    catch { source = ""; hasSeed = false; }
                }

                string newline = (source.IndexOf("\r\n", StringComparison.Ordinal) >= 0 || source.Length == 0) ? "\r\n" : "\n";
                var lines = new List<string>();
                if (hasSeed && source.Length > 0)
                {
                    string[] split = source.Replace("\r\n", "\n").Split('\n');
                    for (int i = 0; i < split.Length; i++) lines.Add(split[i]);
                    if (lines.Count > 0 && lines[lines.Count - 1].Length == 0)
                        lines.RemoveAt(lines.Count - 1);
                }
                else if (!hasSeed)
                {
                    lines.Add("# Saved by Garuda Launcher (modern x360c visual mapper).");
                    lines.Add("# Multiple keys for one button are separated by commas. Mouse1 = left, Mouse2 = right.");
                    lines.Add("# A-Z, 0-9, named keys (Shift, Ctrl, Alt, Space, Enter, Tab, Esc, Backspace, Up/Down/Left/Right),");
                    lines.Add("# Mouse1..Mouse5, WheelUp, WheelDown, or Windows virtual key codes (e.g. 0xA2).");
                }

                var lastIdx = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < lines.Count; i++)
                {
                    string k, lhsPrefix, suffix;
                    if (TryParseBindingLine(lines[i], out k, out lhsPrefix, out suffix) && desired.ContainsKey(k))
                        lastIdx[k] = i;
                }

                var written = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var output = new List<string>(lines.Count + orderedKeys.Count);

                for (int i = 0; i < lines.Count; i++)
                {
                    string line = lines[i];
                    string k, lhsPrefix, suffix;
                    if (!TryParseBindingLine(line, out k, out lhsPrefix, out suffix) || !desired.ContainsKey(k))
                    {
                        output.Add(line);
                        continue;
                    }

                    int last;
                    if (lastIdx.TryGetValue(k, out last) && last == i)
                    {
                        output.Add(lhsPrefix + desired[k] + suffix);
                        written.Add(k);
                    }
                    else
                    {
                        string trimmedSuffix = (suffix ?? "").TrimStart();
                        if (trimmedSuffix.StartsWith("#") || trimmedSuffix.StartsWith(";"))
                            output.Add(trimmedSuffix);
                    }
                }

                for (int i = 0; i < orderedKeys.Count; i++)
                {
                    string k = orderedKeys[i];
                    if (!written.Contains(k))
                        output.Add(k + " = " + desired[k]);
                }

                string after = string.Join(newline, output.ToArray()) + newline;
                CoreServices.AtomicWriteAllText(Paths.BindingsFile, after, hasBom ? Encoding.UTF8 : Paths.Utf8NoBom);
            }
        }

        private static bool TryParseBindingLine(string line, out string key, out string lhsPrefix, out string trailingComment)
        {
            key = null;
            lhsPrefix = null;
            trailingComment = "";
            if (line == null) return false;
            string t = line.TrimStart();
            if (t.Length == 0 || t[0] == '#' || t[0] == ';' || t[0] == '[') return false;
            int eq = line.IndexOf('=');
            if (eq <= 0) return false;
            string rawKey = line.Substring(0, eq).Trim();
            if (rawKey.Length == 0) return false;

            int afterEq = eq + 1;
            while (afterEq < line.Length && (line[afterEq] == ' ' || line[afterEq] == '\t'))
                afterEq++;
            lhsPrefix = line.Substring(0, afterEq);

            string rhs = line.Substring(afterEq);
            int hashIdx = rhs.IndexOfAny(new[] { '#', ';' });
            if (hashIdx >= 0)
            {
                int spaceStart = hashIdx;
                while (spaceStart > 0 && (rhs[spaceStart - 1] == ' ' || rhs[spaceStart - 1] == '\t'))
                    spaceStart--;
                trailingComment = rhs.Substring(spaceStart);
            }
            key = rawKey;
            return true;
        }

        public static void ApplyGtaPcPreset(List<BindingItem> items)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                {"MoveUp","W"},{"MoveDown","S"},{"MoveLeft","A"},{"MoveRight","D"},
                {"RT","Mouse1"},{"LT","Mouse2"},{"A","Shift, Enter"},{"B","R, Backspace"},
                {"X","Space"},{"Y","F"},{"LB","Tab"},{"RB","Q"},{"LS","Ctrl"},{"RS","C, Mouse3"},
                {"Menu","Esc"},{"View","V"},
                {"DpadUp","Up, WheelUp"},{"DpadDown","Down, WheelDown"},{"DpadLeft","Left"},{"DpadRight","Right, E"}
            };
            foreach (var it in items)
            {
                string v;
                if (map.TryGetValue(it.Key, out v)) it.Value = v;
            }
        }

        public static List<string> FindConflicts(List<BindingItem> items)
        {
            var seen = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var it in items)
            {
                if (string.IsNullOrWhiteSpace(it.Value)) continue;
                foreach (string tok in it.Value.Split(','))
                {
                    string t = tok.Trim();
                    if (t.Length == 0) continue;
                    List<string> owners;
                    if (!seen.TryGetValue(t, out owners)) { owners = new List<string>(); seen[t] = owners; }
                    if (!owners.Contains(it.Key)) owners.Add(it.Key);
                }
            }
            var res = new List<string>();
            foreach (var kv in seen)
            {
                if (kv.Value.Count > 1)
                    res.Add(kv.Key + " (" + string.Join(" / ", kv.Value.ToArray()) + ")");
            }
            return res;
        }
    }

    public static class XInputBridge
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct Gamepad
        {
            public ushort Buttons;
            public byte LeftTrigger;
            public byte RightTrigger;
            public short ThumbLX;
            public short ThumbLY;
            public short ThumbRX;
            public short ThumbRY;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct State
        {
            public uint PacketNumber;
            public Gamepad Gamepad;
        }

        [DllImport("xinput1_4.dll", EntryPoint = "#100")]
        private static extern uint GetStateEx14(uint userIndex, out State state);

        [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")]
        private static extern uint GetState14(uint userIndex, out State state);

        [DllImport("xinput1_3.dll", EntryPoint = "XInputGetState")]
        private static extern uint GetState13(uint userIndex, out State state);

        [DllImport("xinput9_1_0.dll", EntryPoint = "XInputGetState")]
        private static extern uint GetState91(uint userIndex, out State state);

        // 0 = untested, 1 = xinput1_4 #100 (Ex), 2 = xinput1_4, 3 = xinput1_3, 4 = xinput9_1_0, -1 = unavailable
        private static int _mode = 0;

        public static bool PollAny(out int index, out State state)
        {
            bool isEx;
            return PollAny(out index, out state, out isEx);
        }

        public static bool PollAny(out int index, out State state, out bool isEx)
        {
            index = -1;
            state = new State();
            isEx = false;
            if (_mode == -1) return false;
            if (_mode == 0) _mode = 1;

            for (uint i = 0; i < 4; i++)
            {
                while (_mode > 0)
                {
                    try
                    {
                        uint rc;
                        if (_mode == 1)
                        {
                            rc = GetStateEx14(i, out state);
                            isEx = true;
                        }
                        else if (_mode == 2)
                        {
                            rc = GetState14(i, out state);
                            isEx = false;
                        }
                        else if (_mode == 3)
                        {
                            rc = GetState13(i, out state);
                            isEx = false;
                        }
                        else
                        {
                            rc = GetState91(i, out state);
                            isEx = false;
                        }

                        if (rc == 0) { index = (int)i; return true; }
                        break; // Valid DLL & ordinal, move to next slot
                    }
                    catch (EntryPointNotFoundException)
                    {
                        if (_mode == 1) _mode = 2;
                        else { _mode = -1; return false; }
                    }
                    catch (DllNotFoundException)
                    {
                        if (_mode == 1 || _mode == 2) _mode = 3;
                        else if (_mode == 3) _mode = 4;
                        else { _mode = -1; return false; }
                    }
                    catch
                    {
                        _mode = -1;
                        return false;
                    }
                }
                if (_mode == -1) return false;
            }
            return false;
        }
    }

    public static class AudioUnmuter
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorCom { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int dataFlow, int dwStateMask, out IMMDeviceCollection ppDevices);
            [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppDevice);
        }

        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceCollection
        {
            [PreserveSig] int GetCount(out uint pcDevices);
            [PreserveSig] int Item(uint nDevice, out IMMDevice ppDevice);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
        }

        [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionManager2
        {
            [PreserveSig] int GetAudioSessionControl(IntPtr AudioSessionGuid, uint StreamFlags, out IntPtr SessionControl);
            [PreserveSig] int GetSimpleAudioVolume(IntPtr AudioSessionGuid, uint StreamFlags, out IntPtr AudioVolume);
            [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator SessionEnum);
        }

        [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionEnumerator
        {
            [PreserveSig] int GetCount(out int SessionCount);
            [PreserveSig] int GetSession(int SessionCount, [MarshalAs(UnmanagedType.IUnknown)] out object Session);
        }

        [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionControl2
        {
            [PreserveSig] int GetState(out int pRetVal);
            [PreserveSig] int GetDisplayName(out IntPtr pRetVal);
            [PreserveSig] int SetDisplayName(IntPtr a, IntPtr b);
            [PreserveSig] int GetIconPath(out IntPtr a);
            [PreserveSig] int SetIconPath(IntPtr a, IntPtr b);
            [PreserveSig] int GetGroupingParam(out Guid a);
            [PreserveSig] int SetGroupingParam(IntPtr a, IntPtr b);
            [PreserveSig] int RegisterAudioSessionNotification(IntPtr a);
            [PreserveSig] int UnregisterAudioSessionNotification(IntPtr a);
            [PreserveSig] int GetSessionIdentifier(out IntPtr pRetVal);
            [PreserveSig] int GetSessionInstanceIdentifier(out IntPtr pRetVal);
            [PreserveSig] int GetProcessId(out uint pRetVal);
        }

        [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISimpleAudioVolume
        {
            [PreserveSig] int SetMasterVolume(float fLevel, ref Guid EventContext);
            [PreserveSig] int GetMasterVolume(out float pfLevel);
            [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid EventContext);
            [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);
        }

        public static int ClearPersistedMuteForExe(string exePath)
        {
            int cleared = 0;
            try
            {
                string fileName = string.IsNullOrEmpty(exePath) ? "garuda" : Path.GetFileName(exePath);
                string token = "\\" + fileName + "%b";
                const string rootPath = @"Software\Microsoft\Internet Explorer\LowRegistry\Audio\PolicyConfig\PropertyStore";
                using (var root = Registry.CurrentUser.OpenSubKey(rootPath, true))
                {
                    if (root == null) return 0;
                    var toDelete = new List<string>();
                    foreach (string name in root.GetSubKeyNames())
                    {
                        try
                        {
                            using (var k = root.OpenSubKey(name, false))
                            {
                                if (k == null) continue;
                                string app = k.GetValue("") as string;
                                if (string.IsNullOrEmpty(app)) continue;
                                bool match = string.IsNullOrEmpty(exePath)
                                    ? (app.IndexOf("garuda-opt-", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                       app.IndexOf("\\garuda-w", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                       app.IndexOf("\\garuda.exe%b", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                       app.IndexOf("game_scarlett_master", StringComparison.OrdinalIgnoreCase) >= 0)
                                    : (app.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0);
                                if (!match) continue;
                                using (var ps = k.OpenSubKey("{219ED5A0-9CBF-4F3A-B927-37C9E5C5F14F}", false))
                                {
                                    if (ps == null) continue;
                                    byte[] v3 = ps.GetValue("3") as byte[];
                                    byte[] v5 = ps.GetValue("5") as byte[];
                                    float vol = (v3 != null && v3.Length >= 12) ? BitConverter.ToSingle(v3, 8) : 1.0f;
                                    bool muted = (v5 != null && v5.Length >= 10 && (v5[8] != 0 || v5[9] != 0));
                                    if (muted || vol < 0.05f) toDelete.Add(name);
                                }
                            }
                        }
                        catch { }
                    }
                    foreach (string del in toDelete)
                    {
                        try { root.DeleteSubKeyTree(del, false); cleared++; } catch { }
                    }
                }
            }
            catch { }
            return cleared;
        }

        public static int UnmutePids(HashSet<uint> targetPids)
        {
            int fixedCount = 0;
            if (targetPids == null || targetPids.Count == 0) return 0;
            IMMDeviceEnumerator enumerator = null;
            IMMDeviceCollection col = null;
            try
            {
                enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumeratorCom());
                if (enumerator.EnumAudioEndpoints(0, 1, out col) != 0 || col == null) return 0;
                uint devCount;
                if (col.GetCount(out devCount) != 0) return 0;
                Guid iidMgr = new Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F");
                Guid ctx = Guid.Empty;
                for (uint d = 0; d < devCount; d++)
                {
                    IMMDevice dev = null;
                    object mgrObj = null;
                    IAudioSessionEnumerator sEnum = null;
                    try
                    {
                        if (col.Item(d, out dev) != 0 || dev == null) continue;
                        if (dev.Activate(ref iidMgr, 23, IntPtr.Zero, out mgrObj) != 0 || mgrObj == null) continue;
                        var mgr = (IAudioSessionManager2)mgrObj;
                        if (mgr.GetSessionEnumerator(out sEnum) != 0 || sEnum == null) continue;
                        int count;
                        if (sEnum.GetCount(out count) != 0) continue;
                        for (int i = 0; i < count; i++)
                        {
                            object sObj = null;
                            try
                            {
                                if (sEnum.GetSession(i, out sObj) != 0 || sObj == null) continue;
                                var ctl = sObj as IAudioSessionControl2;
                                var vol = sObj as ISimpleAudioVolume;
                                if (ctl == null || vol == null) continue;
                                uint spid;
                                if (ctl.GetProcessId(out spid) != 0 || !targetPids.Contains(spid)) continue;
                                bool isMute;
                                if (vol.GetMute(out isMute) == 0 && isMute)
                                {
                                    vol.SetMute(false, ref ctx);
                                    fixedCount++;
                                }
                                float curVol;
                                if (vol.GetMasterVolume(out curVol) == 0 && curVol < 0.01f)
                                {
                                    vol.SetMasterVolume(1.0f, ref ctx);
                                    fixedCount++;
                                }
                            }
                            catch { }
                            finally { if (sObj != null) try { Marshal.ReleaseComObject(sObj); } catch { } }
                        }
                    }
                    catch { }
                    finally
                    {
                        if (sEnum != null) try { Marshal.ReleaseComObject(sEnum); } catch { }
                        if (mgrObj != null) try { Marshal.ReleaseComObject(mgrObj); } catch { }
                        if (dev != null) try { Marshal.ReleaseComObject(dev); } catch { }
                    }
                }
            }
            catch { }
            finally
            {
                if (col != null) try { Marshal.ReleaseComObject(col); } catch { }
                if (enumerator != null) try { Marshal.ReleaseComObject(enumerator); } catch { }
            }
            return fixedCount;
        }

        public static void StartUnmutePidThread(int rootPid, string procName)
        {
            var th = new Thread(delegate()
            {
                try
                {
                    for (int attempt = 0; attempt < 60; attempt++)
                    {
                        var pids = new HashSet<uint>();
                        if (rootPid > 0) pids.Add((uint)rootPid);
                        if (!string.IsNullOrEmpty(procName))
                        {
                            try
                            {
                                foreach (var pr in Process.GetProcessesByName(procName))
                                    pids.Add((uint)pr.Id);
                            }
                            catch { }
                        }
                        UnmutePids(pids);
                        if (rootPid > 0 && attempt > 10)
                        {
                            try { var rp = Process.GetProcessById(rootPid); if (rp.HasExited) break; }
                            catch { break; }
                        }
                        Thread.Sleep(500);
                    }
                }
                catch { }
            });
            th.IsBackground = true;
            th.SetApartmentState(ApartmentState.MTA);
            th.Start();
        }

        public static void StartUnmuteExeNameThread(string procName)
        {
            StartUnmutePidThread(0, procName);
        }
    }

    public sealed class ShaderAuditResult
    {
        public string Folder = "";
        public int ValidCount = 0;
        public List<string> ForeignFiles = new List<string>();
    }

    public static class ShaderReplaceAuditor
    {
        // 13 retired/incompatible non-Garuda shader replacement stems (excluding Garuda's USER_ZERO-safe pixels:
        // 2d0cace65bc05bb2, 64ea0f3428db6a24, 6539386abadf88c7, 43e24028d4a1faef, 43fc2af1f70920f1).
        // Synced with crates/garuda-gpu/src/shader_replace.rs (includes VODKA a3afc7a nightclub froxel 6697dff15287e544.compute).
        private static readonly string[] RetiredForeign = new[]
        {
            "adc5c689b0552cc2.mesh",
            "89a622617919c92a.mesh",
            "a6a6702e5c2a8ba9.mesh",
            "b7a81f5b96f4ca93.mesh",
            "456f02b52910aabc.pixel",
            "e732a8b4bea4c0dd.vertex",
            "1d7b30217b395cd8.vertex",
            "23f70fe3863757dc.vertex",
            "25ebc92075b62822.vertex",
            "72c739b61097456d.vertex",
            "f841ad74ec6e7367.mesh",
            "5bd95fdec765c0d6.mesh",
            "6697dff15287e544.compute"
        };

        public static bool IsRetiredForeign(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return false;
            if (!ReleaseIntegrityAuditor.IsReleaseShaderName(fileName)) return false;
            string low = fileName.ToLowerInvariant();
            for (int i = 0; i < RetiredForeign.Length; i++)
            {
                string prefix = RetiredForeign[i] + ".";
                if (low.StartsWith(prefix, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        public static string ResolveShaderReplaceDir(string runnerPath)
        {
            var cands = new List<string>();
            if (!string.IsNullOrEmpty(runnerPath))
            {
                try
                {
                    string rDir = Path.GetDirectoryName(runnerPath);
                    if (!string.IsNullOrEmpty(rDir))
                    {
                        cands.Add(Path.Combine(rDir, "shader-replace"));
                        string parent = Path.GetFullPath(Path.Combine(rDir, @"..\.."));
                        cands.Add(Path.Combine(parent, @"target\shader-replace"));
                        cands.Add(Path.Combine(parent, "shader-replace"));
                    }
                }
                catch { }
            }
            cands.Add(Path.Combine(Paths.RepoRoot, @"target\shader-replace"));
            for (int i = 0; i < cands.Count; i++)
            {
                if (Directory.Exists(cands[i])) return cands[i];
            }
            return "";
        }

        public static ShaderAuditResult Inspect(string runnerPath)
        {
            var res = new ShaderAuditResult();
            res.Folder = ResolveShaderReplaceDir(runnerPath);
            if (string.IsNullOrEmpty(res.Folder) || !Directory.Exists(res.Folder)) return res;
            try
            {
                string[] files = Directory.GetFiles(res.Folder);
                for (int i = 0; i < files.Length; i++)
                {
                    string name = Path.GetFileName(files[i]);
                    if (IsRetiredForeign(name))
                        res.ForeignFiles.Add(files[i]);
                    else if (name.EndsWith(".dxil", StringComparison.OrdinalIgnoreCase))
                        res.ValidCount++;
                }
            }
            catch { }
            return res;
        }

        public static int RemoveForeign(ShaderAuditResult audit, out string error)
        {
            error = "";
            if (audit == null || audit.ForeignFiles.Count == 0) return 0;
            try
            {
                string parent = Path.GetDirectoryName((audit.Folder ?? "").TrimEnd('\\', '/'));
                if (!string.IsNullOrEmpty(parent) && (File.Exists(Path.Combine(parent, "larp.exe")) || File.Exists(Path.Combine(parent, "vodka.exe")) || (File.Exists(Path.Combine(parent, "garuda.exe")) && AmerBackend.IsAmer(Path.Combine(parent, "garuda.exe")))))
                { error = "AMER shader pack is not foreign; nothing removed"; return 0; }
            }
            catch { error = "shader-replace folder not checked; nothing removed"; return 0; }
            int removed = 0;
            var errs = new List<string>();
            for (int i = 0; i < audit.ForeignFiles.Count; i++)
            {
                string f = audit.ForeignFiles[i];
                try
                {
                    string fn = Path.GetFileName(f);
                    if (ReleaseIntegrityAuditor.IsProtectedPath(f) || !ReleaseIntegrityAuditor.IsReleaseShaderName(fn))
                        continue;
                    if (File.Exists(f))
                    {
                        File.Delete(f);
                        removed++;
                    }
                }
                catch (Exception ex) { errs.Add(Path.GetFileName(f) + ": " + ex.Message); }
            }
            if (errs.Count > 0) error = string.Join("; ", errs.ToArray());
            return removed;
        }
    }
    /// Game-only display refresh rate. The launcher switches the primary display with a temporary
    /// (CDS_FULLSCREEN) mode just before the game starts and undoes it when the game exits. The mode is
    /// never written to the registry, and Windows itself drops it if the launcher process goes away,
    /// so the desktop and every other app keep their own refresh rate.
    public static class DisplayRefresh
    {
        private const int ENUM_CURRENT_SETTINGS = -1;
        private const int DM_DISPLAYFREQUENCY = 0x400000;
        private const int CDS_FULLSCREEN = 0x4;
        private const int DISPLAY_DEVICE_PRIMARY_DEVICE = 0x4;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
            public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
            public int dmFields;
            public int dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
            public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
            public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DISPLAY_DEVICE
        {
            public int cb;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
            public int StateFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool EnumDisplayDevicesW(string lpDevice, int iDevNum, ref DISPLAY_DEVICE lpDisplayDevice, int dwFlags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool EnumDisplaySettingsW(string lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int ChangeDisplaySettingsExW(string lpszDeviceName, ref DEVMODE lpDevMode, IntPtr hwnd, int dwflags, IntPtr lParam);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "ChangeDisplaySettingsExW")]
        private static extern int ChangeDisplaySettingsExReset(string lpszDeviceName, IntPtr lpDevMode, IntPtr hwnd, int dwflags, IntPtr lParam);

        private static readonly object Gate = new object();
        private static string _switchedDevice;   // set while our temporary mode is active
        private static int _targetHz;
        private static int _session;              // bumps on every Apply/Restore: an old watchdog sees it and stops
        private const int MaxReapply = 5;         // another app resetting the mode over and over: stop fighting it

        private static DEVMODE NewMode()
        {
            var d = new DEVMODE();
            d.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
            return d;
        }

        private static string PrimaryDevice()
        {
            for (int i = 0; i < 64; i++)
            {
                var dd = new DISPLAY_DEVICE();
                dd.cb = Marshal.SizeOf(typeof(DISPLAY_DEVICE));
                if (!EnumDisplayDevicesW(null, i, ref dd, 0)) break;
                if ((dd.StateFlags & DISPLAY_DEVICE_PRIMARY_DEVICE) != 0) return dd.DeviceName;
            }
            return null;
        }

        /// Switch the primary display to `setting` Hz ("auto" does nothing). Returns a note for the log, or null.
        public static string Apply(string setting, Action<string> log = null)
        {
            int hz;
            if (string.IsNullOrEmpty(setting) || setting == "auto"
                || !int.TryParse(setting, NumberStyles.Integer, CultureInfo.InvariantCulture, out hz) || hz <= 0)
                return null;
            lock (Gate)
            {
                try
                {
                    string dev = PrimaryDevice();
                    if (dev == null) return "refresh: no primary display found, left unchanged";
                    DEVMODE cur = NewMode();
                    if (!EnumDisplaySettingsW(dev, ENUM_CURRENT_SETTINGS, ref cur)) return "refresh: current mode unreadable, left unchanged";
                    int was = cur.dmDisplayFrequency;
                    if (was == hz) return "refresh: display already at " + hz + " Hz";
                    bool offered = false;
                    for (int i = 0; i < 4096 && !offered; i++)
                    {
                        DEVMODE m = NewMode();
                        if (!EnumDisplaySettingsW(dev, i, ref m)) break;
                        offered = m.dmPelsWidth == cur.dmPelsWidth && m.dmPelsHeight == cur.dmPelsHeight && m.dmDisplayFrequency == hz;
                    }
                    if (!offered)
                        return "refresh: " + hz + " Hz is not offered at " + cur.dmPelsWidth + "x" + cur.dmPelsHeight + ", left at " + was + " Hz";
                    cur.dmFields = DM_DISPLAYFREQUENCY;
                    cur.dmDisplayFrequency = hz;
                    int r = ChangeDisplaySettingsExW(dev, ref cur, IntPtr.Zero, CDS_FULLSCREEN, IntPtr.Zero);
                    if (r != 0) return "refresh: switch to " + hz + " Hz failed (" + r + "), left at " + was + " Hz";
                    _switchedDevice = dev;
                    _targetHz = hz;
                    int session = ++_session;
                    var t = new Thread(delegate() { Watch(session, log); });
                    t.IsBackground = true;
                    t.Name = "garuda-refresh-watch";
                    t.Start();
                    return "refresh: " + dev + " " + was + " Hz -> " + hz + " Hz while the game runs";
                }
                catch (Exception ex) { return "refresh: " + ex.Message; }
            }
        }

        /// Another program calling ChangeDisplaySettings(NULL) puts every display back on its saved mode, ours
        /// included (seen mid-game). While the game runs, put the game's rate back, a few times at most.
        private static void Watch(int session, Action<string> log)
        {
            int reapplied = 0;
            while (true)
            {
                Thread.Sleep(2000);
                string note = null;
                lock (Gate)
                {
                    if (session != _session || _switchedDevice == null) return;
                    try
                    {
                        DEVMODE cur = NewMode();
                        if (!EnumDisplaySettingsW(_switchedDevice, ENUM_CURRENT_SETTINGS, ref cur)) continue;
                        if (cur.dmDisplayFrequency == _targetHz) continue;
                        if (reapplied >= MaxReapply)
                        {
                            note = "refresh: display keeps returning to " + cur.dmDisplayFrequency + " Hz, left there";
                            _switchedDevice = null;
                        }
                        else
                        {
                            int was = cur.dmDisplayFrequency;
                            cur.dmFields = DM_DISPLAYFREQUENCY;
                            cur.dmDisplayFrequency = _targetHz;
                            int r = ChangeDisplaySettingsExW(_switchedDevice, ref cur, IntPtr.Zero, CDS_FULLSCREEN, IntPtr.Zero);
                            reapplied++;
                            note = "refresh: something reset the display to " + was + " Hz; back to " + _targetHz + " Hz"
                                + (r == 0 ? "" : " failed (" + r + ")") + " [" + reapplied + "/" + MaxReapply + "]";
                        }
                    }
                    catch (Exception ex) { note = "refresh watch: " + ex.Message; }
                }
                if (note != null && log != null) { try { log(note); } catch { } }
            }
        }

        /// Undo our temporary mode (back to the display's saved refresh rate). Safe to call any number of times.
        public static void Restore()
        {
            lock (Gate)
            {
                _session++;
                if (_switchedDevice == null) return;
                try { ChangeDisplaySettingsExReset(_switchedDevice, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero); } catch { }
                _switchedDevice = null;
            }
        }
    }

    public enum DriveMediaKind
    {
        Unknown = 0,
        Ssd = 1,
        Hdd = 2
    }

    public sealed class DriveCandidate
    {
        public string Root = "";
        public string Label = "";
        public string Bus = "";
        public double FreeGb = 0;
        public DriveMediaKind Media = DriveMediaKind.Unknown;
    }

    public sealed class ShaderCacheInfo
    {
        public string CacheDir = "";
        public bool Exists = false;
        public DriveMediaKind DriveKind = DriveMediaKind.Unknown;
        public string DriveBus = "";
        public double FreeGb = -1;
        public int CompiledShaderCount = 0;
        public int LarpPackOrCatalogCount = 0;
        public bool HasWarmedPipelines = false;
        public bool HasGameplayPipelines = false;
    }

    public static class StorageProbe
    {
        const uint FILE_SHARE_READ = 1;
        const uint FILE_SHARE_WRITE = 2;
        const uint OPEN_EXISTING = 3;
        const uint IOCTL_STORAGE_QUERY_PROPERTY = 0x2D1400;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr sa, uint disp, uint flags, IntPtr tmpl);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool DeviceIoControl(SafeFileHandle h, uint code, ref STORAGE_PROPERTY_QUERY inBuf, int inSize, out DEVICE_SEEK_PENALTY_DESCRIPTOR outBuf, int outSize, out int ret, IntPtr ov);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool DeviceIoControl(SafeFileHandle h, uint code, ref STORAGE_PROPERTY_QUERY inBuf, int inSize, byte[] outBuf, int outSize, out int ret, IntPtr ov);

        [StructLayout(LayoutKind.Sequential)]
        struct STORAGE_PROPERTY_QUERY
        {
            public int PropertyId;
            public int QueryType;
            public byte AdditionalParameters;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct DEVICE_SEEK_PENALTY_DESCRIPTOR
        {
            public uint Version;
            public uint Size;
            [MarshalAs(UnmanagedType.U1)]
            public bool IncursSeekPenalty;
        }

        static string BusName(int busType)
        {
            switch (busType)
            {
                case 17: return "NVMe";
                case 11: return "SATA";
                case 7: return "USB";
                case 8: return "RAID";
                case 10: return "SAS";
                case 3: return "ATA";
                default: return "SSD";
            }
        }

        public static DriveMediaKind DetectDriveMedia(string path, out string bus)
        {
            bus = "";
            if (string.IsNullOrWhiteSpace(path)) return DriveMediaKind.Unknown;
            string root;
            try { root = Path.GetPathRoot(Path.GetFullPath(path.Trim().Trim('"'))); }
            catch { return DriveMediaKind.Unknown; }
            if (string.IsNullOrEmpty(root) || root.Length < 2 || root[1] != ':') return DriveMediaKind.Unknown;
            string vol = @"\\.\" + root.Substring(0, 2);
            DriveMediaKind kind = DriveMediaKind.Unknown;
            try
            {
                using (var h = CreateFile(vol, 0, FILE_SHARE_READ | FILE_SHARE_WRITE, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero))
                {
                    if (!h.IsInvalid)
                    {
                        var qSeek = new STORAGE_PROPERTY_QUERY { PropertyId = 7, QueryType = 0 };
                        DEVICE_SEEK_PENALTY_DESCRIPTOR desc;
                        int ret;
                        if (DeviceIoControl(h, IOCTL_STORAGE_QUERY_PROPERTY, ref qSeek, Marshal.SizeOf(typeof(STORAGE_PROPERTY_QUERY)), out desc, Marshal.SizeOf(typeof(DEVICE_SEEK_PENALTY_DESCRIPTOR)), out ret, IntPtr.Zero))
                        {
                            kind = desc.IncursSeekPenalty ? DriveMediaKind.Hdd : DriveMediaKind.Ssd;
                        }
                        var qDev = new STORAGE_PROPERTY_QUERY { PropertyId = 0, QueryType = 0 };
                        byte[] buf = new byte[512];
                        if (DeviceIoControl(h, IOCTL_STORAGE_QUERY_PROPERTY, ref qDev, Marshal.SizeOf(typeof(STORAGE_PROPERTY_QUERY)), buf, buf.Length, out ret, IntPtr.Zero) && ret >= 32)
                        {
                            // STORAGE_DEVICE_DESCRIPTOR.BusType sits at offset 28 (int32)
                            int bt = BitConverter.ToInt32(buf, 28);
                            if (bt > 0) bus = BusName(bt);
                        }
                    }
                }
            }
            catch { }

            if (kind == DriveMediaKind.Unknown)
            {
                try
                {
                    char letter = char.ToUpperInvariant(root[0]);
                    using (var ps = new System.Management.ManagementObjectSearcher(@"\\.\root\Microsoft\Windows\Storage",
                        "SELECT DiskNumber FROM MSFT_Partition WHERE DriveLetter='" + letter + "'"))
                    {
                        foreach (System.Management.ManagementObject p in ps.Get())
                        {
                            string dn = Convert.ToString(p["DiskNumber"], CultureInfo.InvariantCulture);
                            using (var ds = new System.Management.ManagementObjectSearcher(@"\\.\root\Microsoft\Windows\Storage",
                                "SELECT MediaType, BusType FROM MSFT_PhysicalDisk WHERE DeviceId='" + dn + "'"))
                            {
                                foreach (System.Management.ManagementObject d in ds.Get())
                                {
                                    int mt = Convert.ToInt32(d["MediaType"], CultureInfo.InvariantCulture);
                                    int bt = Convert.ToInt32(d["BusType"], CultureInfo.InvariantCulture);
                                    if (mt == 3) kind = DriveMediaKind.Hdd;
                                    else if (mt == 4 || mt == 5) kind = DriveMediaKind.Ssd;
                                    if (string.IsNullOrEmpty(bus) && bt > 0) bus = BusName(bt);
                                    break;
                                }
                            }
                            break;
                        }
                    }
                }
                catch { }
            }
            if (kind == DriveMediaKind.Hdd && string.IsNullOrEmpty(bus)) bus = "HDD";
            if (kind == DriveMediaKind.Ssd && string.IsNullOrEmpty(bus)) bus = "SSD";
            return kind;
        }

        public static List<DriveCandidate> ListSsdDrives()
        {
            var list = new List<DriveCandidate>();
            try
            {
                foreach (var di in DriveInfo.GetDrives())
                {
                    try
                    {
                        if (!di.IsReady || di.DriveType != DriveType.Fixed) continue;
                        string bus;
                        var kind = DetectDriveMedia(di.RootDirectory.FullName, out bus);
                        if (kind != DriveMediaKind.Ssd) continue;
                        list.Add(new DriveCandidate
                        {
                            Root = di.RootDirectory.FullName,
                            Label = string.IsNullOrWhiteSpace(di.VolumeLabel) ? "Local Disk" : di.VolumeLabel,
                            Bus = string.IsNullOrEmpty(bus) ? "SSD" : bus,
                            FreeGb = di.AvailableFreeSpace / 1073741824.0,
                            Media = kind
                        });
                    }
                    catch { }
                }
            }
            catch { }
            list.Sort(delegate(DriveCandidate a, DriveCandidate b)
            {
                bool aNvme = string.Equals(a.Bus, "NVMe", StringComparison.OrdinalIgnoreCase);
                bool bNvme = string.Equals(b.Bus, "NVMe", StringComparison.OrdinalIgnoreCase);
                if (aNvme != bNvme) return aNvme ? -1 : 1;
                return b.FreeGb.CompareTo(a.FreeGb);
            });
            return list;
        }

        public static string RecommendedSsdCacheDir(string currentCacheDir, bool isLarp = false)
        {
            var ssds = ListSsdDrives();
            if (ssds.Count == 0) return "";
            // Prefer an SSD with >= 20 GB free (NVMe first), else the SSD with the most free space.
            var pick = ssds.FirstOrDefault(d => d.FreeGb >= 20.0) ?? ssds[0];
            return Path.Combine(pick.Root, isLarp ? "LarpCache" : "GarudaCache");
        }

        public static ShaderCacheInfo InspectShaderCache(string cacheDir)
        {
            var info = new ShaderCacheInfo { CacheDir = cacheDir ?? "" };
            if (string.IsNullOrWhiteSpace(cacheDir)) return info;
            try
            {
                string bus;
                info.DriveKind = DetectDriveMedia(cacheDir, out bus);
                info.DriveBus = bus;
                string root = Path.GetPathRoot(Path.GetFullPath(cacheDir));
                if (!string.IsNullOrEmpty(root))
                    info.FreeGb = new DriveInfo(root).AvailableFreeSpace / 1073741824.0;
            }
            catch { }
            try
            {
                info.Exists = Directory.Exists(cacheDir);
                if (!info.Exists) return info;
                string shadersDir = Path.Combine(cacheDir, "shaders");
                if (Directory.Exists(shadersDir))
                {
                    int count = 0;
                    foreach (string sub in Directory.EnumerateDirectories(shadersDir))
                    {
                        string name = Path.GetFileName(sub);
                        if (name != null && name.Length == 2)
                        {
                            try { count += Directory.EnumerateFiles(sub).Count(); } catch { }
                        }
                    }
                    info.CompiledShaderCount = count;
                    try
                    {
                        info.HasWarmedPipelines = Directory.EnumerateFiles(shadersDir, "warmed-pipelines-v1-*.bin").Any();
                    }
                    catch { }
                }
                string pipesDir = Path.Combine(cacheDir, "pipelines");
                if (Directory.Exists(pipesDir))
                {
                    info.HasGameplayPipelines = File.Exists(Path.Combine(pipesDir, "created-pipelines.bin"))
                        || File.Exists(Path.Combine(pipesDir, "created-shaders.bin"));
                    try
                    {
                        int packs = 0;
                        foreach (string f in Directory.EnumerateFiles(pipesDir))
                        {
                            string fn = Path.GetFileName(f).ToLowerInvariant();
                            if (fn.EndsWith(".pack") || fn.Contains("recipe") || fn.Contains("catalog") || fn.EndsWith(".vicpsos2"))
                                packs++;
                        }
                        info.LarpPackOrCatalogCount = packs;
                    }
                    catch { }
                }
            }
            catch { }
            return info;
        }
    }
}
