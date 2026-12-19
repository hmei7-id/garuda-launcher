// Auto Setting page: the PC as detected, the anti-stutter checks with their fixes, and the recommended settings for
// this hardware. Logic in AutoTune.cs. The automatic fix at launcher start runs from StartAutoTune().
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GarudaLauncher
{
    public sealed partial class MainWindow
    {
        private bool _autoTuneBusy;

        private SolidColorBrush TuneBrush(TuneStatus s)
        {
            return s == TuneStatus.Ok ? Theme.AccentGreen : s == TuneStatus.Info ? Theme.AccentCyan : s == TuneStatus.Warn ? Theme.AccentAmber : Theme.AccentRed;
        }

        private string TuneBg(TuneStatus s)
        {
            return s == TuneStatus.Ok ? "#1E22C55E" : s == TuneStatus.Info ? "#1A38BDF8" : s == TuneStatus.Warn ? "#22F59E0B" : "#28EF4444";
        }

        private string TuneWord(TuneStatus s)
        {
            return T(s == TuneStatus.Ok ? "at_st_ok" : s == TuneStatus.Info ? "at_st_info" : s == TuneStatus.Warn ? "at_st_warn" : "at_st_fail");
        }

        /// <summary>Runs a fix (or the scan) off the UI thread, then rebuilds the page.</summary>
        private void AutoTuneJob(string busyText, Func<string> job)
        {
            if (_autoTuneBusy) return;
            _autoTuneBusy = true;
            SetStatus(busyText, Theme.AccentAmber);
            var t = new Thread(delegate()
            {
                string msg;
                try { msg = job(); } catch (Exception ex) { msg = TF("sv_failed", ex.Message); }
                try { AutoTune.Run(_cfg); } catch { }
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    _autoTuneBusy = false;
                    if (!string.IsNullOrEmpty(msg)) { SetStatus(msg, Theme.AccentGreen); AppendConsoleLog("sys", "[Auto Setting] " + msg); }
                    if (_activeTab == "autotune") SwitchTab("autotune");
                }));
            });
            t.IsBackground = true;
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
        }

        private UIElement BuildAutoTunePage()
        {
            var wrap = new StackPanel();
            wrap.Children.Add(PageTitle(T("nav_autotune")));
            wrap.Children.Add(PageSub(T("at_sub")));

            TuneReport rep = AutoTune.Last;
            if (rep == null)
            {
                try { rep = AutoTune.Run(_cfg); } catch { rep = new TuneReport { Facts = new HardwareFacts() }; }
            }
            HardwareFacts f = rep.Facts ?? new HardwareFacts();

            // toolbar
            var bar = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
            Action actScan = delegate { AutoTuneJob(T("at_scanning"), delegate { return T("at_scan_done"); }); };
            Action actFixAll = delegate
            {
                var todo = rep.Checks.Where(c => c.FixLabel != null && c.Status >= TuneStatus.Warn).ToList();
                if (todo.Count == 0) { SetStatus(T("at_nothing_to_fix"), Theme.AccentGreen); return; }
                if (IsProcessRunning()) { SetStatus(T("sv_busy"), Theme.AccentRed); return; }
                AutoTuneJob(T("at_fixing"), delegate { return TF("at_fixed", AutoTune.Fix(_cfg, todo, f, true)); });
            };
            Action actApply = delegate
            {
                if (MessageBox.Show(this, T("at_apply_confirm"), "Garuda Launcher", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                AutoTune.ApplyRecommended(_cfg, f);
                CoreServices.SaveConfig(_cfg, _padLayout);
                SetStatus(T("at_applied"), Theme.AccentGreen);
                AppendConsoleLog("sys", "[Auto Setting] " + T("at_applied"));
                AutoTune.Run(_cfg);
                SwitchTab("autotune");
            };
            var bScan = MakeGhostBtn("↻  " + T("at_btn_scan"), 32, actScan);
            var bFix = MakeAccentBtn("🔧  " + TF("at_btn_fix_all", rep.Problems), Theme.PlayGrad(), "#FFFB7185", 32, actFixAll);
            var bApply = MakeAccentBtn("✓  " + T("at_btn_apply"), Theme.BlueGrad(), "#FF38BDF8", 32, actApply);
            Button[] tb = { bFix, bApply, bScan };
            Action[] ta = { actFixAll, actApply, actScan };
            string[] tk = { "fixall", "apply", "scan" };
            for (int i = 0; i < tb.Length; i++)
            {
                tb[i].Margin = new Thickness(0, 0, 8, 8);
                bar.Children.Add(tb[i]);
                RegisterNavButton("autotune:" + tk[i], tb[i], ta[i]);
            }
            wrap.Children.Add(bar);

            // hardware
            var hw = new StackPanel();
            hw.Children.Add(CardTitle("💻  " + T("at_hw_hdr")));
            Action<string, string> hwRow = delegate(string k, string v)
            {
                var g = new Grid { Margin = new Thickness(0, 2, 0, 2) };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.Children.Add(new TextBlock { Text = k, Foreground = Theme.TextSec, FontSize = 12 });
                var tv = new TextBlock { Text = v, Foreground = Theme.TextPri, FontSize = 12, TextWrapping = TextWrapping.Wrap };
                Grid.SetColumn(tv, 1); g.Children.Add(tv);
                hw.Children.Add(g);
            };
            hwRow(T("at_hw_cpu"), string.Format(CultureInfo.InvariantCulture, "{0}  ·  {1} core / {2} thread  ·  {3}", f.CpuName, f.CpuCores, f.CpuThreads,
                f.CpuAlderLake ? T("at_hw_cpu_adl") : (f.CpuX86V3 ? T("at_hw_cpu_v3") : T("at_hw_cpu_old"))));
            hwRow(T("at_hw_ram"), TF("at_hw_ram_v", f.RamGb.ToString("0", CultureInfo.InvariantCulture), f.CommitLimitGb.ToString("0", CultureInfo.InvariantCulture)));
            hwRow(T("at_hw_gpu"), string.Format(CultureInfo.InvariantCulture, "{0}  ·  {1:0.#} GB VRAM  ·  driver {2}  ·  {3}", f.GpuName, f.VramMb / 1024.0, f.DriverVersion, TF("at_hw_tier", f.GpuTier)));
            hwRow(T("at_hw_display"), string.Format(CultureInfo.InvariantCulture, "{0} x {1}  @ {2} Hz", f.DisplayWidth, f.DisplayHeight, f.DisplayHz));
            hwRow(T("at_hw_os"), f.OsText);
            hwRow(T("at_hw_cache"), TF("at_hw_cache_v", f.CacheDir, f.CacheFreeGb.ToString("0.0", CultureInfo.InvariantCulture)));
            wrap.Children.Add(MakeCard(hw, 16, 14));

            // checks
            var ck = new StackPanel();
            ck.Children.Add(CardTitle("🛡  " + TF("at_checks_hdr", rep.Problems)));
            ck.Children.Add(new TextBlock { Text = T("at_checks_sub"), Foreground = Theme.TextMuted, FontSize = 11.3, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) });
            int idx = 0;
            foreach (TuneCheck c0 in rep.Checks.OrderByDescending(c => c.Status).ThenBy(c => c.Id, StringComparer.Ordinal))
            {
                TuneCheck c = c0;
                var row = new Grid { Margin = new Thickness(0, 0, 0, 8) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var bg = new Border
                {
                    Background = Theme.B("#14FFFFFF"), BorderBrush = Theme.BorderCard, BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10), Padding = new Thickness(12, 9, 10, 9), Child = row
                };
                var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                var head = new WrapPanel();
                head.Children.Add(MakePill(TuneWord(c.Status), TuneBrush(c.Status), TuneBg(c.Status)));
                head.Children.Add(new TextBlock
                {
                    Text = c.Title, Foreground = Theme.TextPri, FontSize = 13.2, FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center
                });
                if (c.AutoFix)
                {
                    var ap = MakePill(T("at_auto_pill"), Theme.AccentPurple, "#22A855F7");
                    ap.Margin = new Thickness(8, 0, 0, 0);
                    head.Children.Add(ap);
                }
                info.Children.Add(head);
                info.Children.Add(new TextBlock { Text = c.Detail, Foreground = Theme.TextSec, FontSize = 11.4, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) });
                row.Children.Add(info);
                if (c.FixLabel != null && c.Status >= TuneStatus.Info)
                {
                    Action aFix = delegate
                    {
                        if (IsProcessRunning()) { SetStatus(T("sv_busy"), Theme.AccentRed); return; }
                        AutoTuneJob(T("at_fixing"), delegate { return TF("at_fixed", AutoTune.Fix(_cfg, new[] { c }, f, true)); });
                    };
                    var b = MakeSmallBtn((c.FixNeedsAdmin ? "🛡  " : "🔧  ") + c.FixLabel, c.Status >= TuneStatus.Warn ? "#FF1E3A5F" : "#FF1E293B", aFix);
                    b.Height = 28; b.FontSize = 11; b.Padding = new Thickness(10, 0, 10, 0); b.Margin = new Thickness(8, 0, 0, 0);
                    b.VerticalAlignment = VerticalAlignment.Center;
                    Grid.SetColumn(b, 1);
                    row.Children.Add(b);
                    RegisterNavButton("autotune:fix:" + c.Id + ":" + (idx++).ToString(CultureInfo.InvariantCulture), b, aFix);
                }
                ck.Children.Add(bg);
            }
            wrap.Children.Add(MakeCard(ck, 16, 14));

            // recommendations
            var rc = new StackPanel();
            rc.Children.Add(CardTitle("⚙  " + T("at_rec_hdr")));
            rc.Children.Add(new TextBlock { Text = T("at_rec_sub"), Foreground = Theme.TextMuted, FontSize = 11.3, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) });
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(170) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            int r = 0;
            Action<string, string, string, SolidColorBrush, bool> cell = delegate(string a, string b, string c, SolidColorBrush recColor, bool bold)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var ta1 = new TextBlock { Text = a, Foreground = Theme.TextSec, FontSize = 12, Margin = new Thickness(0, 3, 8, 3), FontWeight = bold ? FontWeights.Bold : FontWeights.Normal };
                var tb1 = new TextBlock { Text = b, Foreground = Theme.TextPri, FontSize = 12, Margin = new Thickness(0, 3, 8, 3), TextWrapping = TextWrapping.Wrap, FontWeight = bold ? FontWeights.Bold : FontWeights.Normal };
                var tc1 = new TextBlock { Text = c, Foreground = recColor, FontSize = 12, Margin = new Thickness(0, 3, 0, 3), TextWrapping = TextWrapping.Wrap, FontWeight = bold ? FontWeights.Bold : FontWeights.SemiBold };
                Grid.SetRow(ta1, r); Grid.SetRow(tb1, r); Grid.SetRow(tc1, r);
                Grid.SetColumn(tb1, 1); Grid.SetColumn(tc1, 2);
                grid.Children.Add(ta1); grid.Children.Add(tb1); grid.Children.Add(tc1);
                r++;
            };
            cell(T("at_col_setting"), T("at_col_now"), T("at_col_rec"), Theme.TextSec, true);
            foreach (var x in rep.Recommendations)
                cell(x.Label, x.Current, (x.Differs ? "→ " : "✓ ") + x.Recommended, x.Differs ? Theme.AccentAmber : Theme.AccentGreen, false);
            rc.Children.Add(grid);
            var whys = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
            foreach (var x in rep.Recommendations.Where(y => !string.IsNullOrEmpty(y.Reason)))
                whys.Children.Add(new TextBlock { Text = "•  " + x.Label + ": " + x.Reason, Foreground = Theme.TextMuted, FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 1, 0, 1) });
            rc.Children.Add(whys);
            wrap.Children.Add(MakeCard(rc, 16, 14));

            // automatic
            var au = new StackPanel();
            au.Children.Add(CardTitle("⚡  " + T("at_auto_hdr")));
            var chk = MakeToggle(AutoTune.AutoFixEnabled, delegate(bool b) { AutoTune.AutoFixEnabled = b; });
            RegisterNavCheck("autotune:autofix", chk);
            au.Children.Add(MakeSettingRow(T("at_auto_fix_lbl"), T("at_auto_fix_h"), chk));
            var st = AutoTune.ReadState();
            string applied;
            au.Children.Add(new TextBlock
            {
                Text = st.TryGetValue("applied", out applied) ? TF("at_applied_at", applied) : T("at_never_applied"),
                Foreground = Theme.TextMuted, FontSize = 11, Margin = new Thickness(0, 6, 0, 0)
            });
            wrap.Children.Add(MakeCard(au, 16, 0));
            return wrap;
        }

        /// <summary>At launcher start (background): scan; fix the anti-stutter items (user-level at once, the
        /// administrator ones behind one UAC prompt, at most once a day after a decline); on a first run apply the
        /// recommended settings. Never while the engine runs.</summary>
        private void StartAutoTune(bool screenshotMode, bool freshInstall)
        {
            if (screenshotMode) return;
            bool firstRun = !AutoTune.ReadState().ContainsKey("first_seen");
            AutoTune.WriteState("first_seen", DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
            var t = new Thread(delegate()
            {
                try
                {
                    Thread.Sleep(1500);   // after the window shows
                    TuneReport rep = AutoTune.Run(_cfg);
                    string msg = null;
                    if (AutoTune.AutoFixEnabled && !IsProcessRunning())
                    {
                        var todo = rep.Checks.Where(c => c.AutoFix && c.FixLabel != null && c.Status >= TuneStatus.Warn).ToList();
                        if (todo.Count > 0)
                        {
                            bool uac = AutoTune.UacAllowedToday();
                            msg = AutoTune.Fix(_cfg, todo, rep.Facts, uac);
                            AutoTune.Run(_cfg);
                        }
                    }
                    bool apply = freshInstall && firstRun;
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        if (apply)
                        {
                            AutoTune.ApplyRecommended(_cfg, rep.Facts);
                            CoreServices.SaveConfig(_cfg, _padLayout);
                            AppendConsoleLog("sys", "[Auto Setting] " + T("at_first_run_applied"));
                            SetStatus(T("at_first_run_applied"), Theme.AccentGreen);
                        }
                        if (!string.IsNullOrEmpty(msg))
                        {
                            AppendConsoleLog("sys", "[Auto Setting] " + TF("at_fixed", msg));
                            SetStatus(TF("at_fixed", msg), Theme.AccentGreen);
                        }
                        if (_activeTab == "autotune") SwitchTab("autotune");
                    }));
                }
                catch { }
            });
            t.IsBackground = true;
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
        }
    }
}
