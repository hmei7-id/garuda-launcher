using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace GarudaLauncher
{
    public sealed class ControlPos
    {
        public double X;
        public double Y;

        public ControlPos() { }
        public ControlPos(double x, double y) { X = x; Y = y; }
        public ControlPos Clone() { return new ControlPos(X, Y); }
    }

    public sealed class GamepadSnapshot
    {
        public bool Connected;
        public string Backend = "";
        public int Slot = -1;
        public string DeviceName = "";
        public ushort VendorId;
        public ushort ProductId;
        public string DetectedStyle = "xbox"; // "xbox" | "playstation" | "nintendo"
        public ushort Buttons;
        public uint RawButtonsMask;
        public double LeftTrigger;
        public double RightTrigger;
        public double LeftX;
        public double LeftY;
        public double RightX;
        public double RightY;

        public bool IsPressed(string key)
        {
            switch (key)
            {
                case "A": return (Buttons & GamepadButtons.A) != 0;
                case "B": return (Buttons & GamepadButtons.B) != 0;
                case "X": return (Buttons & GamepadButtons.X) != 0;
                case "Y": return (Buttons & GamepadButtons.Y) != 0;
                case "LB": return (Buttons & GamepadButtons.LB) != 0;
                case "RB": return (Buttons & GamepadButtons.RB) != 0;
                case "View": return (Buttons & GamepadButtons.View) != 0;
                case "Menu": return (Buttons & GamepadButtons.Menu) != 0;
                case "Guide": return (Buttons & GamepadButtons.Guide) != 0;
                case "LS": return (Buttons & GamepadButtons.LS) != 0;
                case "RS": return (Buttons & GamepadButtons.RS) != 0;
                case "DpadUp": return (Buttons & GamepadButtons.DpadUp) != 0;
                case "DpadDown": return (Buttons & GamepadButtons.DpadDown) != 0;
                case "DpadLeft": return (Buttons & GamepadButtons.DpadLeft) != 0;
                case "DpadRight": return (Buttons & GamepadButtons.DpadRight) != 0;
                case "LT": return LeftTrigger > 0.12;
                case "RT": return RightTrigger > 0.12;
                case "MoveUp": return LeftY > 0.35;
                case "MoveDown": return LeftY < -0.35;
                case "MoveLeft": return LeftX < -0.35;
                case "MoveRight": return LeftX > 0.35;
                default: return false;
            }
        }

        public double PressAmount(string key)
        {
            if (key == "LT") return Clamp01(LeftTrigger);
            if (key == "RT") return Clamp01(RightTrigger);
            if (key == "MoveUp") return Clamp01(LeftY);
            if (key == "MoveDown") return Clamp01(-LeftY);
            if (key == "MoveLeft") return Clamp01(-LeftX);
            if (key == "MoveRight") return Clamp01(LeftX);
            return IsPressed(key) ? 1.0 : 0.0;
        }

        public int FirstRawButtonPressed()
        {
            if (RawButtonsMask == 0) return 0;
            for (int i = 0; i < 32; i++)
            {
                if ((RawButtonsMask & (1u << i)) != 0) return i + 1;
            }
            return 0;
        }

        public string FirstLogicalButtonPressed()
        {
            if (IsPressed("A")) return "A";
            if (IsPressed("B")) return "B";
            if (IsPressed("X")) return "X";
            if (IsPressed("Y")) return "Y";
            if (IsPressed("LB")) return "LB";
            if (IsPressed("RB")) return "RB";
            if (IsPressed("LT")) return "LT";
            if (IsPressed("RT")) return "RT";
            if (IsPressed("View")) return "View";
            if (IsPressed("Menu")) return "Menu";
            if (IsPressed("LS")) return "LS";
            if (IsPressed("RS")) return "RS";
            if (IsPressed("DpadUp")) return "DpadUp";
            if (IsPressed("DpadDown")) return "DpadDown";
            if (IsPressed("DpadLeft")) return "DpadLeft";
            if (IsPressed("DpadRight")) return "DpadRight";
            if (IsPressed("Guide")) return "Guide";
            return null;
        }

        private static double Clamp01(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v) || v < 0.0) return 0.0;
            return v > 1.0 ? 1.0 : v;
        }
    }

    public static class GamepadButtons
    {
        public const ushort DpadUp = 0x0001;
        public const ushort DpadDown = 0x0002;
        public const ushort DpadLeft = 0x0004;
        public const ushort DpadRight = 0x0008;
        public const ushort Menu = 0x0010;
        public const ushort View = 0x0020;
        public const ushort LS = 0x0040;
        public const ushort RS = 0x0080;
        public const ushort LB = 0x0100;
        public const ushort RB = 0x0200;
        public const ushort Guide = 0x0400;
        public const ushort A = 0x1000;
        public const ushort B = 0x2000;
        public const ushort X = 0x4000;
        public const ushort Y = 0x8000;

        public static readonly string[] PadSlotOrder = new[]
        {
            "A", "B", "X", "Y", "LB", "RB", "LT", "RT",
            "View", "Menu", "LS", "RS",
            "DpadUp", "DpadDown", "DpadLeft", "DpadRight"
        };

        public static readonly string[] DraggableControlIds = new[]
        {
            "LT", "RT", "LB", "RB", "LS", "RS", "Dpad", "View", "Menu", "Guide", "A", "B", "X", "Y"
        };

        public static ushort MaskForLogical(string key)
        {
            switch (key)
            {
                case "A": return A;
                case "B": return B;
                case "X": return X;
                case "Y": return Y;
                case "LB": return LB;
                case "RB": return RB;
                case "View": return View;
                case "Menu": return Menu;
                case "Guide": return Guide;
                case "LS": return LS;
                case "RS": return RS;
                case "DpadUp": return DpadUp;
                case "DpadDown": return DpadDown;
                case "DpadLeft": return DpadLeft;
                case "DpadRight": return DpadRight;
                default: return 0;
            }
        }
    }

    public sealed class GamepadLayoutConfig
    {
        public const double CanvasW = 556.0;
        public const double CanvasH = 350.0;

        public string GlyphStyleMode = "auto";  // "auto" | "playstation" | "xbox" | "nintendo"
        public string GlyphStyle = "xbox";      // "xbox" | "playstation" | "nintendo"
        public string VisualPreset = "xbox";    // "xbox" | "playstation" | "nintendo" | "arcade" | "custom"
        public bool UseCustomPadButtons = false;
        public int[] PadButtons = new int[16] { 3, 2, 4, 1, 5, 6, 7, 8, 9, 10, 11, 12, 0, 0, 0, 0 };
        public Dictionary<string, ControlPos> Positions = new Dictionary<string, ControlPos>(StringComparer.OrdinalIgnoreCase);

        public GamepadLayoutConfig()
        {
            ApplyVisualPreset("xbox");
        }

        public static string LayoutFilePath
        {
            get { return Path.Combine(Paths.GarudaAppData, "gamepad-layout.ini"); }
        }

        public void ApplyVisualPreset(string preset)
        {
            string p = (preset ?? "xbox").Trim().ToLowerInvariant();
            if (p != "xbox" && p != "playstation" && p != "nintendo" && p != "arcade") p = "xbox";
            VisualPreset = p;
            Positions.Clear();

            // Base coordinates represent center (X, Y) on the 556x350 controller canvas.
            // Visual preset only updates Positions & VisualPreset (never overwrites PadButtons or explicit GlyphStyleMode).
            if (p == "playstation")
            {
                if (GlyphStyleMode == "auto") GlyphStyle = "playstation";
                Positions["LT"] = new ControlPos(177, 74);
                Positions["RT"] = new ControlPos(379, 74);
                Positions["LB"] = new ControlPos(173, 100);
                Positions["RB"] = new ControlPos(383, 100);
                Positions["Dpad"] = new ControlPos(172, 168);
                Positions["LS"] = new ControlPos(224, 232);
                Positions["RS"] = new ControlPos(332, 232);
                Positions["View"] = new ControlPos(230, 146);
                Positions["Menu"] = new ControlPos(326, 146);
                Positions["Guide"] = new ControlPos(278, 182);
                Positions["Y"] = new ControlPos(390, 144);
                Positions["X"] = new ControlPos(366, 168);
                Positions["B"] = new ControlPos(414, 168);
                Positions["A"] = new ControlPos(390, 192);
            }
            else if (p == "nintendo")
            {
                if (GlyphStyleMode == "auto") GlyphStyle = "nintendo";
                Positions["LT"] = new ControlPos(177, 74);
                Positions["RT"] = new ControlPos(379, 74);
                Positions["LB"] = new ControlPos(173, 100);
                Positions["RB"] = new ControlPos(383, 100);
                Positions["LS"] = new ControlPos(170, 170);
                Positions["Dpad"] = new ControlPos(222, 232);
                Positions["RS"] = new ControlPos(338, 232);
                Positions["View"] = new ControlPos(246, 166);
                Positions["Menu"] = new ControlPos(310, 166);
                Positions["Guide"] = new ControlPos(278, 194);
                Positions["Y"] = new ControlPos(390, 144);
                Positions["X"] = new ControlPos(366, 168);
                Positions["B"] = new ControlPos(414, 168);
                Positions["A"] = new ControlPos(390, 192);
            }
            else if (p == "arcade")
            {
                if (GlyphStyleMode == "auto") GlyphStyle = "xbox";
                Positions["LT"] = new ControlPos(150, 74);
                Positions["RT"] = new ControlPos(416, 192);
                Positions["LB"] = new ControlPos(214, 74);
                Positions["RB"] = new ControlPos(416, 152);
                Positions["LS"] = new ControlPos(156, 178);
                Positions["Dpad"] = new ControlPos(224, 240);
                Positions["RS"] = new ControlPos(292, 240);
                Positions["View"] = new ControlPos(252, 112);
                Positions["Menu"] = new ControlPos(304, 112);
                Positions["Guide"] = new ControlPos(278, 82);
                Positions["X"] = new ControlPos(348, 152);
                Positions["Y"] = new ControlPos(382, 152);
                Positions["A"] = new ControlPos(348, 192);
                Positions["B"] = new ControlPos(382, 192);
            }
            else
            {
                if (GlyphStyleMode == "auto") GlyphStyle = "xbox";
                Positions["LT"] = new ControlPos(177, 74);
                Positions["RT"] = new ControlPos(379, 74);
                Positions["LB"] = new ControlPos(173, 100);
                Positions["RB"] = new ControlPos(383, 100);
                Positions["LS"] = new ControlPos(170, 170);
                Positions["Dpad"] = new ControlPos(222, 232);
                Positions["RS"] = new ControlPos(338, 232);
                Positions["View"] = new ControlPos(246, 166);
                Positions["Menu"] = new ControlPos(310, 166);
                Positions["Guide"] = new ControlPos(278, 134);
                Positions["Y"] = new ControlPos(390, 144);
                Positions["X"] = new ControlPos(366, 168);
                Positions["B"] = new ControlPos(414, 168);
                Positions["A"] = new ControlPos(390, 192);
            }
        }

        public void ApplyPadButtonsPreset(string preset)
        {
            string p = (preset ?? "").Trim().ToLowerInvariant();
            if (p == "playstation")
            {
                PadButtons = new int[16] { 3, 2, 4, 1, 5, 6, 7, 8, 9, 10, 11, 12, 0, 0, 0, 0 };
                UseCustomPadButtons = true;
            }
            else if (p == "directinput")
            {
                PadButtons = new int[16] { 2, 3, 1, 4, 5, 6, 7, 8, 9, 10, 11, 12, 0, 0, 0, 0 };
                UseCustomPadButtons = true;
            }
            else if (p == "nintendo")
            {
                PadButtons = new int[16] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 0, 0, 0, 0 };
                UseCustomPadButtons = true;
            }
            else
            {
                UseCustomPadButtons = false;
            }
        }

        public void SwapLeftStickAndDpad()
        {
            ControlPos ls = GetPos("LS");
            ControlPos dp = GetPos("Dpad");
            Positions["LS"] = dp.Clone();
            Positions["Dpad"] = ls.Clone();
            VisualPreset = "custom";
        }

        public void SwapFaceABXY()
        {
            ControlPos a = GetPos("A"), b = GetPos("B"), x = GetPos("X"), y = GetPos("Y");
            Positions["A"] = b.Clone();
            Positions["B"] = a.Clone();
            Positions["X"] = y.Clone();
            Positions["Y"] = x.Clone();
            VisualPreset = "custom";
        }

        public ControlPos GetPos(string controlId)
        {
            ControlPos cp;
            if (Positions.TryGetValue(controlId, out cp) && cp != null)
                return new ControlPos(ClampX(cp.X), ClampY(cp.Y));
            return new ControlPos(CanvasW / 2.0, CanvasH / 2.0);
        }

        public void SetPos(string controlId, double x, double y)
        {
            Positions[controlId] = new ControlPos(ClampX(x), ClampY(y));
            VisualPreset = "custom";
        }

        public void GetBindingPinAnchor(string bindingKey, out double x, out double y)
        {
            if (bindingKey == "MoveUp") { ControlPos p = GetPos("LS"); x = p.X; y = p.Y - 20; return; }
            if (bindingKey == "MoveDown") { ControlPos p = GetPos("LS"); x = p.X; y = p.Y + 20; return; }
            if (bindingKey == "MoveLeft") { ControlPos p = GetPos("LS"); x = p.X - 20; y = p.Y; return; }
            if (bindingKey == "MoveRight") { ControlPos p = GetPos("LS"); x = p.X + 20; y = p.Y; return; }
            if (bindingKey == "DpadUp") { ControlPos p = GetPos("Dpad"); x = p.X; y = p.Y - 16; return; }
            if (bindingKey == "DpadDown") { ControlPos p = GetPos("Dpad"); x = p.X; y = p.Y + 16; return; }
            if (bindingKey == "DpadLeft") { ControlPos p = GetPos("Dpad"); x = p.X - 16; y = p.Y; return; }
            if (bindingKey == "DpadRight") { ControlPos p = GetPos("Dpad"); x = p.X + 16; y = p.Y; return; }
            ControlPos c = GetPos(bindingKey);
            x = c.X; y = c.Y;
        }

        public string FormatPadButtonsEnv()
        {
            if (!UseCustomPadButtons || PadButtons == null || PadButtons.Length < 12) return "";
            bool hasDpad = false;
            for (int i = 12; i < 16 && i < PadButtons.Length; i++)
                if (PadButtons[i] > 0) hasDpad = true;
            int count = hasDpad ? 16 : 12;
            string[] parts = new string[count];
            for (int i = 0; i < count; i++)
                parts[i] = Math.Max(0, Math.Min(32, PadButtons[i])).ToString(CultureInfo.InvariantCulture);
            return string.Join(",", parts);
        }

        public string GetGlyph(string logicalKey)
        {
            return GamepadBridge.GetGlyph(GlyphStyle, logicalKey);
        }

        public string GetGlyph(string logicalKey, string styleOverride)
        {
            string s = string.IsNullOrEmpty(styleOverride) ? GlyphStyle : styleOverride;
            return GamepadBridge.GetGlyph(s, logicalKey);
        }

        public string GetButtonColorHex(string logicalKey)
        {
            return GamepadBridge.GetButtonColorHex(GlyphStyle, logicalKey);
        }

        public string GetButtonColorHex(string logicalKey, string styleOverride)
        {
            string s = string.IsNullOrEmpty(styleOverride) ? GlyphStyle : styleOverride;
            return GamepadBridge.GetButtonColorHex(s, logicalKey);
        }

        public static double ClampX(double x)
        {
            if (double.IsNaN(x) || double.IsInfinity(x)) return CanvasW / 2.0;
            return Math.Max(105.0, Math.Min(CanvasW - 105.0, x));
        }

        public static double ClampY(double y)
        {
            if (double.IsNaN(y) || double.IsInfinity(y)) return CanvasH / 2.0;
            return Math.Max(46.0, Math.Min(CanvasH - 40.0, y));
        }

        public static GamepadLayoutConfig Load()
        {
            var cfg = new GamepadLayoutConfig();
            if (!File.Exists(LayoutFilePath)) return cfg;
            try
            {
                string[] lines = File.ReadAllLines(LayoutFilePath, Encoding.UTF8);
                string loadedPreset = null;
                string loadedGlyphMode = null;
                string loadedGlyphStyle = null;
                bool? loadedUseCustom = null;
                int[] loadedPadButtons = null;
                var loadedPositions = new Dictionary<string, ControlPos>(StringComparer.OrdinalIgnoreCase);

                foreach (string raw in lines)
                {
                    string t = raw.Trim();
                    if (t.Length == 0 || t.StartsWith("#")) continue;
                    int eq = t.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = t.Substring(0, eq).Trim();
                    string v = t.Substring(eq + 1).Trim();
                    if (string.Equals(k, "GlyphStyleMode", StringComparison.OrdinalIgnoreCase))
                    {
                        string gm = v.ToLowerInvariant();
                        if (gm == "auto" || gm == "xbox" || gm == "playstation" || gm == "nintendo")
                            loadedGlyphMode = gm;
                    }
                    else if (string.Equals(k, "GlyphStyle", StringComparison.OrdinalIgnoreCase))
                    {
                        string g = v.ToLowerInvariant();
                        if (g == "xbox" || g == "playstation" || g == "nintendo")
                            loadedGlyphStyle = g;
                    }
                    else if (string.Equals(k, "VisualPreset", StringComparison.OrdinalIgnoreCase))
                    {
                        string vp = v.ToLowerInvariant();
                        if (vp == "xbox" || vp == "playstation" || vp == "nintendo" || vp == "arcade" || vp == "custom")
                            loadedPreset = vp;
                    }
                    else if (string.Equals(k, "UseCustomPadButtons", StringComparison.OrdinalIgnoreCase))
                    {
                        loadedUseCustom = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                    }
                    else if (string.Equals(k, "PadButtons", StringComparison.OrdinalIgnoreCase))
                    {
                        string[] parts = v.Split(',');
                        if (parts.Length == 12 || parts.Length == 16)
                        {
                            int[] nums = new int[16];
                            bool ok = true;
                            for (int i = 0; i < parts.Length; i++)
                            {
                                int n;
                                if (!int.TryParse(parts[i].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < 0 || n > 32)
                                { ok = false; break; }
                                nums[i] = n;
                            }
                            if (ok) loadedPadButtons = nums;
                        }
                    }
                    else if (k.StartsWith("Pos.", StringComparison.OrdinalIgnoreCase))
                    {
                        string id = k.Substring(4).Trim();
                        string[] xy = v.Split(',');
                        double px, py;
                        if (xy.Length == 2 &&
                            double.TryParse(xy[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out px) &&
                            double.TryParse(xy[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out py))
                        {
                            loadedPositions[id] = new ControlPos(ClampX(px), ClampY(py));
                        }
                    }
                }

                // Apply in deterministic order regardless of INI line ordering
                if (loadedPreset != null)
                {
                    if (loadedPreset != "custom") cfg.ApplyVisualPreset(loadedPreset);
                    else cfg.VisualPreset = "custom";
                }
                if (loadedGlyphMode != null) cfg.GlyphStyleMode = loadedGlyphMode;
                if (loadedGlyphStyle != null) cfg.GlyphStyle = loadedGlyphStyle;
                if (cfg.GlyphStyleMode != "auto") cfg.GlyphStyle = cfg.GlyphStyleMode;
                if (loadedUseCustom.HasValue) cfg.UseCustomPadButtons = loadedUseCustom.Value;
                if (loadedPadButtons != null) cfg.PadButtons = loadedPadButtons;
                foreach (var kv in loadedPositions)
                    cfg.Positions[kv.Key] = kv.Value;
            }
            catch { }
            return cfg;
        }

        public void Save()
        {
            Directory.CreateDirectory(Paths.GarudaAppData);
            var sb = new StringBuilder();
            sb.AppendLine("# Saved by Garuda Launcher (interactive controller layout & GARUDA_PAD_BUTTONS)");
            sb.AppendLine("VisualPreset=" + VisualPreset);
            sb.AppendLine("GlyphStyleMode=" + GlyphStyleMode);
            sb.AppendLine("GlyphStyle=" + GlyphStyle);
            sb.AppendLine("UseCustomPadButtons=" + (UseCustomPadButtons ? "1" : "0"));
            string[] pb = new string[16];
            for (int i = 0; i < 16; i++)
                pb[i] = ((PadButtons != null && i < PadButtons.Length) ? PadButtons[i] : 0).ToString(CultureInfo.InvariantCulture);
            sb.AppendLine("PadButtons=" + string.Join(",", pb));
            foreach (string id in GamepadButtons.DraggableControlIds)
            {
                ControlPos p = GetPos(id);
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "Pos.{0}={1:0.0},{2:0.0}", id, p.X, p.Y));
            }
            File.WriteAllText(LayoutFilePath, sb.ToString(), Paths.Utf8NoBom);
        }
    }

    public static class GamepadBridge
    {
        // ==================== WinMM Constants & P/Invoke ====================
        private const uint JOY_RETURNALL = 0x000000FFu;
        private const uint JOYCAPS_HASZ = 0x0001u;
        private const uint JOYCAPS_HASR = 0x0002u;
        private const uint JOYCAPS_HASU = 0x0004u;
        private const uint JOYCAPS_HASV = 0x0008u;
        private const uint JOYCAPS_HASPOV = 0x0010u;

        // Verified against Windows SDK 10.0.26100.0\um\mmsyscom.h (#include <pshpack1.h>) & joystickapi.h
        [StructLayout(LayoutKind.Sequential, Pack = 1, CharSet = CharSet.Unicode)]
        private struct JOYCAPSW
        {
            public ushort wMid;
            public ushort wPid;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string szPname;
            public uint wXmin;
            public uint wXmax;
            public uint wYmin;
            public uint wYmax;
            public uint wZmin;
            public uint wZmax;
            public uint wNumButtons;
            public uint wPeriodMin;
            public uint wPeriodMax;
            public uint wRmin;
            public uint wRmax;
            public uint wUmin;
            public uint wUmax;
            public uint wVmin;
            public uint wVmax;
            public uint wCaps;
            public uint wMaxAxes;
            public uint wNumAxes;
            public uint wMaxButtons;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string szRegKey;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szOEMVxD;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct JOYINFOEX
        {
            public uint dwSize;
            public uint dwFlags;
            public uint dwXpos;
            public uint dwYpos;
            public uint dwZpos;
            public uint dwRpos;
            public uint dwUpos;
            public uint dwVpos;
            public uint dwButtons;
            public uint dwButtonNumber;
            public uint dwPOV;
            public uint dwReserved1;
            public uint dwReserved2;
        }

        [DllImport("winmm.dll")]
        private static extern uint joyGetNumDevs();

        [DllImport("winmm.dll")]
        private static extern uint joyGetPosEx(uint uJoyID, ref JOYINFOEX pji);

        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        private static extern uint joyGetDevCapsW(uint uJoyID, ref JOYCAPSW pjc, uint cbjc);

        // ==================== SetupAPI / HID / Kernel32 P/Invoke ====================
        private const uint DIGCF_PRESENT = 0x00000002u;
        private const uint DIGCF_DEVICEINTERFACE = 0x00000010u;
        private const uint GENERIC_READ = 0x80000000u;
        private const uint GENERIC_WRITE = 0x40000000u;
        private const uint FILE_SHARE_READ = 0x00000001u;
        private const uint FILE_SHARE_WRITE = 0x00000002u;
        private const uint OPEN_EXISTING = 3u;
        private const uint FILE_FLAG_OVERLAPPED = 0x40000000u;
        private const uint ERROR_IO_PENDING = 997u;
        private const uint WAIT_OBJECT_0 = 0x00000000u;
        private const uint WAIT_TIMEOUT = 0x00000102u;
        private const int HIDP_STATUS_SUCCESS = 0x00110000;
        private const int HidP_Input = 0;
        private const ushort USAGE_PAGE_GENERIC_DESKTOP = 0x0001;
        private const ushort USAGE_PAGE_BUTTON = 0x0009;
        private const ushort USAGE_JOYSTICK = 0x0004;
        private const ushort USAGE_GAMEPAD = 0x0005;
        private const ushort USAGE_X = 0x0030;
        private const ushort USAGE_HAT = 0x0039;
        private const ushort USAGE_START = 0x003D;
        private const ushort USAGE_SELECT = 0x003E;

        [StructLayout(LayoutKind.Sequential)]
        private struct SP_DEVICE_INTERFACE_DATA
        {
            public uint cbSize;
            public Guid InterfaceClassGuid;
            public uint Flags;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct HIDD_ATTRIBUTES
        {
            public uint Size;
            public ushort VendorID;
            public ushort ProductID;
            public ushort VersionNumber;
        }

        // Verified against Windows SDK 10.0.26100.0\shared\hidpi.h
        [StructLayout(LayoutKind.Sequential)]
        private struct HIDP_CAPS
        {
            public ushort Usage;
            public ushort UsagePage;
            public ushort InputReportByteLength;
            public ushort OutputReportByteLength;
            public ushort FeatureReportByteLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)]
            public ushort[] Reserved;
            public ushort NumberLinkCollectionNodes;
            public ushort NumberInputButtonCaps;
            public ushort NumberInputValueCaps;
            public ushort NumberInputDataIndices;
            public ushort NumberOutputButtonCaps;
            public ushort NumberOutputValueCaps;
            public ushort NumberOutputDataIndices;
            public ushort NumberFeatureButtonCaps;
            public ushort NumberFeatureValueCaps;
            public ushort NumberFeatureDataIndices;
        }

        // Verified against Windows SDK 10.0.19041.0\shared\hidpi.h
        [StructLayout(LayoutKind.Sequential)]
        private struct HIDP_VALUE_CAPS
        {
            public ushort UsagePage;
            public byte ReportID;
            public byte IsAlias;
            public ushort BitField;
            public ushort LinkCollection;
            public ushort LinkUsage;
            public ushort LinkUsagePage;
            public byte IsRange;
            public byte IsStringRange;
            public byte IsDesignatorRange;
            public byte IsAbsolute;
            public byte HasNull;
            public byte Reserved;
            public ushort BitSize;
            public ushort ReportCount;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 5)]
            public ushort[] Reserved2;
            public uint UnitsExp;
            public uint Units;
            public int LogicalMin;
            public int LogicalMax;
            public int PhysicalMin;
            public int PhysicalMax;
            public ushort UsageMinOrUsage;
            public ushort UsageMaxOrReserved1;
            public ushort StringMinOrIndex;
            public ushort StringMaxOrReserved2;
            public ushort DesignatorMinOrIndex;
            public ushort DesignatorMaxOrReserved3;
            public ushort DataIndexMinOrIndex;
            public ushort DataIndexMaxOrReserved4;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct OVERLAPPED
        {
            public UIntPtr Internal;
            public UIntPtr InternalHigh;
            public uint Offset;
            public uint OffsetHigh;
            public IntPtr hEvent;
        }

        [DllImport("hid.dll")]
        private static extern void HidD_GetHidGuid(out Guid hidGuid);

        [DllImport("hid.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool HidD_GetAttributes(IntPtr hidDeviceObject, ref HIDD_ATTRIBUTES attributes);

        [DllImport("hid.dll", CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool HidD_GetProductString(IntPtr hidDeviceObject, byte[] buffer, uint bufferLength);

        [DllImport("hid.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool HidD_GetPreparsedData(IntPtr hidDeviceObject, out IntPtr preparsedData);

        [DllImport("hid.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool HidD_FreePreparsedData(IntPtr preparsedData);

        [DllImport("hid.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool HidD_GetFeature(IntPtr hidDeviceObject, byte[] reportBuffer, uint reportBufferLength);

        [DllImport("hid.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool HidD_SetNumInputBuffers(IntPtr hidDeviceObject, uint numberBuffers);

        [DllImport("hid.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool HidD_FlushQueue(IntPtr hidDeviceObject);

        [DllImport("hid.dll")]
        private static extern int HidP_GetCaps(IntPtr preparsedData, out HIDP_CAPS capabilities);

        [DllImport("hid.dll")]
        private static extern int HidP_GetValueCaps(int reportType, [Out] HIDP_VALUE_CAPS[] valueCaps, ref ushort valueCapsLength, IntPtr preparsedData);

        [DllImport("hid.dll")]
        private static extern uint HidP_MaxUsageListLength(int reportType, ushort usagePage, IntPtr preparsedData);

        [DllImport("hid.dll")]
        private static extern int HidP_GetUsageValue(int reportType, ushort usagePage, ushort linkCollection, ushort usage, out uint usageValue, IntPtr preparsedData, byte[] report, uint reportLength);

        [DllImport("hid.dll")]
        private static extern int HidP_GetUsages(int reportType, ushort usagePage, ushort linkCollection, [Out] ushort[] usageList, ref uint usageLength, IntPtr preparsedData, byte[] report, uint reportLength);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr SetupDiGetClassDevsW(ref Guid classGuid, IntPtr enumerator, IntPtr hwndParent, uint flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetupDiEnumDeviceInterfaces(IntPtr deviceInfoSet, IntPtr deviceInfoData, ref Guid interfaceClassGuid, uint memberIndex, ref SP_DEVICE_INTERFACE_DATA deviceInterfaceData);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetupDiGetDeviceInterfaceDetailW(IntPtr deviceInfoSet, ref SP_DEVICE_INTERFACE_DATA deviceInterfaceData, IntPtr deviceInterfaceDetailData, uint deviceInterfaceDetailDataSize, out uint requiredSize, IntPtr deviceInfoData);

        [DllImport("setupapi.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateFileW(string fileName, uint desiredAccess, uint shareMode, IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ReadFile(IntPtr file, IntPtr buffer, uint numberOfBytesToRead, out uint numberOfBytesRead, ref OVERLAPPED overlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CancelIoEx(IntPtr file, IntPtr overlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetOverlappedResult(IntPtr file, ref OVERLAPPED overlapped, out uint numberOfBytesTransferred, [MarshalAs(UnmanagedType.Bool)] bool wait);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateEventW(IntPtr eventAttributes, [MarshalAs(UnmanagedType.Bool)] bool manualReset, [MarshalAs(UnmanagedType.Bool)] bool initialState, IntPtr name);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetEvent(IntPtr handle);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ResetEvent(IntPtr handle);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint WaitForMultipleObjects(uint count, IntPtr[] handles, [MarshalAs(UnmanagedType.Bool)] bool waitAll, uint milliseconds);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr handle);

        // ==================== Public Simulation & Style APIs ====================
        // Optional simulated snapshot used exclusively for automated visual verification (--simulate-pad)
        public static GamepadSnapshot SimulatedSnapshot = null;

        public static GamepadSnapshot CreateSimulatedSnapshot(string mode)
        {
            if (string.IsNullOrWhiteSpace(mode)) return null;
            string m = mode.Trim().ToLowerInvariant();
            if (m == "off" || m == "none" || m == "km")
            {
                return new GamepadSnapshot
                {
                    Connected = false,
                    Backend = "SimulatedOff",
                    DetectedStyle = "xbox"
                };
            }
            if (m == "ps4" || m == "ds4")
            {
                return new GamepadSnapshot
                {
                    Connected = true,
                    Backend = "Simulated",
                    DeviceName = "Sony DualShock 4",
                    VendorId = 0x054C,
                    ProductId = 0x09CC,
                    DetectedStyle = "playstation"
                };
            }
            if (m == "ps3" || m == "playstation" || m == "ps" || m == "dualsense" || m == "ds3")
            {
                return new GamepadSnapshot
                {
                    Connected = true,
                    Backend = "Simulated",
                    Slot = 0,
                    DeviceName = "PlayStation / DualShock 3",
                    VendorId = 0x054C,
                    ProductId = 0x0268,
                    DetectedStyle = "playstation"
                };
            }
            if (m == "nintendo" || m == "switch")
            {
                return new GamepadSnapshot
                {
                    Connected = true,
                    Backend = "Simulated",
                    Slot = 0,
                    DeviceName = "Nintendo Pro Controller",
                    VendorId = 0x057E,
                    ProductId = 0x2009,
                    DetectedStyle = "nintendo"
                };
            }
            return new GamepadSnapshot
            {
                Connected = true,
                Backend = "Simulated",
                Slot = 0,
                DeviceName = "Xbox Wireless Controller",
                VendorId = 0x045E,
                ProductId = 0x028E,
                DetectedStyle = "xbox"
            };
        }

        public static string ClassifyDeviceStyle(ushort vendorId, ushort productId, string deviceName, bool pnpPlayStationHint)
        {
            if (vendorId == 0x054C) return "playstation";
            if (vendorId == 0x0079 || vendorId == 0x2563 || vendorId == 0x0E6F ||
                vendorId == 0x11C0 || vendorId == 0x0810 || vendorId == 0x1A34 ||
                vendorId == 0x146B || vendorId == 0x20D6)
                return "playstation";
            if (pnpPlayStationHint) return "playstation";

            string up = (deviceName ?? "").ToUpperInvariant();
            if (up.Contains("PS3") || up.Contains("PLAYSTATION") || up.Contains("DUALSHOCK") ||
                up.Contains("DUALSENSE") || up.Contains("SIXAXIS") || up.Contains("SHANWAN") ||
                up.Contains("DRAGONRISE") || up.Contains("P3"))
                return "playstation";

            if (vendorId == 0x057E || up.Contains("NINTENDO") || up.Contains("PRO CONTROLLER") || up.Contains("JOY-CON"))
                return "nintendo";

            return "xbox";
        }

        public static string ResolveEffectiveUiMode(LauncherConfig cfg, GamepadSnapshot snap)
        {
            string cm = (cfg != null && cfg.ControlsMode != null) ? cfg.ControlsMode.Trim().ToLowerInvariant() : "auto";
            if (cm == "keyboard") return "keyboard";
            if (cm == "gamepad" || cm == "dualsense") return "gamepad";
            return (snap != null && snap.Connected) ? "gamepad" : "keyboard";
        }

        public static string ResolveEffectiveGlyphStyle(LauncherConfig cfg, GamepadLayoutConfig layout, GamepadSnapshot snap)
        {
            string cm = (cfg != null && cfg.ControlsMode != null) ? cfg.ControlsMode.Trim().ToLowerInvariant() : "auto";
            if (cm == "dualsense") return "playstation";

            string gm = (layout != null && !string.IsNullOrEmpty(layout.GlyphStyleMode)) ? layout.GlyphStyleMode.Trim().ToLowerInvariant() : "auto";
            if (gm == "playstation" || gm == "xbox" || gm == "nintendo") return gm;

            if (snap != null && snap.Connected)
            {
                if (snap.DetectedStyle == "playstation" || snap.DetectedStyle == "nintendo")
                    return snap.DetectedStyle;
                if (layout != null && (layout.GlyphStyle == "playstation" || layout.GlyphStyle == "xbox" || layout.GlyphStyle == "nintendo"))
                    return layout.GlyphStyle;
                return "xbox";
            }
            if (layout != null && (layout.GlyphStyle == "playstation" || layout.GlyphStyle == "xbox" || layout.GlyphStyle == "nintendo"))
                return layout.GlyphStyle;
            return "xbox";
        }

        public static string GetGlyph(string style, string logicalKey)
        {
            string st = (style ?? "xbox").Trim().ToLowerInvariant();
            if (st == "playstation")
            {
                switch (logicalKey)
                {
                    case "A": return "✕";
                    case "B": return "○";
                    case "X": return "□";
                    case "Y": return "△";
                    case "LB": return "L1";
                    case "RB": return "R1";
                    case "LT": return "L2";
                    case "RT": return "R2";
                    case "View": return "Share";
                    case "Menu": return "Opt";
                    case "Guide": return "PS";
                    case "LS": return "L3";
                    case "RS": return "R3";
                    default: return logicalKey;
                }
            }
            if (st == "nintendo")
            {
                switch (logicalKey)
                {
                    case "A": return "B";
                    case "B": return "A";
                    case "X": return "Y";
                    case "Y": return "X";
                    case "LB": return "L";
                    case "RB": return "R";
                    case "LT": return "ZL";
                    case "RT": return "ZR";
                    case "View": return "−";
                    case "Menu": return "+";
                    case "Guide": return "Home";
                    case "LS": return "L3";
                    case "RS": return "R3";
                    default: return logicalKey;
                }
            }
            switch (logicalKey)
            {
                case "View": return "View";
                case "Menu": return "Menu";
                case "Guide": return "Guide";
                default: return logicalKey;
            }
        }

        public static string GetButtonColorHex(string style, string logicalKey)
        {
            string st = (style ?? "xbox").Trim().ToLowerInvariant();
            if (st == "playstation")
            {
                switch (logicalKey)
                {
                    case "A": return "#FF38BDF8"; // Cross blue
                    case "B": return "#FFEF4444"; // Circle red
                    case "X": return "#FFEC4899"; // Square pink
                    case "Y": return "#FF22C55E"; // Triangle green
                }
            }
            else if (st == "nintendo")
            {
                switch (logicalKey)
                {
                    case "A": return "#FFF59E0B";
                    case "B": return "#FFEF4444";
                    case "X": return "#FF22C55E";
                    case "Y": return "#FF38BDF8";
                }
            }
            switch (logicalKey)
            {
                case "A": return "#FF22C55E";
                case "B": return "#FFEF4444";
                case "X": return "#FF38BDF8";
                case "Y": return "#FFF59E0B";
                case "LB": case "RB": case "Guide": return "#FF38BDF8";
                case "LT": case "RT": return "#FFA855F7";
                default: return "#FF94A3B8";
            }
        }

        // ==================== Direct HID State & Structures ====================
        private enum SonyKind
        {
            None = 0,
            DualShock3 = 1,
            DualShock4 = 2,
            DualSense = 3
        }

        private sealed class HidRange
        {
            public long Min;
            public long Max;
            public bool Signed;
            public int Bits;

            public static HidRange Create(int minIn, int maxIn, ushort bitsIn)
            {
                int bits = Math.Max(1, Math.Min(32, (int)bitsIn));
                long mask = (bits == 32) ? 0xFFFFFFFFL : ((1L << bits) - 1L);
                long min = minIn;
                long max = maxIn;
                bool signed = min < 0;
                if (max < min)
                {
                    min = min & mask;
                    max = max & mask;
                    signed = false;
                }
                if (max <= min) return null;
                return new HidRange { Min = min, Max = max, Signed = signed, Bits = bits };
            }

            public long Decode(uint rawIn)
            {
                long mask = (Bits == 32) ? 0xFFFFFFFFL : ((1L << Bits) - 1L);
                long raw = ((long)rawIn) & mask;
                if (Signed && ((raw >> (Bits - 1)) & 1L) != 0)
                    raw -= (1L << Bits);
                return raw;
            }

            public double Stick(long value)
            {
                double span = (double)(Max - Min);
                if (span <= 0.0) return 0.0;
                double v = 2.0 * (value - Min) / span - 1.0;
                if (v < -1.0) return -1.0;
                if (v > 1.0) return 1.0;
                return Math.Abs(v) < 0.08 ? 0.0 : v;
            }

            public double Trigger(long value)
            {
                double span = (double)(Max - Min);
                if (span <= 0.0) return 0.0;
                double v = (value - Min) / span;
                if (v < 0.0) return 0.0;
                if (v > 1.0) return 1.0;
                return v;
            }
        }

        private sealed class HidShape
        {
            public readonly HidRange[] Axes = new HidRange[6]; // X, Y, Z, Rx, Ry, Rz
            public HidRange Hat;
        }

        private sealed class HidReaderEntry
        {
            public string PathLower;
            public string DeviceName;
            public ushort VendorId;
            public ushort ProductId;
            public SonyKind Sony;
            public bool Bluetooth;
            public bool Dongle;
            public int InputReportLen;
            public int FeatureReportLen;
            public HidShape Shape;
            public IntPtr PreparsedData;
            public IntPtr ReadHandle;
            public int ButtonCapCount;
            public int DesktopCapCount;

            public volatile bool Closed;
            public volatile bool HasReport;
            public readonly object HandleLock = new object();
            public readonly object DataLock = new object();

            // Sony parsed state
            public bool SonyEmpty;
            public ushort SonyButtons;
            public uint SonyRawMask;
            public double SonyLt, SonyRt, SonyLx, SonyLy, SonyRx, SonyRy;

            // Generic HID raw state (evaluated against live layout.PadButtons in Poll)
            public readonly bool[] AxisValid = new bool[6];
            public readonly long[] AxisVals = new long[6];
            public bool HatValid;
            public long HatVal;
            public uint RawButtonsMask;
            public bool DesktopStart;
            public bool DesktopSelect;
            public ushort DesktopDpad;
        }

        private static readonly object _hidLock = new object();
        private static readonly List<HidReaderEntry> _hidReaders = new List<HidReaderEntry>();
        private static readonly HashSet<string> _ignoredHidPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<uint, JOYCAPSW> _capsCache = new Dictionary<uint, JOYCAPSW>();
        private static DateTime _lastCapsRefresh = DateTime.MinValue;

        private static volatile bool _pnpPlayStationHint = false;
        private static volatile bool _hidRescanNeeded = true;
        private static volatile bool _shutdown = false;
        private static bool _preferDualShock4;
        private static IntPtr _stopEvent = IntPtr.Zero;
        private static IntPtr _wakeEvent = IntPtr.Zero;
        private static Thread _scanThread = null;

        private static void EnsureEventsCreated()
        {
            if (_stopEvent == IntPtr.Zero)
                _stopEvent = CreateEventW(IntPtr.Zero, true, false, IntPtr.Zero);
            if (_wakeEvent == IntPtr.Zero)
                _wakeEvent = CreateEventW(IntPtr.Zero, false, false, IntPtr.Zero);
        }

        private static void EnsureScannerStarted()
        {
            if (_shutdown || _scanThread != null) return;
            lock (_hidLock)
            {
                if (_shutdown || _scanThread != null) return;
                EnsureEventsCreated();
                var th = new Thread(HidScannerLoop);
                th.IsBackground = true;
                th.Name = "GarudaHidScanner";
                _scanThread = th;
                th.Start();
            }
        }

        public static void ProbeInitial()
        {
            if (_shutdown) return;
            EnsureEventsCreated();
            RefreshPnpHint();
            ScanHidDevices();

            // Wait briefly if an HID pad was opened and hasn't delivered its first report yet
            bool needWait = false;
            lock (_hidLock)
            {
                for (int i = 0; i < _hidReaders.Count; i++)
                {
                    if (!_hidReaders[i].Closed && !_hidReaders[i].HasReport) { needWait = true; break; }
                }
            }
            if (needWait)
            {
                for (int w = 0; w < 12; w++)
                {
                    Thread.Sleep(10);
                    bool anyReport = false;
                    lock (_hidLock)
                    {
                        for (int i = 0; i < _hidReaders.Count; i++)
                        {
                            if (!_hidReaders[i].Closed && _hidReaders[i].HasReport) { anyReport = true; break; }
                        }
                    }
                    if (anyReport) break;
                }
            }
            EnsureScannerStarted();
        }

        public static void InvalidateDeviceCache()
        {
            lock (_hidLock)
            {
                _capsCache.Clear();
                _lastCapsRefresh = DateTime.MinValue;
                _ignoredHidPaths.Clear();
                _hidRescanNeeded = true;
            }
            if (_wakeEvent != IntPtr.Zero) SetEvent(_wakeEvent);
        }

        public static void PauseForGame()
        {
            Shutdown();
            lock (_hidLock)
            {
                _scanThread = null;
            }
        }

        public static void ResumeAfterGame()
        {
            lock (_hidLock)
            {
                _shutdown = false;
                _scanThread = null;
                if (_stopEvent != IntPtr.Zero) ResetEvent(_stopEvent);
                _hidRescanNeeded = true;
            }
            ProbeInitial();
        }

        public static void Shutdown()
        {
            _shutdown = true;
            if (_stopEvent != IntPtr.Zero) SetEvent(_stopEvent);
            if (_wakeEvent != IntPtr.Zero) SetEvent(_wakeEvent);

            List<HidReaderEntry> toClose;
            lock (_hidLock)
            {
                toClose = new List<HidReaderEntry>(_hidReaders);
                _hidReaders.Clear();
                _ignoredHidPaths.Clear();
                _capsCache.Clear();
            }
            for (int i = 0; i < toClose.Count; i++)
            {
                var entry = toClose[i];
                lock (entry.HandleLock)
                {
                    if (!entry.Closed && entry.ReadHandle != IntPtr.Zero)
                        CancelIoEx(entry.ReadHandle, IntPtr.Zero);
                    entry.Closed = true;
                }
            }
        }

        public static GamepadSnapshot Poll(GamepadLayoutConfig layout)
        {
            if (SimulatedSnapshot != null) return SimulatedSnapshot;
            if (!_shutdown && _scanThread == null) EnsureScannerStarted();

            // 1. Primary: XInput (slots 0..3, with #100 XInputGetStateEx Guide/PS-Home support)
            int xIdx;
            XInputBridge.State xst;
            bool isEx;
            if (XInputBridge.PollAny(out xIdx, out xst, out isEx))
            {
                var gp = xst.Gamepad;
                GamepadSnapshot dualShock4 = PollActiveHid(layout, true);
                string name = "XInput Controller #" + (xIdx + 1);
                var snap = new GamepadSnapshot
                {
                    Connected = true,
                    Backend = isEx ? "XInput (Ex)" : "XInput",
                    Slot = xIdx,
                    DeviceName = name,
                    DetectedStyle = ClassifyDeviceStyle(0, 0, name, _pnpPlayStationHint && dualShock4 == null),
                    Buttons = gp.Buttons,
                    LeftTrigger = gp.LeftTrigger / 255.0,
                    RightTrigger = gp.RightTrigger / 255.0,
                    LeftX = NormalizeShortAxis(gp.ThumbLX),
                    LeftY = NormalizeShortAxis(gp.ThumbLY),
                    RightX = NormalizeShortAxis(gp.ThumbRX),
                    RightY = NormalizeShortAxis(gp.ThumbRY)
                };
                snap.RawButtonsMask = EncodeXInputAsRawMask(gp);
                return SelectActivePad(snap, dualShock4);
            }

            // 2. Direct HID (Sony DS3 / DS4 / DualSense + Generic HID gamepads)
            GamepadSnapshot hidSnap = PollActiveHid(layout);
            if (hidSnap != null && hidSnap.Connected)
            {
                _preferDualShock4 = ClassifySony(hidSnap.VendorId, hidSnap.ProductId) == SonyKind.DualShock4;
                return hidSnap;
            }
            _preferDualShock4 = false;

            // 3. Fallback: WinMM DirectInput/HID legacy joysticks (slots 0..15)
            try
            {
                uint num = joyGetNumDevs();
                if (num > 16) num = 16;
                lock (_hidLock)
                {
                    if ((DateTime.UtcNow - _lastCapsRefresh).TotalSeconds > 5.0)
                    {
                        _capsCache.Clear();
                        _lastCapsRefresh = DateTime.UtcNow;
                    }
                }
                for (uint id = 0; id < num; id++)
                {
                    var ji = new JOYINFOEX();
                    ji.dwSize = (uint)Marshal.SizeOf(typeof(JOYINFOEX));
                    ji.dwFlags = JOY_RETURNALL;
                    if (joyGetPosEx(id, ref ji) != 0) continue;

                    JOYCAPSW caps;
                    bool hasCaps;
                    lock (_hidLock)
                    {
                        hasCaps = _capsCache.TryGetValue(id, out caps);
                    }
                    if (!hasCaps)
                    {
                        caps = new JOYCAPSW();
                        if (joyGetDevCapsW(id, ref caps, (uint)Marshal.SizeOf(typeof(JOYCAPSW))) == 0)
                        {
                            lock (_hidLock) { _capsCache[id] = caps; }
                        }
                    }

                    int[] map = ResolvePadMap(layout, caps.wMid);
                    ushort btns = 0;
                    double lt = 0.0, rt = 0.0;
                    for (int s = 0; s < 16 && s < map.Length; s++)
                    {
                        int num1 = map[s];
                        if (num1 <= 0 || num1 > 32) continue;
                        bool down = (ji.dwButtons & (1u << (num1 - 1))) != 0;
                        if (!down) continue;
                        if (s == 6) lt = 1.0;
                        else if (s == 7) rt = 1.0;
                        else btns |= GamepadButtons.MaskForLogical(GamepadButtons.PadSlotOrder[s]);
                    }

                    if ((caps.wCaps & JOYCAPS_HASPOV) != 0 && ji.dwPOV < 36000)
                    {
                        uint pov = ji.dwPOV;
                        if (pov <= 4500 || pov >= 31500) btns |= GamepadButtons.DpadUp;
                        if (pov >= 4500 && pov <= 13500) btns |= GamepadButtons.DpadRight;
                        if (pov >= 13500 && pov <= 22500) btns |= GamepadButtons.DpadDown;
                        if (pov >= 22500 && pov <= 31500) btns |= GamepadButtons.DpadLeft;
                    }

                    double lx = NormalizeUintAxis(ji.dwXpos, caps.wXmin, caps.wXmax);
                    double ly = -NormalizeUintAxis(ji.dwYpos, caps.wYmin, caps.wYmax);
                    double rx = 0.0, ry = 0.0;
                    bool hasZ = (caps.wCaps & JOYCAPS_HASZ) != 0;
                    bool hasR = (caps.wCaps & JOYCAPS_HASR) != 0;
                    bool hasU = (caps.wCaps & JOYCAPS_HASU) != 0;
                    bool hasV = (caps.wCaps & JOYCAPS_HASV) != 0;
                    if (hasZ && hasR)
                    {
                        rx = NormalizeUintAxis(ji.dwZpos, caps.wZmin, caps.wZmax);
                        ry = -NormalizeUintAxis(ji.dwRpos, caps.wRmin, caps.wRmax);
                    }
                    else if (hasU && hasV)
                    {
                        rx = NormalizeUintAxis(ji.dwUpos, caps.wUmin, caps.wUmax);
                        ry = -NormalizeUintAxis(ji.dwVpos, caps.wVmin, caps.wVmax);
                    }
                    else
                    {
                        if (hasZ) rx = NormalizeUintAxis(ji.dwZpos, caps.wZmin, caps.wZmax);
                        else if (hasU) rx = NormalizeUintAxis(ji.dwUpos, caps.wUmin, caps.wUmax);
                        if (hasR) ry = -NormalizeUintAxis(ji.dwRpos, caps.wRmin, caps.wRmax);
                        else if (hasV) ry = -NormalizeUintAxis(ji.dwVpos, caps.wVmin, caps.wVmax);
                    }

                    string name = !string.IsNullOrWhiteSpace(caps.szPname) ? caps.szPname.Trim() : ("USB Joystick #" + (id + 1));
                    return new GamepadSnapshot
                    {
                        Connected = true,
                        Backend = "WinMM",
                        Slot = (int)id,
                        DeviceName = name,
                        VendorId = caps.wMid,
                        ProductId = caps.wPid,
                        DetectedStyle = ClassifyDeviceStyle(caps.wMid, caps.wPid, name, _pnpPlayStationHint),
                        Buttons = btns,
                        RawButtonsMask = ji.dwButtons,
                        LeftTrigger = lt,
                        RightTrigger = rt,
                        LeftX = lx,
                        LeftY = ly,
                        RightX = rx,
                        RightY = ry
                    };
                }
            }
            catch { }

            return new GamepadSnapshot { Connected = false };
        }

        private static GamepadSnapshot SelectActivePad(GamepadSnapshot xinput, GamepadSnapshot dualShock4)
        {
            if (dualShock4 == null || HasPadInput(xinput))
                _preferDualShock4 = false;
            else if (HasPadInput(dualShock4))
                _preferDualShock4 = true;

            return _preferDualShock4 ? dualShock4 : xinput;
        }

        private static bool HasPadInput(GamepadSnapshot pad)
        {
            return pad.Buttons != 0 || pad.LeftTrigger > 0.20 || pad.RightTrigger > 0.20 ||
                Math.Abs(pad.LeftX) > 0.35 || Math.Abs(pad.LeftY) > 0.35 ||
                Math.Abs(pad.RightX) > 0.35 || Math.Abs(pad.RightY) > 0.35;
        }

        // ==================== HID Background Scanner & Readers ====================
        private static void HidScannerLoop()
        {
            while (!_shutdown)
            {
                try
                {
                    if (_hidRescanNeeded)
                    {
                        _hidRescanNeeded = false;
                        RefreshPnpHint();
                    }
                    else
                    {
                        RefreshPnpHint();
                    }
                    ScanHidDevices();
                }
                catch { }

                if (_shutdown) break;
                IntPtr[] waits = new[] { _stopEvent, _wakeEvent };
                uint w = WaitForMultipleObjects(2, waits, false, 2000);
                if (w == WAIT_OBJECT_0 || _shutdown) break;
            }
        }

        private static void RefreshPnpHint()
        {
            bool psHint = false;
            try
            {
                string[] services = new[] { "BthPS3", "DsHidMini", "ScpVBus" };
                for (int i = 0; i < services.Length; i++)
                {
                    using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\" + services[i] + @"\Enum"))
                    {
                        if (k != null)
                        {
                            object cnt = k.GetValue("Count");
                            if (cnt != null && Convert.ToInt32(cnt) > 0)
                            {
                                psHint = true;
                                break;
                            }
                        }
                    }
                }
            }
            catch { }

            if (!psHint)
            {
                lock (_hidLock)
                {
                    for (int i = 0; i < _hidReaders.Count; i++)
                    {
                        var r = _hidReaders[i];
                        if (!r.Closed && (r.VendorId == 0x054C || r.PathLower.Contains("vid_054c") || r.PathLower.Contains("bthps3") || r.PathLower.Contains("dshidmini")))
                        {
                            psHint = true;
                            break;
                        }
                    }
                }
            }
            _pnpPlayStationHint = psHint;
        }

        private static List<string> EnumerateHidPaths()
        {
            var list = new List<string>();
            Guid hidGuid;
            HidD_GetHidGuid(out hidGuid);
            IntPtr set = SetupDiGetClassDevsW(ref hidGuid, IntPtr.Zero, IntPtr.Zero, DIGCF_PRESENT | DIGCF_DEVICEINTERFACE);
            if (set == IntPtr.Zero || set == new IntPtr(-1)) return list;

            try
            {
                for (uint idx = 0; idx < 512; idx++)
                {
                    var ifData = new SP_DEVICE_INTERFACE_DATA();
                    ifData.cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVICE_INTERFACE_DATA));
                    if (!SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref hidGuid, idx, ref ifData))
                        break;

                    uint reqSize = 0;
                    SetupDiGetDeviceInterfaceDetailW(set, ref ifData, IntPtr.Zero, 0, out reqSize, IntPtr.Zero);
                    if (reqSize <= 4 || reqSize > 4096) continue;

                    IntPtr detailBuf = Marshal.AllocHGlobal((int)reqSize);
                    try
                    {
                        Marshal.WriteInt32(detailBuf, 0, IntPtr.Size == 8 ? 8 : 6);
                        uint dummy = 0;
                        if (SetupDiGetDeviceInterfaceDetailW(set, ref ifData, detailBuf, reqSize, out dummy, IntPtr.Zero))
                        {
                            string path = Marshal.PtrToStringUni(new IntPtr(detailBuf.ToInt64() + 4));
                            if (!string.IsNullOrEmpty(path)) list.Add(path);
                        }
                    }
                    finally { Marshal.FreeHGlobal(detailBuf); }
                }
            }
            finally { SetupDiDestroyDeviceInfoList(set); }
            return list;
        }

        private static void ScanHidDevices()
        {
            if (_shutdown) return;
            List<string> paths = EnumerateHidPaths();
            if (paths.Count == 0) return;

            var presentSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < paths.Count; i++) presentSet.Add(paths[i].ToLowerInvariant());

            lock (_hidLock)
            {
                _ignoredHidPaths.RemoveWhere(delegate(string p) { return !presentSet.Contains(p); });
                for (int i = _hidReaders.Count - 1; i >= 0; i--)
                {
                    var r = _hidReaders[i];
                    if (r.Closed || !presentSet.Contains(r.PathLower))
                    {
                        lock (r.HandleLock)
                        {
                            if (!r.Closed && r.ReadHandle != IntPtr.Zero)
                                CancelIoEx(r.ReadHandle, IntPtr.Zero);
                            r.Closed = true;
                        }
                        _hidReaders.RemoveAt(i);
                    }
                }
            }

            for (int i = 0; i < paths.Count; i++)
            {
                if (_shutdown) break;
                string rawPath = paths[i];
                string lower = rawPath.ToLowerInvariant();

                // Skip XInput's own IG_ HID interfaces (same rule as generic.rs)
                if (lower.Contains("ig_")) continue;

                bool alreadyTracked;
                lock (_hidLock)
                {
                    alreadyTracked = _ignoredHidPaths.Contains(lower);
                    if (!alreadyTracked)
                    {
                        for (int j = 0; j < _hidReaders.Count; j++)
                        {
                            if (string.Equals(_hidReaders[j].PathLower, lower, StringComparison.OrdinalIgnoreCase))
                            { alreadyTracked = true; break; }
                        }
                    }
                }
                if (alreadyTracked) continue;

                TryOpenHidDevice(rawPath, lower);
            }
        }

        private static SonyKind ClassifySony(ushort vid, ushort pid)
        {
            if (vid != 0x054C) return SonyKind.None;
            if (pid == 0x0268) return SonyKind.DualShock3;
            if (pid == 0x05C4 || pid == 0x09CC || pid == 0x0BA0) return SonyKind.DualShock4;
            if (pid == 0x0CE6 || pid == 0x0DF2) return SonyKind.DualSense;
            return SonyKind.None;
        }

        private static void TryOpenHidDevice(string rawPath, string lower)
        {
            IntPtr query = CreateFileW(rawPath, 0u, FILE_SHARE_READ | FILE_SHARE_WRITE, IntPtr.Zero, OPEN_EXISTING, 0u, IntPtr.Zero);
            if (query == IntPtr.Zero || query == new IntPtr(-1)) return;

            ushort vid = 0, pid = 0;
            string productName = "";
            IntPtr ppd = IntPtr.Zero;
            HIDP_CAPS caps = new HIDP_CAPS();
            bool valid = false;
            SonyKind sony = SonyKind.None;

            try
            {
                var attrs = new HIDD_ATTRIBUTES();
                attrs.Size = (uint)Marshal.SizeOf(typeof(HIDD_ATTRIBUTES));
                if (!HidD_GetAttributes(query, ref attrs)) return;
                vid = attrs.VendorID;
                pid = attrs.ProductID;
                sony = ClassifySony(vid, pid);

                if (vid == 0x054C) _pnpPlayStationHint = true;

                if (!HidD_GetPreparsedData(query, out ppd) || ppd == IntPtr.Zero) return;
                if (HidP_GetCaps(ppd, out caps) != HIDP_STATUS_SUCCESS || caps.InputReportByteLength == 0)
                {
                    HidD_FreePreparsedData(ppd);
                    ppd = IntPtr.Zero;
                    return;
                }

                bool isGamepadUsage = (caps.UsagePage == USAGE_PAGE_GENERIC_DESKTOP) &&
                                      (caps.Usage == USAGE_JOYSTICK || caps.Usage == USAGE_GAMEPAD);
                if (sony == SonyKind.None && !isGamepadUsage)
                {
                    HidD_FreePreparsedData(ppd);
                    ppd = IntPtr.Zero;
                    lock (_hidLock) { _ignoredHidPaths.Add(lower); }
                    return;
                }

                byte[] nameBuf = new byte[256];
                if (HidD_GetProductString(query, nameBuf, (uint)nameBuf.Length))
                {
                    string decoded = Encoding.Unicode.GetString(nameBuf);
                    int nul = decoded.IndexOf('\0');
                    if (nul >= 0) decoded = decoded.Substring(0, nul);
                    productName = decoded.Trim();
                }
                if (sony == SonyKind.DualShock4)
                    productName = "Sony DualShock 4";
                else if (string.IsNullOrEmpty(productName))
                {
                    if (sony == SonyKind.DualShock3) productName = "Sony DualShock 3";
                    else if (sony == SonyKind.DualSense) productName = "Sony DualSense";
                    else productName = string.Format(CultureInfo.InvariantCulture, "HID Gamepad ({0:X4}:{1:X4})", vid, pid);
                }

                valid = true;
            }
            finally
            {
                CloseHandle(query);
            }

            if (!valid)
            {
                if (ppd != IntPtr.Zero) HidD_FreePreparsedData(ppd);
                return;
            }

            uint access = (sony != SonyKind.None) ? (GENERIC_READ | GENERIC_WRITE) : GENERIC_READ;
            IntPtr hRead = CreateFileW(rawPath, access, FILE_SHARE_READ | FILE_SHARE_WRITE, IntPtr.Zero, OPEN_EXISTING, FILE_FLAG_OVERLAPPED, IntPtr.Zero);
            if ((hRead == IntPtr.Zero || hRead == new IntPtr(-1)) && sony != SonyKind.None)
            {
                hRead = CreateFileW(rawPath, GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE, IntPtr.Zero, OPEN_EXISTING, FILE_FLAG_OVERLAPPED, IntPtr.Zero);
            }
            if (hRead == IntPtr.Zero || hRead == new IntPtr(-1))
            {
                if (ppd != IntPtr.Zero) HidD_FreePreparsedData(ppd);
                return;
            }

            bool bluetooth = lower.Contains("{00001124-") || caps.InputReportByteLength > 64;
            if (sony == SonyKind.DualShock4 && caps.FeatureReportByteLength > 0)
            {
                byte[] feat = new byte[caps.FeatureReportByteLength];
                feat[0] = 0x02;
                HidD_GetFeature(hRead, feat, (uint)feat.Length);
            }
            else if (sony == SonyKind.DualSense && caps.FeatureReportByteLength > 0)
            {
                byte[] feat = new byte[caps.FeatureReportByteLength];
                feat[0] = 0x05;
                HidD_GetFeature(hRead, feat, (uint)feat.Length);
            }
            else if (sony == SonyKind.DualShock3 && caps.FeatureReportByteLength >= 17)
            {
                byte[] feat = new byte[caps.FeatureReportByteLength];
                feat[0] = 0xF2;
                HidD_GetFeature(hRead, feat, (uint)feat.Length);
            }

            HidShape shape = (sony == SonyKind.None) ? ParseGenericShape(ppd, caps) : null;
            int btnCaps = (sony == SonyKind.None) ? (int)HidP_MaxUsageListLength(HidP_Input, USAGE_PAGE_BUTTON, ppd) : 0;
            int dskCaps = (sony == SonyKind.None) ? (int)HidP_MaxUsageListLength(HidP_Input, USAGE_PAGE_GENERIC_DESKTOP, ppd) : 0;

            var entry = new HidReaderEntry
            {
                PathLower = lower,
                DeviceName = productName,
                VendorId = vid,
                ProductId = pid,
                Sony = sony,
                Bluetooth = bluetooth,
                Dongle = (vid == 0x054C && pid == 0x0BA0),
                InputReportLen = caps.InputReportByteLength,
                FeatureReportLen = caps.FeatureReportByteLength,
                Shape = shape,
                PreparsedData = ppd,
                ReadHandle = hRead,
                ButtonCapCount = btnCaps,
                DesktopCapCount = dskCaps
            };

            lock (_hidLock)
            {
                if (_shutdown)
                {
                    entry.Closed = true;
                    CloseHandle(hRead);
                    if (ppd != IntPtr.Zero) HidD_FreePreparsedData(ppd);
                    return;
                }
                _hidReaders.Add(entry);
            }

            if (bluetooth)
            {
                try
                {
                    HidD_SetNumInputBuffers(hRead, 2);
                    HidD_FlushQueue(hRead);
                }
                catch { }
            }

            var th = new Thread(delegate() { HidReaderLoop(entry); });
            th.IsBackground = true;
            th.Priority = ThreadPriority.AboveNormal;
            th.Name = "GarudaHidReader";
            th.Start();
        }

        private static HidShape ParseGenericShape(IntPtr ppd, HIDP_CAPS caps)
        {
            var shape = new HidShape();
            ushort count = caps.NumberInputValueCaps;
            if (count == 0) return shape;
            var values = new HIDP_VALUE_CAPS[count];
            if (HidP_GetValueCaps(HidP_Input, values, ref count, ppd) != HIDP_STATUS_SUCCESS)
                return shape;

            for (int i = 0; i < count; i++)
            {
                var cap = values[i];
                if (cap.UsagePage != USAGE_PAGE_GENERIC_DESKTOP) continue;
                ushort first = cap.UsageMinOrUsage;
                ushort last = (cap.IsRange != 0) ? cap.UsageMaxOrReserved1 : first;
                HidRange range = HidRange.Create(cap.LogicalMin, cap.LogicalMax, cap.BitSize);
                if (range == null) continue;

                for (int u = first; u <= last; u++)
                {
                    if (u == USAGE_HAT)
                    {
                        if (shape.Hat == null) shape.Hat = range;
                    }
                    else if (u >= USAGE_X && u < USAGE_X + 6)
                    {
                        int ax = u - USAGE_X;
                        if (shape.Axes[ax] == null) shape.Axes[ax] = range;
                    }
                }
            }
            return shape;
        }

        private static void HidReaderLoop(HidReaderEntry entry)
        {
            IntPtr ioEvent = CreateEventW(IntPtr.Zero, true, false, IntPtr.Zero);
            byte[] report = new byte[Math.Max(64, entry.InputReportLen)];
            GCHandle pinned = GCHandle.Alloc(report, GCHandleType.Pinned);
            ushort[] btnUsages = entry.ButtonCapCount > 0 ? new ushort[entry.ButtonCapCount] : null;
            ushort[] dskUsages = entry.DesktopCapCount > 0 ? new ushort[entry.DesktopCapCount] : null;
            bool[] seenAxis = new bool[6];
            bool[] offAxis = new bool[6];

            try
            {
                IntPtr reportPtr = pinned.AddrOfPinnedObject();
                while (!_shutdown && !entry.Closed && ioEvent != IntPtr.Zero)
                {
                    ResetEvent(ioEvent);
                    var ov = new OVERLAPPED();
                    ov.hEvent = ioEvent;
                    uint got = 0;
                    bool immediate = ReadFile(entry.ReadHandle, reportPtr, (uint)entry.InputReportLen, out got, ref ov);
                    if (!immediate)
                    {
                        int err = Marshal.GetLastWin32Error();
                        if (err != ERROR_IO_PENDING) break;

                        uint timeout = (entry.Sony != SonyKind.None && entry.Bluetooth) ? 500u : 2000u;
                        IntPtr[] handles = new[] { _stopEvent, ioEvent };
                        uint waitRc = WaitForMultipleObjects(2, handles, false, timeout);
                        if (waitRc == WAIT_OBJECT_0 || _shutdown || entry.Closed)
                        {
                            CancelIoEx(entry.ReadHandle, IntPtr.Zero);
                            GetOverlappedResult(entry.ReadHandle, ref ov, out got, true);
                            break;
                        }
                        if (waitRc == WAIT_TIMEOUT)
                        {
                            if (entry.Sony == SonyKind.DualShock4 || entry.Sony == SonyKind.DualSense)
                            {
                                if (entry.Bluetooth && entry.FeatureReportLen > 0)
                                {
                                    byte[] feat = new byte[entry.FeatureReportLen];
                                    feat[0] = (entry.Sony == SonyKind.DualShock4) ? (byte)0x02 : (byte)0x05;
                                    if (!HidD_GetFeature(entry.ReadHandle, feat, (uint)feat.Length))
                                    {
                                        CancelIoEx(entry.ReadHandle, IntPtr.Zero);
                                        GetOverlappedResult(entry.ReadHandle, ref ov, out got, true);
                                        break;
                                    }
                                }
                            }
                            CancelIoEx(entry.ReadHandle, IntPtr.Zero);
                            GetOverlappedResult(entry.ReadHandle, ref ov, out got, true);
                            continue;
                        }
                        if (waitRc != (WAIT_OBJECT_0 + 1u) || !GetOverlappedResult(entry.ReadHandle, ref ov, out got, false))
                        {
                            lock (entry.HandleLock)
                            {
                                if (!entry.Closed && entry.ReadHandle != IntPtr.Zero)
                                    CancelIoEx(entry.ReadHandle, IntPtr.Zero);
                            }
                            GetOverlappedResult(entry.ReadHandle, ref ov, out got, true);
                            break;
                        }
                    }

                    if (got == 0) break;
                    int validLen = Math.Min((int)got, entry.InputReportLen);
                    for (int z = validLen; z < report.Length; z++) report[z] = 0;

                    if (entry.Sony != SonyKind.None)
                        ProcessSonyReport(entry, report, validLen);
                    else
                        ProcessGenericReport(entry, report, entry.InputReportLen, btnUsages, dskUsages, seenAxis, offAxis);
                }
            }
            catch { }
            finally
            {
                IntPtr handleToClose;
                lock (entry.HandleLock)
                {
                    entry.Closed = true;
                    handleToClose = entry.ReadHandle;
                    entry.ReadHandle = IntPtr.Zero;
                }
                pinned.Free();
                if (ioEvent != IntPtr.Zero) CloseHandle(ioEvent);
                if (handleToClose != IntPtr.Zero) CloseHandle(handleToClose);
                if (entry.PreparsedData != IntPtr.Zero)
                {
                    HidD_FreePreparsedData(entry.PreparsedData);
                    entry.PreparsedData = IntPtr.Zero;
                }
                lock (_hidLock) { _hidReaders.Remove(entry); }
            }
        }

        private static ushort DecodeSonyHat(int nibble)
        {
            switch (nibble & 0x0F)
            {
                case 0: return GamepadButtons.DpadUp;
                case 1: return GamepadButtons.DpadUp | GamepadButtons.DpadRight;
                case 2: return GamepadButtons.DpadRight;
                case 3: return GamepadButtons.DpadRight | GamepadButtons.DpadDown;
                case 4: return GamepadButtons.DpadDown;
                case 5: return GamepadButtons.DpadDown | GamepadButtons.DpadLeft;
                case 6: return GamepadButtons.DpadLeft;
                case 7: return GamepadButtons.DpadLeft | GamepadButtons.DpadUp;
                default: return 0;
            }
        }

        private static double NormalizeByteAxis(byte b)
        {
            double v = ((double)b - 127.5) / 127.5;
            if (v < -1.0) v = -1.0;
            if (v > 1.0) v = 1.0;
            return Math.Abs(v) < 0.08 ? 0.0 : v;
        }

        private static void ProcessSonyReport(HidReaderEntry entry, byte[] report, int len)
        {
            if (len < 10) return;
            byte rid = report[0];

            if (entry.Sony == SonyKind.DualShock3)
            {
                if (rid != 0x01 || len < 10) return;
                byte b2 = report[2];
                byte b3 = report[3];
                byte b4 = report[4];
                ushort btns = 0;
                if ((b2 & 0x01) != 0) btns |= GamepadButtons.View;
                if ((b2 & 0x02) != 0) btns |= GamepadButtons.LS;
                if ((b2 & 0x04) != 0) btns |= GamepadButtons.RS;
                if ((b2 & 0x08) != 0) btns |= GamepadButtons.Menu;
                if ((b2 & 0x10) != 0) btns |= GamepadButtons.DpadUp;
                if ((b2 & 0x20) != 0) btns |= GamepadButtons.DpadRight;
                if ((b2 & 0x40) != 0) btns |= GamepadButtons.DpadDown;
                if ((b2 & 0x80) != 0) btns |= GamepadButtons.DpadLeft;

                if ((b3 & 0x04) != 0) btns |= GamepadButtons.LB;
                if ((b3 & 0x08) != 0) btns |= GamepadButtons.RB;
                if ((b3 & 0x10) != 0) btns |= GamepadButtons.Y;
                if ((b3 & 0x20) != 0) btns |= GamepadButtons.B;
                if ((b3 & 0x40) != 0) btns |= GamepadButtons.A;
                if ((b3 & 0x80) != 0) btns |= GamepadButtons.X;
                if ((b4 & 0x01) != 0) btns |= GamepadButtons.Guide;

                double lt = (len >= 20 && report[18] > 0) ? (report[18] / 255.0) : (((b3 & 0x01) != 0) ? 1.0 : 0.0);
                double rt = (len >= 20 && report[19] > 0) ? (report[19] / 255.0) : (((b3 & 0x02) != 0) ? 1.0 : 0.0);
                double lx = NormalizeByteAxis(report[6]);
                double ly = -NormalizeByteAxis(report[7]);
                double rx = NormalizeByteAxis(report[8]);
                double ry = -NormalizeByteAxis(report[9]);

                lock (entry.DataLock)
                {
                    entry.SonyEmpty = false;
                    entry.SonyButtons = btns;
                    entry.SonyRawMask = EncodeLogicalAsRawMask(btns, lt, rt);
                    entry.SonyLt = lt; entry.SonyRt = rt;
                    entry.SonyLx = lx; entry.SonyLy = ly;
                    entry.SonyRx = rx; entry.SonyRy = ry;
                    entry.HasReport = true;
                }
                return;
            }

            if (entry.Dongle && len >= 64 && rid == 0x01 && (report[31] & 0x04) != 0)
            {
                lock (entry.DataLock)
                {
                    entry.SonyEmpty = true;
                    entry.HasReport = true;
                }
                return;
            }

            int sticks = -1, triggers = -1, buttons = -1;
            if (entry.Sony == SonyKind.DualSense)
            {
                if (rid == 0x01 && !entry.Bluetooth) { sticks = 1; triggers = 5; buttons = 8; }
                else if (rid == 0x31 && entry.Bluetooth) { sticks = 2; triggers = 6; buttons = 9; }
                else if (rid == 0x01 && entry.Bluetooth) { sticks = 1; triggers = 8; buttons = 5; }
            }
            else if (entry.Sony == SonyKind.DualShock4)
            {
                if (rid == 0x01) { sticks = 1; triggers = 8; buttons = 5; }
                else if (rid == 0x11) { sticks = 3; triggers = 10; buttons = 7; }
            }
            if (sticks < 0 || len < sticks + 4 || len < triggers + 2 || len < buttons + 3) return;

            byte bb0 = report[buttons];
            byte bb1 = report[buttons + 1];
            byte bb2 = report[buttons + 2];
            ushort btnsDs = DecodeSonyHat(bb0);
            if ((bb0 & 0x10) != 0) btnsDs |= GamepadButtons.X;
            if ((bb0 & 0x20) != 0) btnsDs |= GamepadButtons.A;
            if ((bb0 & 0x40) != 0) btnsDs |= GamepadButtons.B;
            if ((bb0 & 0x80) != 0) btnsDs |= GamepadButtons.Y;

            if ((bb1 & 0x01) != 0) btnsDs |= GamepadButtons.LB;
            if ((bb1 & 0x02) != 0) btnsDs |= GamepadButtons.RB;
            if ((bb1 & 0x10) != 0) btnsDs |= GamepadButtons.View;
            if ((bb1 & 0x20) != 0) btnsDs |= GamepadButtons.Menu;
            if ((bb1 & 0x40) != 0) btnsDs |= GamepadButtons.LS;
            if ((bb1 & 0x80) != 0) btnsDs |= GamepadButtons.RS;

            if ((bb2 & 0x01) != 0) btnsDs |= GamepadButtons.Guide;
            if ((bb2 & 0x02) != 0) btnsDs |= GamepadButtons.View;

            double dsLt = report[triggers] / 255.0;
            double dsRt = report[triggers + 1] / 255.0;
            double dsLx = NormalizeByteAxis(report[sticks]);
            double dsLy = -NormalizeByteAxis(report[sticks + 1]);
            double dsRx = NormalizeByteAxis(report[sticks + 2]);
            double dsRy = -NormalizeByteAxis(report[sticks + 3]);

            lock (entry.DataLock)
            {
                if (entry.Sony == SonyKind.DualShock4 && rid == 0x11)
                    entry.Bluetooth = true;
                entry.SonyEmpty = false;
                entry.SonyButtons = btnsDs;
                entry.SonyRawMask = EncodeLogicalAsRawMask(btnsDs, dsLt, dsRt);
                entry.SonyLt = dsLt; entry.SonyRt = dsRt;
                entry.SonyLx = dsLx; entry.SonyLy = dsLy;
                entry.SonyRx = dsRx; entry.SonyRy = dsRy;
                entry.HasReport = true;
            }
        }

        private static void ProcessGenericReport(
            HidReaderEntry entry, byte[] report, int reportLen,
            ushort[] btnUsages, ushort[] dskUsages, bool[] seenAxis, bool[] offAxis)
        {
            HidShape shape = entry.Shape;
            if (shape == null || entry.PreparsedData == IntPtr.Zero) return;

            bool triggersOnRxRy = (shape.Axes[2] != null && shape.Axes[5] != null);

            uint rawMask = 0;
            if (btnUsages != null && btnUsages.Length > 0)
            {
                uint cnt = (uint)btnUsages.Length;
                if (HidP_GetUsages(HidP_Input, USAGE_PAGE_BUTTON, 0, btnUsages, ref cnt, entry.PreparsedData, report, (uint)reportLen) == HIDP_STATUS_SUCCESS)
                {
                    for (uint i = 0; i < cnt; i++)
                    {
                        ushort u = btnUsages[i];
                        if (u >= 1 && u <= 32) rawMask |= (1u << (u - 1));
                    }
                }
            }

            bool dStart = false, dSelect = false;
            ushort dDpad = 0;
            if (dskUsages != null && dskUsages.Length > 0)
            {
                uint cnt = (uint)dskUsages.Length;
                if (HidP_GetUsages(HidP_Input, USAGE_PAGE_GENERIC_DESKTOP, 0, dskUsages, ref cnt, entry.PreparsedData, report, (uint)reportLen) == HIDP_STATUS_SUCCESS)
                {
                    for (uint i = 0; i < cnt; i++)
                    {
                        ushort u = dskUsages[i];
                        if (u == USAGE_START) dStart = true;
                        else if (u == USAGE_SELECT) dSelect = true;
                        else if (u == 0x90) dDpad |= GamepadButtons.DpadUp;
                        else if (u == 0x91) dDpad |= GamepadButtons.DpadDown;
                        else if (u == 0x92) dDpad |= GamepadButtons.DpadRight;
                        else if (u == 0x93) dDpad |= GamepadButtons.DpadLeft;
                    }
                }
            }

            long[] axVals = new long[6];
            bool[] axOk = new bool[6];
            for (int i = 0; i < 6; i++)
            {
                HidRange r = shape.Axes[i];
                if (r == null) continue;
                uint uv;
                if (HidP_GetUsageValue(HidP_Input, USAGE_PAGE_GENERIC_DESKTOP, 0, (ushort)(USAGE_X + i), out uv, entry.PreparsedData, report, (uint)reportLen) == HIDP_STATUS_SUCCESS)
                {
                    long val = r.Decode(uv);
                    if (!seenAxis[i])
                    {
                        seenAxis[i] = true;
                        bool shouldCentre = !(triggersOnRxRy && (i == 3 || i == 4));
                        if (shouldCentre && Math.Abs(r.Stick(val)) > 0.5)
                            offAxis[i] = true;
                    }
                    if (!offAxis[i])
                    {
                        axVals[i] = val;
                        axOk[i] = true;
                    }
                }
            }

            bool hatOk = false;
            long hatVal = 0;
            if (shape.Hat != null)
            {
                uint hv;
                if (HidP_GetUsageValue(HidP_Input, USAGE_PAGE_GENERIC_DESKTOP, 0, USAGE_HAT, out hv, entry.PreparsedData, report, (uint)reportLen) == HIDP_STATUS_SUCCESS)
                {
                    hatVal = shape.Hat.Decode(hv);
                    hatOk = true;
                }
            }

            lock (entry.DataLock)
            {
                for (int i = 0; i < 6; i++)
                {
                    if (axOk[i])
                    {
                        entry.AxisVals[i] = axVals[i];
                        entry.AxisValid[i] = true;
                    }
                }
                if (hatOk)
                {
                    entry.HatVal = hatVal;
                    entry.HatValid = true;
                }
                entry.RawButtonsMask = rawMask;
                entry.DesktopStart = dStart;
                entry.DesktopSelect = dSelect;
                entry.DesktopDpad = dDpad;
                entry.HasReport = true;
            }
        }

        private static ushort DecodeGenericHat(HidRange range, long value)
        {
            if (range == null || value < range.Min || value > range.Max) return 0;
            long step = value - range.Min;
            long eighths = ((range.Max - range.Min + 1) == 4) ? (step * 2) : step;
            switch ((int)eighths)
            {
                case 0: return GamepadButtons.DpadUp;
                case 1: return GamepadButtons.DpadUp | GamepadButtons.DpadRight;
                case 2: return GamepadButtons.DpadRight;
                case 3: return GamepadButtons.DpadRight | GamepadButtons.DpadDown;
                case 4: return GamepadButtons.DpadDown;
                case 5: return GamepadButtons.DpadDown | GamepadButtons.DpadLeft;
                case 6: return GamepadButtons.DpadLeft;
                case 7: return GamepadButtons.DpadLeft | GamepadButtons.DpadUp;
                default: return 0;
            }
        }

        private static GamepadSnapshot PollActiveHid(GamepadLayoutConfig layout, bool dualShock4Only = false)
        {
            List<HidReaderEntry> readers;
            lock (_hidLock)
            {
                if (_hidReaders.Count == 0) return null;
                readers = new List<HidReaderEntry>(_hidReaders);
            }

            for (int i = 0; i < readers.Count; i++)
            {
                HidReaderEntry e = readers[i];
                if (e.Closed || !e.HasReport || (dualShock4Only && e.Sony != SonyKind.DualShock4)) continue;

                if (e.Sony != SonyKind.None)
                {
                    lock (e.DataLock)
                    {
                        if (e.SonyEmpty) continue;
                        return new GamepadSnapshot
                        {
                            Connected = true,
                            Backend = e.Bluetooth ? "HID (BT)" : "HID (USB)",
                            Slot = i,
                            DeviceName = e.DeviceName,
                            VendorId = e.VendorId,
                            ProductId = e.ProductId,
                            DetectedStyle = ClassifyDeviceStyle(e.VendorId, e.ProductId, e.DeviceName, true),
                            Buttons = e.SonyButtons,
                            RawButtonsMask = e.SonyRawMask,
                            LeftTrigger = e.SonyLt,
                            RightTrigger = e.SonyRt,
                            LeftX = e.SonyLx,
                            LeftY = e.SonyLy,
                            RightX = e.SonyRx,
                            RightY = e.SonyRy
                        };
                    }
                }
                else
                {
                    HidShape shape = e.Shape;
                    if (shape == null) continue;

                    uint rawMask;
                    bool dStart, dSelect, hatOk;
                    ushort dDpad;
                    long hatVal;
                    bool[] axOk = new bool[6];
                    long[] axVals = new long[6];

                    lock (e.DataLock)
                    {
                        rawMask = e.RawButtonsMask;
                        dStart = e.DesktopStart;
                        dSelect = e.DesktopSelect;
                        dDpad = e.DesktopDpad;
                        hatOk = e.HatValid;
                        hatVal = e.HatVal;
                        Array.Copy(e.AxisValid, axOk, 6);
                        Array.Copy(e.AxisVals, axVals, 6);
                    }

                    ushort btns = hatOk ? DecodeGenericHat(shape.Hat, hatVal) : (ushort)0;
                    btns |= dDpad;
                    if (dStart) btns |= GamepadButtons.Menu;
                    if (dSelect) btns |= GamepadButtons.View;

                    int[] map = ResolvePadMap(layout, e.VendorId);
                    double ltBtn = 0.0, rtBtn = 0.0;
                    for (int s = 0; s < 16 && s < map.Length; s++)
                    {
                        int num1 = map[s];
                        if (num1 <= 0 || num1 > 32) continue;
                        bool down = (rawMask & (1u << (num1 - 1))) != 0;
                        if (!down) continue;
                        if (s == 6) ltBtn = 1.0;
                        else if (s == 7) rtBtn = 1.0;
                        else btns |= GamepadButtons.MaskForLogical(GamepadButtons.PadSlotOrder[s]);
                    }
                    // Button 13 acts as Guide/PS-Home when not explicitly assigned in PadButtons
                    if ((rawMask & (1u << 12)) != 0)
                    {
                        bool usedInMap = false;
                        for (int s = 0; s < 16 && s < map.Length; s++)
                            if (map[s] == 13) { usedInMap = true; break; }
                        if (!usedInMap) btns |= GamepadButtons.Guide;
                    }

                    double lx = (axOk[0] && shape.Axes[0] != null) ? shape.Axes[0].Stick(axVals[0]) : 0.0;
                    double ly = (axOk[1] && shape.Axes[1] != null) ? -shape.Axes[1].Stick(axVals[1]) : 0.0;
                    double rx = 0.0, ry = 0.0, ltAx = 0.0, rtAx = 0.0;
                    if (shape.Axes[2] != null && shape.Axes[5] != null)
                    {
                        rx = axOk[2] ? shape.Axes[2].Stick(axVals[2]) : 0.0;
                        ry = axOk[5] ? -shape.Axes[5].Stick(axVals[5]) : 0.0;
                        ltAx = (axOk[3] && shape.Axes[3] != null) ? shape.Axes[3].Trigger(axVals[3]) : 0.0;
                        rtAx = (axOk[4] && shape.Axes[4] != null) ? shape.Axes[4].Trigger(axVals[4]) : 0.0;
                    }
                    else
                    {
                        rx = (axOk[3] && shape.Axes[3] != null) ? shape.Axes[3].Stick(axVals[3]) : 0.0;
                        ry = (axOk[4] && shape.Axes[4] != null) ? -shape.Axes[4].Stick(axVals[4]) : 0.0;
                        double z = (axOk[2] && shape.Axes[2] != null) ? shape.Axes[2].Stick(axVals[2]) : 0.0;
                        ltAx = Math.Max(0.0, z);
                        rtAx = Math.Max(0.0, -z);
                    }

                    return new GamepadSnapshot
                    {
                        Connected = true,
                        Backend = "Generic HID",
                        Slot = i,
                        DeviceName = e.DeviceName,
                        VendorId = e.VendorId,
                        ProductId = e.ProductId,
                        DetectedStyle = ClassifyDeviceStyle(e.VendorId, e.ProductId, e.DeviceName, _pnpPlayStationHint),
                        Buttons = btns,
                        RawButtonsMask = rawMask,
                        LeftTrigger = Math.Max(ltBtn, ltAx),
                        RightTrigger = Math.Max(rtBtn, rtAx),
                        LeftX = lx,
                        LeftY = ly,
                        RightX = rx,
                        RightY = ry
                    };
                }
            }
            return null;
        }

        private static int[] ResolvePadMap(GamepadLayoutConfig layout, ushort vendorId)
        {
            if (layout != null && layout.UseCustomPadButtons && layout.PadButtons != null && layout.PadButtons.Length >= 12)
                return layout.PadButtons;
            // Match crates/garuda-hle/src/modules/gameinput/generic.rs Layout::for_pad
            if (vendorId == 0x046D) // Logitech DirectInput
                return new int[16] { 2, 3, 1, 4, 5, 6, 7, 8, 9, 10, 11, 12, 0, 0, 0, 0 };
            if (vendorId == 0x057E) // Nintendo Switch Pro
                return new int[16] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 0, 0, 0, 0 };
            return new int[16] { 3, 2, 4, 1, 5, 6, 7, 8, 9, 10, 11, 12, 0, 0, 0, 0 };
        }

        private static uint EncodeLogicalAsRawMask(ushort btns, double lt, double rt)
        {
            uint r = 0;
            if ((btns & GamepadButtons.A) != 0) r |= (1u << 0);
            if ((btns & GamepadButtons.B) != 0) r |= (1u << 1);
            if ((btns & GamepadButtons.X) != 0) r |= (1u << 2);
            if ((btns & GamepadButtons.Y) != 0) r |= (1u << 3);
            if ((btns & GamepadButtons.LB) != 0) r |= (1u << 4);
            if ((btns & GamepadButtons.RB) != 0) r |= (1u << 5);
            if (lt > 0.12) r |= (1u << 6);
            if (rt > 0.12) r |= (1u << 7);
            if ((btns & GamepadButtons.View) != 0) r |= (1u << 8);
            if ((btns & GamepadButtons.Menu) != 0) r |= (1u << 9);
            if ((btns & GamepadButtons.LS) != 0) r |= (1u << 10);
            if ((btns & GamepadButtons.RS) != 0) r |= (1u << 11);
            if ((btns & GamepadButtons.DpadUp) != 0) r |= (1u << 12);
            if ((btns & GamepadButtons.DpadDown) != 0) r |= (1u << 13);
            if ((btns & GamepadButtons.DpadLeft) != 0) r |= (1u << 14);
            if ((btns & GamepadButtons.DpadRight) != 0) r |= (1u << 15);
            if ((btns & GamepadButtons.Guide) != 0) r |= (1u << 16);
            return r;
        }

        private static uint EncodeXInputAsRawMask(XInputBridge.Gamepad gp)
        {
            return EncodeLogicalAsRawMask(gp.Buttons, gp.LeftTrigger / 255.0, gp.RightTrigger / 255.0);
        }

        private static double NormalizeShortAxis(short raw)
        {
            double v = raw / 32767.0;
            if (v < -1.0) v = -1.0;
            if (v > 1.0) v = 1.0;
            if (Math.Abs(v) < 0.08) return 0.0;
            return v;
        }

        private static double NormalizeUintAxis(uint raw, uint min, uint max)
        {
            if (max <= min) { min = 0; max = 65535; }
            double mid = (min + (double)max) * 0.5;
            double half = (max - (double)min) * 0.5;
            if (half <= 0.0) return 0.0;
            double v = (raw - mid) / half;
            if (v < -1.0) v = -1.0;
            if (v > 1.0) v = 1.0;
            if (Math.Abs(v) < 0.10) return 0.0;
            return v;
        }
    }
}
