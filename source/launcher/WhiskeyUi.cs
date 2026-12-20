using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

// Launcher UI ported from Whiskey v0.7.0 (thelucyyferr/whiskey, Tauri launcher): its "Aged Barrel" / "Parchment"
// palettes, splash with hardware scan, Play dashboard (stat tiles, quick launch segments, memory & session guards,
// background RAM trim) and Appearance page.

namespace GarudaLauncher
{
    /// <summary>Launcher colour palettes. "barrel" = Whiskey's dark "Aged Barrel" (warm charcoal + amber, default),
    /// "parchment" = Whiskey's light theme, "classic" = GARUDA's original navy + neon. Every colour the UI takes from
    /// Theme passes through Map, so the original hex values stay the one source; the brand marks (logo frame,
    /// publisher badge) use Theme.Raw* and never change.</summary>
    internal static class ThemePalette
    {
        public static string Current = "garuda";
        public static readonly string[] All = { "garuda", "barrel", "classic", "parchment" };

        public static string Normalize(string p)
        {
            p = (p ?? "").Trim().ToLowerInvariant();
            return (p == "classic" || p == "parchment" || p == "barrel") ? p : "garuda";
        }

        public static bool IsClassic { get { return Current == "classic"; } }
        public static bool IsLight { get { return Current == "parchment"; } }
        /// <summary>"garuda" = Merah Garuda: smoked charcoal, crimson accent, gold secondary, light liquid-glass cards.</summary>
        public static bool IsGlass { get { return Current == "garuda"; } }

        public static Color Map(Color c) { return MapAs(c, Current); }

        public static Color MapAs(Color c, string palette)
        {
            if (palette == "classic") return c;
            bool light = palette == "parchment";
            double h, s, l;
            ToHsl(c, out h, out s, out l);
            if (s < 0.03 && (l > 0.97 || l < 0.03)) return c;                 // pure white / black: text on accents, shadows
            bool neutral = (s < 0.62 && h >= 195 && h <= 245) || s < 0.06;    // GARUDA navy / slate greys
            if (palette == "garuda")
            {
                if (neutral)
                {
                    if (l < 0.5) return FromHsl(c.A, 352, Math.Min(s * 0.32, 0.13), l * 0.88);
                    return FromHsl(c.A, 350, Math.Min(s * 0.30, 0.08), l);
                }
                if ((h >= 185 && h < 250) || (h >= 325 && h < 357))           // cyan / blue / pink accents -> Garuda crimson
                    return FromHsl(c.A, 352, 0.76, Clamp(l * 0.88, 0.24, 0.80));
                if (h >= 250 && h < 325)                                       // purple -> Garuda gold
                    return FromHsl(c.A, 44, 0.72, Clamp(l * 0.92, 0.30, 0.80));
                return c;
            }
            if (neutral)
            {
                if (!light)
                {
                    double nl = l < 0.5 ? l * 0.86 : l;
                    double ns = l < 0.5 ? Math.Min(s * 0.30, 0.10) : Math.Min(s * 0.45, 0.12);
                    return FromHsl(c.A, 34, ns, nl);
                }
                double pl = l < 0.4 ? 0.975 - (l - 0.05) * 0.85 : Math.Max(0.09, 1.0 - l);
                double ps = pl > 0.7 ? 0.26 : Math.Min(s * 0.5, 0.12);
                return FromHsl(c.A, 38, ps, pl);
            }
            bool sky = h >= 185 && h < 215;      // GARUDA cyan
            bool blue = h >= 215 && h < 250;     // blue buttons
            bool rose = h >= 325 && h < 357;     // GARUDA pink
            bool violet = h >= 250 && h < 325;   // GARUDA purple
            if (sky || blue || rose)
            {
                if (!light) return FromHsl(c.A, 30, 0.64, Clamp(l * 0.82, 0.22, 0.80));
                return FromHsl(c.A, 28, 0.78, c.A < 0x80 ? Clamp(l * 0.82, 0.20, 0.70) : Math.Min(l * 0.62, 0.42));
            }
            if (violet)
            {
                if (!light) return FromHsl(c.A, 18, 0.50, Clamp(l * 0.85, 0.22, 0.80));
                return FromHsl(c.A, 18, 0.60, c.A < 0x80 ? Clamp(l * 0.85, 0.20, 0.70) : Math.Min(l * 0.60, 0.42));
            }
            if (light && l > 0.62 && c.A >= 0x80) return FromHsl(c.A, h, s, 0.36);   // pale status text stays readable on parchment
            return c;
        }

        public static string Hex(Color c)
        {
            return string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}{3:X2}", c.A, c.R, c.G, c.B);
        }

        public static double Luma(Color c)
        {
            return (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255.0;
        }

        private static double Clamp(double v, double lo, double hi) { return v < lo ? lo : (v > hi ? hi : v); }

        private static void ToHsl(Color c, out double h, out double s, out double l)
        {
            double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
            l = (max + min) / 2.0;
            if (max - min < 1e-9) { h = 0; s = 0; return; }
            double d = max - min;
            s = l > 0.5 ? d / (2.0 - max - min) : d / (max + min);
            if (max == r) h = ((g - b) / d + (g < b ? 6 : 0)) * 60.0;
            else if (max == g) h = ((b - r) / d + 2) * 60.0;
            else h = ((r - g) / d + 4) * 60.0;
        }

        private static Color FromHsl(byte a, double h, double s, double l)
        {
            l = Clamp(l, 0, 1); s = Clamp(s, 0, 1);
            double q = l < 0.5 ? l * (1 + s) : l + s - l * s;
            double p = 2 * l - q;
            double hk = h / 360.0;
            return Color.FromArgb(a, Ch(p, q, hk + 1.0 / 3), Ch(p, q, hk), Ch(p, q, hk - 1.0 / 3));
        }

        private static byte Ch(double p, double q, double t)
        {
            if (t < 0) t += 1;
            if (t > 1) t -= 1;
            double v;
            if (t < 1.0 / 6) v = p + (q - p) * 6 * t;
            else if (t < 0.5) v = q;
            else if (t < 2.0 / 3) v = p + (q - p) * (2.0 / 3 - t) * 6;
            else v = p;
            return (byte)Math.Round(Clamp(v, 0, 1) * 255);
        }
    }

    /// <summary>Whiskey-style start splash ("Welcome to ...", logo, progress, hardware scan text, click to skip). It runs on
    /// its own UI thread so it animates while the main window probes the system on the main thread.</summary>
    internal static class GarudaSplash
    {
        private static Dispatcher _disp;
        private static Window _win;
        private static TextBlock _status;
        private static readonly ManualResetEvent _shown = new ManualResetEvent(false);

        public static void Show(string lang)
        {
            var t = new Thread(delegate()
            {
                try
                {
                    _disp = Dispatcher.CurrentDispatcher;
                    _win = Build(lang);
                    _win.Closed += delegate { try { _disp.BeginInvokeShutdown(DispatcherPriority.Background); } catch { } };
                    _win.Show();
                }
                catch { _win = null; }
                _shown.Set();
                if (_win != null) { try { Dispatcher.Run(); } catch { } }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.IsBackground = true;
            t.Start();
            _shown.WaitOne(2000);
        }

        public static void SetStatus(string text)
        {
            Dispatcher d = _disp;
            if (d == null || _win == null) return;
            try { d.BeginInvoke(new Action(delegate { if (_status != null) _status.Text = text; })); } catch { }
        }

        public static void Close()
        {
            Dispatcher d = _disp;
            if (d == null || _win == null) return;
            try { d.BeginInvoke(new Action(delegate { try { if (_win != null) _win.Close(); } catch { } })); } catch { }
        }

        private static Window Build(string lang)
        {
            var w = new Window
            {
                Width = 460, Height = 310, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterScreen, ShowInTaskbar = false,
                Background = Theme.BgFrame, FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI, Arial"),
                Title = "Garuda Launcher", Cursor = Cursors.Hand
            };
            var frame = new Border { BorderBrush = Theme.BorderCard, BorderThickness = new Thickness(1) };
            var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };

            string logoPath = Path.Combine(Paths.AssetsDir, "garuda-launcher-logo.png");
            if (File.Exists(logoPath))
            {
                try
                {
                    sp.Children.Add(new Border
                    {
                        Width = 74, Height = 74, CornerRadius = new CornerRadius(14), ClipToBounds = true,
                        BorderBrush = Theme.BrandStripe(), BorderThickness = new Thickness(2),
                        HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 14),
                        Background = new ImageBrush(Theme.LoadLauncherBitmap(logoPath)) { Stretch = Stretch.UniformToFill }
                    });
                }
                catch { }
            }
            sp.Children.Add(new TextBlock
            {
                Text = Strings.Get(lang, "splash_welcome"), Foreground = Theme.TextSec, FontSize = 13,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            var brand = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 16) };
            brand.Children.Add(new TextBlock
            {
                Text = "GARUDA", Foreground = Theme.TextPri, FontSize = 30, FontWeight = FontWeights.Black,
                FontStyle = FontStyles.Italic, FontStretch = FontStretches.Expanded, VerticalAlignment = VerticalAlignment.Center
            });
            brand.Children.Add(new Border
            {
                Background = Theme.BrandGrad(), CornerRadius = new CornerRadius(4), Padding = new Thickness(6, 1, 7, 1),
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 4, 0, 0),
                Child = new TextBlock { Text = Program.Publisher, Foreground = Brushes.White, FontSize = 10.5, FontWeight = FontWeights.ExtraBold }
            });
            sp.Children.Add(brand);

            // Indeterminate bar: a short accent block sliding across the track
            var track = new Grid { Width = 300, Height = 4, ClipToBounds = true, Background = Theme.BgRaise, HorizontalAlignment = HorizontalAlignment.Center };
            var slide = new TranslateTransform(-110, 0);
            track.Children.Add(new Border
            {
                Width = 110, HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(2),
                Background = Theme.PlayGrad(), RenderTransform = slide
            });
            slide.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-110, 300, new Duration(TimeSpan.FromMilliseconds(1100)))
            {
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            });
            sp.Children.Add(track);

            _status = new TextBlock
            {
                Text = Strings.Get(lang, "splash_gpu"), Foreground = Theme.TextSec, FontSize = 11.5,
                HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 0)
            };
            sp.Children.Add(_status);
            sp.Children.Add(new TextBlock
            {
                Text = Strings.Get(lang, "splash_skip"), Foreground = Theme.TextMuted, FontSize = 10.2,
                HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 18, 0, 0)
            });
            frame.Child = sp;
            w.Content = frame;
            w.MouseLeftButtonDown += delegate { try { w.Close(); } catch { } };
            return w;
        }
    }

    public sealed partial class MainWindow
    {
        // ---------- Play dashboard telemetry (Whiskey stat tiles) ----------

        private sealed class DashTelemetry
        {
            public string Gpu = "";
            public string Driver = "";
            public long VramMb = 0;
            public bool CacheKnown = false;
            public bool CacheManifest = false;
            public long CacheRecipes = 0;
            public long CacheBytes = 0;
            public string CacheDrive = "";
            public double CacheDriveFreeGb = -1;
        }

        private sealed class DashUi
        {
            public TextBlock GpuVal, GpuSub, RamVal, RamSub, PfVal, PfSub, CacheVal, CacheSub;
            public Border RamFill;
            public Grid RamTrack;
        }

        private DashTelemetry _dash;
        private DashUi _dashUi;
        private bool _dashBusy;

        private static readonly string[] TrimTargets = { "NVIDIA Overlay", "WidgetBoard", "Widgets", "wallpaper64", "wallpaper32" };

        private DashTelemetry ProbeDashTelemetry()
        {
            var d = new DashTelemetry();
            // GPU name, driver and memory from the display class key (the adapter with the most memory); local UI only.
            try
            {
                using (var cls = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}"))
                {
                    long best = -1;
                    if (cls != null)
                    {
                        foreach (string sub in cls.GetSubKeyNames())
                        {
                            if (sub.Length != 4) continue;
                            try
                            {
                                using (var k = cls.OpenSubKey(sub))
                                {
                                    if (k == null) continue;
                                    string desc = k.GetValue("DriverDesc") as string;
                                    if (string.IsNullOrEmpty(desc)) continue;
                                    object mo = k.GetValue("HardwareInformation.qwMemorySize");
                                    long mem = 0;
                                    if (mo is long) mem = (long)mo;
                                    else if (mo is byte[] && ((byte[])mo).Length >= 8) mem = BitConverter.ToInt64((byte[])mo, 0);
                                    if (mem <= best) continue;
                                    best = mem;
                                    d.Gpu = desc.Replace("NVIDIA GeForce ", "GeForce ").Replace("AMD Radeon ", "Radeon ").Trim();
                                    d.Driver = FriendlyDriver(k.GetValue("DriverVersion") as string, desc);
                                    d.VramMb = mem >> 20;
                                }
                            }
                            catch { }
                        }
                    }
                }
            }
            catch { }
            if (string.IsNullOrEmpty(d.Driver) || d.VramMb <= 0)
            {
                try
                {
                    VramSnapshot v = DiagnosticsProbe.QueryLiveVram();
                    if (v != null)
                    {
                        if (d.VramMb <= 0) d.VramMb = v.DedicatedTotalMb;
                        if (string.IsNullOrEmpty(d.Driver)) d.Driver = FriendlyDriver(v.DriverVersionText, d.Gpu);
                    }
                }
                catch { }
            }
            // Shader cache: the engine's pipeline files only (never a walk of the cache tree)
            try
            {
                string cache = CoreServices.GetCacheDir(_cfg);
                string pipes = Path.Combine(cache ?? "", "pipelines");
                d.CacheKnown = !string.IsNullOrEmpty(cache);
                string[] files = { "created-pipelines.bin", "created-shaders.bin", "precompile-manifest.json" };
                for (int i = 0; i < files.Length; i++)
                {
                    var fi = new FileInfo(Path.Combine(pipes, files[i]));
                    if (fi.Exists) { d.CacheManifest = true; d.CacheBytes += fi.Length; }
                }
                string drawn = Path.Combine(pipes, "drawn-pipelines.txt");
                if (File.Exists(drawn))
                {
                    long n = 0;
                    foreach (string line in File.ReadLines(drawn)) if (line.Trim().Length > 0) n++;
                    d.CacheRecipes = n;
                }
                string root = Path.GetPathRoot(cache ?? "");
                if (!string.IsNullOrEmpty(root))
                {
                    var di = new DriveInfo(root);
                    if (di.IsReady)
                    {
                        d.CacheDrive = root.TrimEnd('\\');
                        d.CacheDriveFreeGb = di.AvailableFreeSpace / 1073741824.0;
                    }
                }
            }
            catch { }
            return d;
        }

        /// <summary>NVIDIA's UMD version 32.0.15.9144 is driver 591.44 (last five digits); others keep the raw text.</summary>
        private static string FriendlyDriver(string umd, string gpuText)
        {
            if (string.IsNullOrEmpty(umd)) return "";
            bool nv = (gpuText ?? "").IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0
                || (gpuText ?? "").IndexOf("GeForce", StringComparison.OrdinalIgnoreCase) >= 0;
            string[] p = umd.Split('.');
            if (nv && p.Length == 4 && p[3].Length > 0)
            {
                string digits = p[2] + p[3].PadLeft(4, '0');
                if (digits.Length >= 5)
                {
                    string last = digits.Substring(digits.Length - 5);
                    return last.Substring(0, 3).TrimStart('0') + "." + last.Substring(3);
                }
            }
            return umd;
        }

        private void RefreshDashTelemetry(bool force)
        {
            if (!string.IsNullOrEmpty(_shotDir))
            {
                if (_dash == null || force) _dash = ProbeDashTelemetry();
                return;
            }
            if (_dashBusy || (_dash != null && !force)) return;
            _dashBusy = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                DashTelemetry d = null;
                try { d = ProbeDashTelemetry(); } catch { }
                try
                {
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        _dashBusy = false;
                        if (d != null) _dash = d;
                        ApplyDashTelemetry();
                    }));
                }
                catch { _dashBusy = false; }
            });
        }

        private void ApplyDashTelemetry()
        {
            DashUi ui = _dashUi;
            if (ui == null) return;
            MemoryHealthInfo mem = null;
            try { mem = DiagnosticsProbe.QueryMemoryHealth(); } catch { }
            if (mem != null && mem.TotalPhysMb > 0)
            {
                double used = (mem.TotalPhysMb - mem.AvailPhysMb) / 1024.0, total = mem.TotalPhysMb / 1024.0;
                ui.RamVal.Text = string.Format(CultureInfo.InvariantCulture, "{0:0.0} / {1:0.0} GB", used, total);
                double frac = Math.Max(0, Math.Min(1, used / total));
                ui.RamSub.Text = TF("dash_ram_sub", (int)Math.Round(frac * 100), (mem.AvailPhysMb / 1024.0).ToString("0.0", CultureInfo.InvariantCulture));
                ui.RamFill.Background = frac > 0.88 ? Theme.AccentRed : (frac > 0.75 ? Theme.AccentAmber : (Brush)Theme.PlayGrad());
                ui.RamFill.Tag = frac;
                SizeRamFill(ui);
                long pfMb = mem.TotalCommitMb - mem.TotalPhysMb;
                ui.PfVal.Text = pfMb < 256 ? T("dash_pf_off") : string.Format(CultureInfo.InvariantCulture, "~{0:0.#} GB", pfMb / 1024.0);
                ui.PfSub.Text = TF("dash_pf_sub",
                    ((mem.TotalCommitMb - mem.AvailCommitMb) / 1024.0).ToString("0.0", CultureInfo.InvariantCulture),
                    (mem.TotalCommitMb / 1024.0).ToString("0.0", CultureInfo.InvariantCulture));
                ui.PfVal.Foreground = pfMb < 4096 ? Theme.AccentAmber : Theme.TextPri;
            }
            DashTelemetry d = _dash;
            if (d == null)
            {
                ui.GpuVal.Text = "…";
                ui.GpuSub.Text = T("dash_scanning");
                ui.CacheVal.Text = "…";
                ui.CacheSub.Text = T("dash_scanning");
                return;
            }
            ui.GpuVal.Text = string.IsNullOrEmpty(d.Gpu) ? "—" : d.Gpu;
            var gsub = new List<string>();
            if (!string.IsNullOrEmpty(d.Driver)) gsub.Add("Driver " + d.Driver);
            if (d.VramMb > 0) gsub.Add(string.Format(CultureInfo.InvariantCulture, "{0:0} GB VRAM", d.VramMb / 1024.0));
            ui.GpuSub.Text = gsub.Count > 0 ? string.Join("  ·  ", gsub.ToArray()) : "—";
            if (!d.CacheKnown) { ui.CacheVal.Text = "—"; ui.CacheSub.Text = "—"; }
            else
            {
                ui.CacheVal.Text = d.CacheManifest
                    ? (d.CacheRecipes > 0 ? TF("dash_cache_ready_n", d.CacheRecipes.ToString("N0", CultureInfo.GetCultureInfo(_cfg.Language == "en" ? "en-US" : "id-ID"))) : T("dash_cache_ready"))
                    : T("dash_cache_none");
                ui.CacheVal.Foreground = d.CacheManifest ? Theme.TextPri : Theme.AccentAmber;
                string disk = d.CacheDriveFreeGb >= 0
                    ? TF("dash_disk_free", d.CacheDrive, d.CacheDriveFreeGb.ToString("0.0", CultureInfo.InvariantCulture))
                    : "—";
                ui.CacheSub.Text = d.CacheBytes > 0
                    ? string.Format(CultureInfo.InvariantCulture, "{0:0} MB  ·  {1}", d.CacheBytes / 1048576.0, disk)
                    : disk;
                if (d.CacheDriveFreeGb >= 0 && d.CacheDriveFreeGb < 10) ui.CacheSub.Foreground = Theme.AccentAmber;
            }
        }

        private static void SizeRamFill(DashUi ui)
        {
            if (ui == null || ui.RamFill == null || ui.RamTrack == null || !(ui.RamFill.Tag is double)) return;
            double w = ui.RamTrack.ActualWidth;
            if (w <= 0) return;
            ui.RamFill.Width = Math.Max(4, w * (double)ui.RamFill.Tag);
        }

        private Border MakeStatTile(string label, out TextBlock val, out TextBlock sub)
        {
            var sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = label.ToUpperInvariant(), Foreground = ThemePalette.IsGlass ? Theme.TextSec : Theme.TextMuted, FontSize = 10.2, FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 6)
            });
            val = new TextBlock
            {
                Text = "…", Foreground = Theme.TextPri, FontSize = 16.5, FontWeight = FontWeights.Bold,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            TextOptions.SetTextFormattingMode(val, TextFormattingMode.Ideal);
            sp.Children.Add(val);
            sub = new TextBlock
            {
                Text = "", Foreground = Theme.TextSec, FontSize = 11, Margin = new Thickness(0, 4, 0, 0),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            sp.Children.Add(sub);
            var b = MakeCard(sp, 14, 0);
            b.Margin = new Thickness(0, 0, 10, 0);
            return b;
        }

        /// <summary>Four stat tiles (GPU + driver, system memory with a fill bar, pagefile + commit, shader cache + disk)
        /// plus Whiskey's pagefile warning. The cache tile reads the pipeline manifest only, never walks the cache.</summary>
        private UIElement BuildDashTelemetryRow()
        {
            var outer = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
            var grid = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, -10, 0) };
            var ui = new DashUi();

            TextBlock v, s;
            grid.Children.Add(MakeStatTile(T("dash_gpu"), out v, out s)); ui.GpuVal = v; ui.GpuSub = s;

            Border ramTile = MakeStatTile(T("dash_ram"), out v, out s); ui.RamVal = v; ui.RamSub = s;
            var ramStack = (StackPanel)ramTile.Child;
            ui.RamTrack = new Grid { Height = 5, Margin = new Thickness(0, 7, 0, 0), Background = Theme.BgRaise, ClipToBounds = true };
            ui.RamFill = new Border { HorizontalAlignment = HorizontalAlignment.Left, Width = 4, CornerRadius = new CornerRadius(2), Background = Theme.PlayGrad() };
            ui.RamTrack.Children.Add(ui.RamFill);
            ui.RamTrack.SizeChanged += delegate { SizeRamFill(ui); };
            ramStack.Children.Insert(2, ui.RamTrack);
            grid.Children.Add(ramTile);

            grid.Children.Add(MakeStatTile(T("dash_pf"), out v, out s)); ui.PfVal = v; ui.PfSub = s;
            grid.Children.Add(MakeStatTile(T("dash_cache"), out v, out s)); ui.CacheVal = v; ui.CacheSub = s;
            outer.Children.Add(grid);

            _dashUi = ui;
            RefreshDashTelemetry(false);
            ApplyDashTelemetry();

            MemoryHealthInfo mem = null;
            try { mem = DiagnosticsProbe.QueryMemoryHealth(); } catch { }
            if (mem != null && mem.TotalPhysMb > 0 && (mem.TotalCommitMb - mem.TotalPhysMb) < 4096)
            {
                var alert = new Grid();
                alert.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                alert.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var at = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
                at.Children.Add(new TextBlock { Text = T("dash_pf_alert"), Foreground = Theme.AccentAmber, FontSize = 13, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
                at.Children.Add(new TextBlock { Text = T("dash_pf_alert_h"), Foreground = Theme.TextSec, FontSize = 11.2, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) });
                alert.Children.Add(at);
                Action openPf = delegate
                {
                    try { Process.Start(new ProcessStartInfo("SystemPropertiesPerformance.exe") { UseShellExecute = true }); }
                    catch (Exception ex) { SetStatus(ex.Message, Theme.AccentRed); }
                };
                var bPf = MakeGhostBtn("⚙  " + T("dash_pf_open"), 32, openPf);
                Grid.SetColumn(bPf, 1);
                alert.Children.Add(bPf);
                RegisterNavButton("home:pf_open", bPf, openPf);
                var ab = MakeCard(alert, 14, 0);
                ab.BorderBrush = Theme.AccentAmber;
                ab.Margin = new Thickness(0, 12, 0, 0);
                outer.Children.Add(ab);
            }
            return outer;
        }

        // ---------- Segmented buttons (Whiskey seg-group) ----------

        private FrameworkElement MakeSegmented(string navKey, ComboOpt[] opts, string current, Action<string> onPick)
        {
            var bar = new Border
            {
                Background = Theme.BgInput, BorderBrush = Theme.BorderCard, BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8), Padding = new Thickness(3), HorizontalAlignment = HorizontalAlignment.Left
            };
            var wp = new WrapPanel();
            for (int i = 0; i < opts.Length; i++)
            {
                string val = opts[i].Value;
                bool sel = string.Equals(val, current, StringComparison.OrdinalIgnoreCase);
                var b = new Button
                {
                    Content = opts[i].Label, Height = 28, Padding = new Thickness(12, 0, 12, 0),
                    Margin = new Thickness(i == 0 ? 0 : 3, 0, 0, 0), FontSize = 12,
                    FontWeight = sel ? FontWeights.SemiBold : FontWeights.Medium,
                    Foreground = sel ? Brushes.White : Theme.TextSec,
                    Background = sel ? (Brush)Theme.PlayGrad() : Brushes.Transparent,
                    BorderThickness = new Thickness(0), Cursor = Cursors.Hand,
                    HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center
                };
                b.Template = BuildFlatBtnTemplate(sel ? "#FFFB7185" : "#FF1E293B", 6);
                Action act = delegate { if (!string.Equals(val, current, StringComparison.OrdinalIgnoreCase)) onPick(val); };
                b.Click += delegate { act(); };
                RegisterNavButton(navKey + ":" + val, b, act);
                wp.Children.Add(b);
            }
            bar.Child = wp;
            return bar;
        }

        private UIElement MakeSegRow(string label, string hint, FrameworkElement seg)
        {
            var sp = new StackPanel { Margin = new Thickness(0, 6, 0, 8) };
            sp.Children.Add(new TextBlock { Text = label, Foreground = Theme.TextPri, FontSize = 12.5, FontWeight = FontWeights.Medium });
            if (!string.IsNullOrEmpty(hint))
                sp.Children.Add(new TextBlock { Text = hint, Foreground = Theme.TextSec, FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 6) });
            else
                seg.Margin = new Thickness(0, 6, 0, 0);
            sp.Children.Add(seg);
            return sp;
        }

        /// <summary>Whiskey's two-card row: Quick Launch Options (segmented) | Memory &amp; Session Guards.</summary>
        private UIElement BuildQuickLaunchAndGuards()
        {
            var grid = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Quick launch
            var ql = new StackPanel();
            ql.Children.Add(CardTitle(T("ql_hdr")));
            ql.Children.Add(MakeSegRow(T("lbl_console_prof"), null, MakeSegmented("home:seg_console", new[]
            {
                new ComboOpt("series-s", "Series S"),
                new ComboOpt("series-x", "Series X")
            }, _cfg.Console, delegate(string v)
            {
                _cfg.SetConsole(v);
                UpdateInputShellChrome();
                SwitchTab("home");
            })));
            ql.Children.Add(MakeSegRow(T("lbl_quick_fps"), null, MakeSegmented("home:seg_fps", new[]
            {
                new ComboOpt("20", "20"),
                new ComboOpt("30", "30"),
                new ComboOpt("40", "40"),
                new ComboOpt("60", "60"),
                new ComboOpt("120", "120"),
                new ComboOpt("1000", T("ql_uncap"))
            }, _cfg.FpsCap, delegate(string v)
            {
                _cfg.FpsCap = v;
                SwitchTab("home");
            })));
            ql.Children.Add(MakeSegRow(T("ql_after"), null, MakeSegmented("home:seg_after", new[]
            {
                new ComboOpt("min", T("ql_after_min")),
                new ComboOpt("keep", T("ql_after_keep"))
            }, _cfg.AutoMinimizeOnPlay ? "min" : "keep", delegate(string v)
            {
                _cfg.AutoMinimizeOnPlay = v == "min";
                AutoSaveConfig();
                SwitchTab("home");
            })));
            var qlCard = MakeCard(ql, 16, 0);
            grid.Children.Add(qlCard);

            // Guards
            var gd = new StackPanel();
            gd.Children.Add(CardTitle(T("guard_hdr")));
            var chkSync = MakeToggle(_cfg.SyncAfterGuard, delegate(bool b) { _cfg.SyncAfterGuard = b; AutoSaveConfig(); SetStatus(T("guard_saved"), Theme.AccentCyan); });
            RegisterNavCheck("home:guard_sync", chkSync);
            gd.Children.Add(MakeSettingRow(T("guard_sync"), T("guard_sync_h"), chkSync));
            var chkFence = MakeToggle(_cfg.FgFenceCap, delegate(bool b) { _cfg.FgFenceCap = b; AutoSaveConfig(); SetStatus(T("guard_saved"), Theme.AccentCyan); });
            RegisterNavCheck("home:guard_fence", chkFence);
            gd.Children.Add(MakeSettingRow(T("guard_fence"), T("guard_fence_h"), chkFence));
            var chkDi = MakeToggle(_cfg.SdlDirectInput, delegate(bool b) { _cfg.SdlDirectInput = b; AutoSaveConfig(); SetStatus(T("guard_saved"), Theme.AccentCyan); });
            RegisterNavCheck("home:guard_dinput", chkDi);
            gd.Children.Add(MakeSettingRow(T("guard_dinput"), T("guard_dinput_h"), chkDi));

            var act = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
            Action trimAct = delegate { TrimBackgroundRam(); };
            var bTrim = MakeGhostBtn("🗑  " + T("guard_trim"), 32, trimAct);
            bTrim.Margin = new Thickness(0, 0, 8, 0);
            act.Children.Add(bTrim);
            RegisterNavButton("home:guard_trim", bTrim, trimAct);
            Action refAct = delegate { RefreshDashTelemetry(true); ApplyDashTelemetry(); SetStatus(T("guard_refreshed"), Theme.AccentCyan); };
            var bRef = MakeGhostBtn("↻  " + T("guard_refresh"), 32, refAct);
            act.Children.Add(bRef);
            RegisterNavButton("home:guard_refresh", bRef, refAct);
            gd.Children.Add(act);
            var gdCard = MakeCard(gd, 16, 0);
            Grid.SetColumn(gdCard, 2);
            grid.Children.Add(gdCard);
            return grid;
        }

        /// <summary>Whiskey's "Trim Background RAM": closes optional background apps (NVIDIA overlay, Windows widgets,
        /// Wallpaper Engine) after the user confirms the list it found.</summary>
        private void TrimBackgroundRam()
        {
            var found = new List<Process>();
            var names = new List<string>();
            long totalMb = 0;
            for (int i = 0; i < TrimTargets.Length; i++)
            {
                Process[] ps;
                try { ps = Process.GetProcessesByName(TrimTargets[i]); } catch { continue; }
                if (ps == null || ps.Length == 0) continue;
                long mb = 0;
                for (int j = 0; j < ps.Length; j++)
                {
                    try { mb += ps[j].WorkingSet64 >> 20; } catch { }
                    found.Add(ps[j]);
                }
                totalMb += mb;
                names.Add(TrimTargets[i] + " (" + mb.ToString(CultureInfo.InvariantCulture) + " MB)");
            }
            if (found.Count == 0)
            {
                SetStatus(T("trim_none"), Theme.AccentGreen);
                return;
            }
            var r = MessageBox.Show(this, TF("trim_confirm", "  • " + string.Join("\n  • ", names.ToArray()), totalMb),
                "Garuda Launcher", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (r != MessageBoxResult.Yes) return;
            int closed = 0;
            for (int i = 0; i < found.Count; i++)
            {
                try { if (!found[i].HasExited) { found[i].Kill(); closed++; } } catch { }
            }
            string msg = TF("trim_done", totalMb, string.Join(", ", names.ToArray()));
            AppendConsoleLog("sys", "Trim background RAM: closed " + closed + " process(es): " + string.Join(", ", names.ToArray()));
            SetStatus(msg, Theme.AccentGreen);
            RefreshDashTelemetry(true);
        }

        // ---------- Appearance page (Whiskey "Appearance") ----------

        private static readonly string[,] OverlayThemes = new string[,]
        {
            { "", "ovl_garuda" },
            { "ember", "ovl_ember" },
            { "whiskey", "ovl_whiskey" },
            { "obsidian", "ovl_obsidian" },
            { "zinc", "ovl_zinc" },
            { "ink", "ovl_ink" },
            { "paper", "ovl_paper" },
            { "chalk", "ovl_chalk" }
        };

        private UIElement BuildAppearancePage()
        {
            var wrap = new StackPanel();
            wrap.Children.Add(PageTitle(T("look_title")));
            wrap.Children.Add(PageSub(T("look_sub")));

            var pc = new StackPanel();
            pc.Children.Add(CardTitle(T("pal_hdr")));
            var tiles = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, -10, 0) };
            string chosen = ThemePalette.Normalize(_cfg.LauncherPalette);
            for (int i = 0; i < ThemePalette.All.Length; i++)
            {
                string name = ThemePalette.All[i];
                bool sel = name == chosen;
                bool live = name == ThemePalette.Current;
                var tsp = new StackPanel();
                var chips = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
                string[] sw = { "#FF0B111E", "#E6151E30", "#FF283854", "#FFF1F5F9", "#FF38BDF8", "#FFF43F5E" };
                for (int k = 0; k < sw.Length; k++)
                {
                    var col = ThemePalette.MapAs(Theme.RawC(sw[k]), name);
                    col.A = 0xFF;
                    var chip = new SolidColorBrush(col);
                    chip.Freeze();
                    chips.Children.Add(new Border
                    {
                        Width = 26, Height = 26, CornerRadius = new CornerRadius(6), Background = chip,
                        // An outline that shows on any card (a dark chip on the chosen card's red glass vanished).
                        BorderBrush = new SolidColorBrush(ThemePalette.Luma(col) > 0.55 ? Color.FromArgb(0x59, 0, 0, 0) : Color.FromArgb(0x59, 0xFF, 0xFF, 0xFF)),
                        BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 5, 0)
                    });
                }
                tsp.Children.Add(chips);
                tsp.Children.Add(new TextBlock { Text = T("pal_" + name), Foreground = Theme.TextPri, FontSize = 13.5, FontWeight = FontWeights.SemiBold });
                tsp.Children.Add(new TextBlock { Text = T("pal_" + name + "_h"), Foreground = Theme.TextSec, FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) });
                if (sel || live)
                {
                    var pill = MakePill(live ? T("pal_live") : T("pal_next"), live ? Theme.AccentGreen : Theme.AccentAmber, live ? "#2222C55E" : "#22F59E0B");
                    pill.HorizontalAlignment = HorizontalAlignment.Left;
                    pill.Margin = new Thickness(0, 8, 0, 0);
                    tsp.Children.Add(pill);
                }
                var tile = MakeCard(tsp, 14, 0);
                tile.Margin = new Thickness(0, 0, 10, 0);
                tile.Cursor = Cursors.Hand;
                tile.BorderThickness = new Thickness(sel ? 2 : 1);
                tile.BorderBrush = sel ? (Brush)Theme.AccentCyan : Theme.BorderCard;
                string pick = name;
                Action pickAct = delegate
                {
                    if (ThemePalette.Normalize(_cfg.LauncherPalette) == pick) return;
                    _cfg.LauncherPalette = pick;
                    AutoSaveConfig();
                    SwitchTab("appearance");
                    SetStatus(pick == ThemePalette.Current ? T("pal_saved_live") : T("pal_saved"), Theme.AccentCyan);
                };
                tile.MouseLeftButtonUp += delegate { pickAct(); };
                RegisterNav("look:pal_" + name, tile, pickAct);
                tiles.Children.Add(tile);
            }
            pc.Children.Add(tiles);

            var rr = new Grid { Margin = new Thickness(0, 14, 0, 0) };
            rr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            rr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            rr.Children.Add(new TextBlock
            {
                Text = chosen == ThemePalette.Current ? T("pal_hint") : T("pal_restart_hint"),
                Foreground = chosen == ThemePalette.Current ? Theme.TextSec : Theme.AccentAmber,
                FontSize = 11.5, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0)
            });
            Action restartAct = delegate { RestartLauncher(); };
            var bRestart = MakeAccentBtn("↻  " + T("pal_restart"), Theme.PlayGrad(), "#FFFB7185", 34, restartAct);
            bRestart.IsEnabled = chosen != ThemePalette.Current;
            Grid.SetColumn(bRestart, 1);
            rr.Children.Add(bRestart);
            if (bRestart.IsEnabled) RegisterNavButton("look:restart", bRestart, restartAct);
            pc.Children.Add(rr);
            wrap.Children.Add(MakeCard(pc));

            var oc = new StackPanel();
            oc.Children.Add(CardTitle(T("look_more_hdr")));
            var opts = new ComboOpt[OverlayThemes.GetLength(0)];
            for (int i = 0; i < opts.Length; i++) opts[i] = new ComboOpt(OverlayThemes[i, 0], T(OverlayThemes[i, 1]));
            var cbOvl = MakeCombo(260, opts, _cfg.OverlayTheme ?? "", delegate(string v)
            {
                _cfg.OverlayTheme = v;
                AutoSaveConfig();
                SetStatus(T("ovl_saved"), Theme.AccentCyan);
            });
            RegisterNavCombo("look:overlay", cbOvl);
            oc.Children.Add(MakeSettingRow(T("ovl_lbl"), T("ovl_h"), cbOvl));
            var chkSplash = MakeToggle(_cfg.LauncherSplash, delegate(bool b) { _cfg.LauncherSplash = b; AutoSaveConfig(); SetStatus(T("msg_saved"), Theme.AccentCyan); });
            RegisterNavCheck("look:splash", chkSplash);
            oc.Children.Add(MakeSettingRow(T("splash_lbl"), T("splash_h"), chkSplash));
            wrap.Children.Add(MakeCard(oc));

            var cc = new StackPanel();
            cc.Children.Add(CardTitle(T("look_brand_hdr")));
            cc.Children.Add(new TextBlock { Text = T("look_brand_h"), Foreground = Theme.TextSec, FontSize = 11.5, TextWrapping = TextWrapping.Wrap });
            wrap.Children.Add(MakeCard(cc, 16, 0));
            return wrap;
        }

        private void RestartLauncher()
        {
            if (_updateState == "installing")
            {
                SetStatus(T("upd_installing"), Theme.AccentCyan);
                return;
            }
            if (IsProcessRunning())
            {
                SetStatus(T("pal_restart_busy"), Theme.AccentAmber);
                return;
            }
            try
            {
                string exe = Process.GetCurrentProcess().MainModule.FileName;
                Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory });
            }
            catch (Exception ex)
            {
                SetStatus(ex.Message, Theme.AccentRed);
                return;
            }
            Close();
        }

        private string EngineEyebrow()
        {
            string engineVersion = "";
            try
            {
                if (!string.IsNullOrEmpty(_cfg.RunnerPath) && File.Exists(_cfg.RunnerPath))
                {
                    var vi = FileVersionInfo.GetVersionInfo(_cfg.RunnerPath);
                    engineVersion = (vi.ProductVersion ?? "").Trim();
                    if (engineVersion.Length == 0 || engineVersion == "0.0.0.0")
                        engineVersion = (vi.FileVersion ?? "").Trim();
                }
            }
            catch { }
            string launcher = "Launcher v" + Updater.Version;
            if (engineVersion.Length == 0 || engineVersion == "0.0.0.0")
                return launcher + "  ·  " + Program.Publisher;
            return launcher + "  ·  Engine " + engineVersion + "  ·  " + Program.Publisher;
        }

        private void OpenLogsFolder()
        {
            try
            {
                Directory.CreateDirectory(Paths.LogsDir);
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + Paths.LogsDir + "\"") { UseShellExecute = true });
            }
            catch (Exception ex) { SetStatus(ex.Message, Theme.AccentRed); }
        }
    }
}
