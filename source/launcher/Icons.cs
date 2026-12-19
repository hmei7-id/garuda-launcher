using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;

namespace GarudaLauncher
{
    /// <summary>
    /// The launcher's icons: Segoe Fluent Icons (Windows 11), Segoe MDL2 Assets as the fallback (Windows 10).
    /// The UI's strings keep a plain symbol as the icon's mark ("▶  Main", "📂  Buka folder"); this class draws each
    /// known mark as the matching icon-font glyph, so every icon has one look, one size and one baseline, and follows
    /// the text colour (hover included). Emoji and dingbats drawn by WPF from the text font came out monochrome, in
    /// mixed sizes, some as boxes.
    /// </summary>
    public static class UiIcons
    {
        public static readonly FontFamily Font = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");

        // Icon-font code points (identical in Segoe Fluent Icons and Segoe MDL2 Assets).
        public const string Home = "\uE80F";
        public const string Play = "\uE768";
        public const string Stop = "\uE71A";
        public const string Settings = "\uE713";
        public const string Puzzle = "\uEA86";
        public const string Package = "\uE7B8";
        public const string CommandPrompt = "\uE756";
        public const string Diagnostic = "\uE9D9";
        public const string Repair = "\uE90F";
        public const string Color = "\uE790";
        public const string Game = "\uE7FC";
        public const string Keyboard = "\uE765";
        public const string FolderOpen = "\uE838";
        public const string Save = "\uE74E";
        public const string Speed = "\uEC4A";
        public const string Shield = "\uEA18";
        public const string Lightning = "\uE945";
        public const string Gift = "\uF133";
        public const string Pc = "\uE7F4";
        public const string Copy = "\uE8C8";
        public const string Refresh = "\uE72C";
        public const string Undo = "\uE7A7";
        public const string Volume = "\uE767";
        public const string Warning = "\uE7BA";
        public const string Info = "\uE946";
        public const string Check = "\uE73E";
        public const string Cancel = "\uE711";
        public const string Download = "\uE896";
        public const string TouchPointer = "\uE7C9";
        public const string RadioOn = "\uECCB";
        public const string RadioOff = "\uECCA";
        public const string Processing = "\uE9F5";
        public const string Delete = "\uE74D";
        public const string Import = "\uE8B5";
        public const string Switch = "\uE8AB";
        public const string Edit = "\uE70F";
        public const string Search = "\uE721";
        public const string OpenFile = "\uE8E5";
        public const string ChromeMinimize = "\uE921";
        public const string ChromeMaximize = "\uE922";
        public const string ChromeRestore = "\uE923";
        public const string ChromeClose = "\uE8BB";

        /// <summary>Mark in the UI strings -> icon. Longest marks first (">_" and the surrogate-pair emoji).</summary>
        static readonly KeyValuePair<string, string>[] Marks = new[]
        {
            new KeyValuePair<string, string>("\U0001F3AE", Game),        // 🎮
            new KeyValuePair<string, string>("\U0001F4C2", FolderOpen),  // 📂
            new KeyValuePair<string, string>("\U0001F4E6", Package),     // 📦
            new KeyValuePair<string, string>("\U0001F4BE", Save),        // 💾
            new KeyValuePair<string, string>("\U0001F4CB", Copy),        // 📋
            new KeyValuePair<string, string>("\U0001F50A", Volume),      // 🔊
            new KeyValuePair<string, string>("\U0001F9E9", Puzzle),      // 🧩
            new KeyValuePair<string, string>("\U0001F6E0", Repair),      // 🛠
            new KeyValuePair<string, string>("\U0001F3A8", Color),       // 🎨
            new KeyValuePair<string, string>("\U0001F5D1", Delete),      // 🗑
            new KeyValuePair<string, string>("\U0001F4E5", Import),      // 📥
            new KeyValuePair<string, string>("\U0001F50D", Search),      // 🔍
            new KeyValuePair<string, string>("\U0001F5A5", CommandPrompt), // 🖥
            new KeyValuePair<string, string>("\U0001F4C4", OpenFile),    // 📄
            new KeyValuePair<string, string>("\U0001F527", Repair),      // 🔧
            new KeyValuePair<string, string>("\U0001F6E1", Shield),      // 🛡
            new KeyValuePair<string, string>("\U0001F381", Gift),        // 🎁
            new KeyValuePair<string, string>("\U0001F4BB", Pc),          // 💻
            new KeyValuePair<string, string>("\u26A1", Lightning),       // ⚡
            new KeyValuePair<string, string>("\u21C4", Switch),          // ⇄
            new KeyValuePair<string, string>("\u270F", Edit),            // ✏
            new KeyValuePair<string, string>("\u25B6", Play),            // ▶
            new KeyValuePair<string, string>("\u25A0", Stop),            // ■
            new KeyValuePair<string, string>("\u25C8", Processing),      // ◈ (prepare shaders)
            new KeyValuePair<string, string>("\u2699", Settings),        // ⚙
            new KeyValuePair<string, string>("\u2328", Keyboard),        // ⌨
            new KeyValuePair<string, string>("\u21BB", Refresh),         // ↻
            new KeyValuePair<string, string>("\u21BA", Undo),            // ↺
            new KeyValuePair<string, string>("\u26A0", Warning),         // ⚠
            new KeyValuePair<string, string>("\u2139", Info),            // ℹ
            new KeyValuePair<string, string>("\u2713", Check),           // ✓
            new KeyValuePair<string, string>("\u2715", Cancel),          // ✕
            new KeyValuePair<string, string>("\u2B07", Download),        // ⬇
            new KeyValuePair<string, string>("\u270B", TouchPointer),    // ✋
            new KeyValuePair<string, string>("\u25CF", RadioOn),         // ●
            new KeyValuePair<string, string>("\u25CB", RadioOff),        // ○
        };

        // ---- controller button badges ----------------------------------------------------------------------------
        /// <summary>The glyph style in use ("playstation", "xbox", "nintendo"); set by the window.</summary>
        public static string PadStyle = "xbox";

        static readonly HashSet<string> PadWords = new HashSet<string>(new[]
        {
            "A", "B", "X", "Y", "O", "\u2715", "\u00D7", "\u25CB", "\u25A1", "\u25B3", "\u0394",
            "LB", "RB", "LT", "RT", "LS", "RS", "L1", "R1", "L2", "R2", "L3", "R3", "L", "R", "ZL", "ZR",
            "View", "Menu", "Guide", "Share", "Opt", "PS", "Home", "+", "\u2212", "Start", "Select", "Back"
        }, StringComparer.Ordinal);

        /// <summary>"[Y]", "[L1/R1]", "[LT/RT]": the inside of a bracket that names controller buttons, else null.</summary>
        static string[] PadTokens(string s, int open, out int close)
        {
            close = -1;
            int end = s.IndexOf(']', open + 1);
            if (end < 0 || end - open > 16) return null;
            string inner = s.Substring(open + 1, end - open - 1);
            if (inner.Length == 0) return null;
            string[] parts = inner.Split('/');
            foreach (string p in parts) if (!PadWords.Contains(p.Trim())) return null;
            close = end;
            return parts;
        }

        static SolidColorBrush Hex(string h) { return (SolidColorBrush)new BrushConverter().ConvertFromString(h); }

        /// <summary>One controller button drawn like the pad's own: PlayStation shapes in their colours, Xbox letters
        /// in theirs, shoulder/stick/system buttons as a small pill.</summary>
        public static FrameworkElement PadBadge(string token, double fontSize)
        {
            string t = (token ?? "").Trim();
            double h = Math.Max(14, Math.Round(fontSize * 1.42));
            var bg = Hex("#FF151A24");
            var edge = Hex("#66FFFFFF");
            bool ps = PadStyle == "playstation";
            string shape = null, color = null;
            if (t == "\u2715" || t == "\u00D7" || (ps && t == "X")) { shape = "cross"; color = "#FF7CB7F0"; }
            else if (t == "\u25CB" || (ps && t == "O")) { shape = "circle"; color = "#FFFF6B6B"; }
            else if (t == "\u25A1") { shape = "square"; color = "#FFF0A3D6"; }
            else if (t == "\u25B3" || t == "\u0394") { shape = "triangle"; color = "#FF3EE0B4"; }

            if (shape != null)
            {
                var g = new Grid { Width = h, Height = h };
                g.Children.Add(new Ellipse { Fill = bg, Stroke = edge, StrokeThickness = 1 });
                double a = h * 0.46, th = Math.Max(1.4, h * 0.11);
                Shape sh;
                var stroke = Hex(color);
                if (shape == "cross")
                    sh = new Path { Data = Geometry.Parse("M0,0 L1,1 M1,0 L0,1"), Stretch = Stretch.Fill, Width = a * 0.86, Height = a * 0.86 };
                else if (shape == "circle")
                    sh = new Ellipse { Width = a, Height = a };
                else if (shape == "square")
                    sh = new Rectangle { Width = a * 0.86, Height = a * 0.86 };
                else
                    sh = new Path { Data = Geometry.Parse("M0.5,0 L1,0.87 L0,0.87 Z"), Stretch = Stretch.Fill, Width = a, Height = a * 0.87, Margin = new Thickness(0, 0, 0, h * 0.06) };
                sh.Stroke = stroke; sh.StrokeThickness = th; sh.StrokeLineJoin = PenLineJoin.Round;
                sh.StrokeStartLineCap = PenLineCap.Round; sh.StrokeEndLineCap = PenLineCap.Round;
                sh.HorizontalAlignment = HorizontalAlignment.Center; sh.VerticalAlignment = VerticalAlignment.Center;
                g.Children.Add(sh);
                return g;
            }

            bool face = t == "A" || t == "B" || t == "X" || t == "Y";
            if (face)
            {
                string c = "#FFE5E7EB";
                if (PadStyle == "xbox")
                    c = t == "A" ? "#FF6CC24A" : t == "B" ? "#FFF0565B" : t == "X" ? "#FF4C8DF6" : "#FFF5C518";
                var g = new Grid { Width = h, Height = h };
                g.Children.Add(new Ellipse { Fill = bg, Stroke = edge, StrokeThickness = 1 });
                g.Children.Add(new TextBlock
                {
                    Text = t, Foreground = Hex(c), FontWeight = FontWeights.Bold, FontSize = h * 0.62,
                    FontFamily = new FontFamily("Segoe UI"),
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, h * 0.04)
                });
                return g;
            }

            return new Border
            {
                Height = h, MinWidth = h, CornerRadius = new CornerRadius(h * 0.32), Background = bg, BorderBrush = edge,
                BorderThickness = new Thickness(1), Padding = new Thickness(h * 0.26, 0, h * 0.26, 0),
                Child = new TextBlock
                {
                    Text = t, Foreground = Hex("#FFF3F4F6"), FontWeight = FontWeights.SemiBold, FontSize = h * 0.52,
                    FontFamily = new FontFamily("Segoe UI"),
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
                }
            };
        }

        static Inline PadInline(string token, double fontSize)
        {
            var b = PadBadge(token, fontSize);
            b.Margin = new Thickness(1, 0, 1, 0);
            return new InlineUIContainer(b) { BaselineAlignment = BaselineAlignment.Center };
        }

        static string IconAt(string s, int i, out int markLen)
        {
            foreach (var kv in Marks)
            {
                if (string.CompareOrdinal(s, i, kv.Key, 0, kv.Key.Length) == 0)
                {
                    markLen = kv.Key.Length;
                    // U+FE0F (emoji presentation selector) after a mark is part of it.
                    if (i + markLen < s.Length && s[i + markLen] == '\uFE0F') markLen++;
                    return kv.Value;
                }
            }
            markLen = 0;
            return null;
        }

        /// <summary>True when the text holds a mark this class draws as an icon.</summary>
        public static bool HasMark(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            int depth = 0;
            for (int i = 0; i < s.Length; i++)
            {
                int pc;
                if (s[i] == '[' && PadTokens(s, i, out pc) != null) return true;
                if (s[i] == '[') { depth++; continue; }
                if (s[i] == ']') { if (depth > 0) depth--; continue; }
                int n;
                if (depth == 0 && IconAt(s, i, out n) != null) return true;
            }
            return false;
        }

        /// <summary>An icon-font run: the text's size (inherited), centred on the text's middle like Windows 11's
        /// own buttons.</summary>
        public static Run IconRun(string icon)
        {
            return new Run(icon)
            {
                FontFamily = Font,
                FontWeight = FontWeights.Normal,
                FontStyle = FontStyles.Normal,
                BaselineAlignment = BaselineAlignment.Center
            };
        }

        /// <summary>Replaces the TextBlock's text with runs: every mark becomes an icon, the rest stays text.
        /// Returns the same TextBlock (for use inside object initialisers).</summary>
        public static TextBlock Apply(TextBlock tb)
        {
            if (tb == null) return null;
            SetText(tb, tb.Text);
            return tb;
        }

        /// <summary>tb.Text = s, with the marks in s drawn as icons.</summary>
        public static void SetText(TextBlock tb, string s)
        {
            if (tb == null) return;
            if (!HasMark(s)) { tb.Text = s ?? ""; return; }
            tb.Inlines.Clear();
            var sb = new StringBuilder();
            int i = 0, depth = 0;
            while (i < s.Length)
            {
                // A pad button name in brackets ("[✕]  Main", "[L1/R1] Tab") is drawn as the pad's own button.
                int pclose = -1;
                string[] pad = s[i] == '[' ? PadTokens(s, i, out pclose) : null;
                if (pad != null)
                {
                    if (sb.Length > 0) { tb.Inlines.Add(new Run(sb.ToString())); sb.Length = 0; }
                    for (int k = 0; k < pad.Length; k++)
                    {
                        if (k > 0) tb.Inlines.Add(new Run("/") { Foreground = tb.Foreground });
                        tb.Inlines.Add(PadInline(pad[k], tb.FontSize));
                    }
                    i = pclose + 1;
                    continue;
                }
                if (s[i] == '[') depth++;
                else if (s[i] == ']' && depth > 0) depth--;
                int n = 0;
                string icon = depth == 0 ? IconAt(s, i, out n) : null;
                if (icon == null) { sb.Append(s[i]); i++; continue; }
                if (sb.Length > 0) { tb.Inlines.Add(new Run(sb.ToString())); sb.Length = 0; }
                tb.Inlines.Add(IconRun(icon));
                i += n;
                // The strings put two spaces after a mark (room for the emoji's width); the icon needs one gap.
                int sp = 0;
                while (i + sp < s.Length && s[i + sp] == ' ') sp++;
                if (sp > 0) { sb.Append(sp >= 2 ? "  " : " "); i += sp; }
            }
            if (sb.Length > 0) tb.Inlines.Add(new Run(sb.ToString()));
        }

        /// <summary>Button content for a label: a TextBlock with icons when the label has a mark, else the string.</summary>
        public static object Content(string s)
        {
            if (!HasMark(s)) return s;
            var tb = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            SetText(tb, s);
            return tb;
        }

        /// <summary>Draws every mark left in a built page as an icon: TextBlocks whose text still holds a mark (one run,
        /// so text already split into icon runs is left alone) and buttons/labels whose content is a string with a mark.
        /// Combo box items stay strings (their selection compares the text).</summary>
        public static void ApplyTree(DependencyObject root)
        {
            if (root == null) return;
            var tb = root as TextBlock;
            if (tb != null)
            {
                if (tb.Inlines.Count <= 1 && HasMark(tb.Text)) SetText(tb, tb.Text);
                return;
            }
            if (root is ComboBox || root is ComboBoxItem) return;
            var cc = root as ContentControl;
            if (cc != null)
            {
                var s = cc.Content as string;
                if (s != null && HasMark(s)) cc.Content = Content(s);
            }
            foreach (object child in LogicalTreeHelper.GetChildren(root))
            {
                var d = child as DependencyObject;
                if (d != null) ApplyTree(d);
            }
        }

        /// <summary>A standalone icon (nav rows, caption buttons).</summary>
        public static TextBlock Glyph(string icon, double size)
        {
            return new TextBlock
            {
                Text = icon, FontFamily = Font, FontSize = size,
                VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center
            };
        }
    }
}
