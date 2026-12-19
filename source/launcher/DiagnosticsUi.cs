using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace GarudaLauncher
{
    public sealed partial class MainWindow : Window
    {
        private static readonly string[] DiagnosticsSubTabOrder = new[]
        {
            "perf_center", "health", "cache", "vram", "gfx_diag"
        };

        private string _diagSubTab = "perf_center";
        private readonly List<VramSnapshot> _vramHistory = new List<VramSnapshot>();
        private PipelineCacheSnapshot _cacheSnap = null;
        private BenchSummary _benchSnap = null;
        private ReleaseIntegritySnapshot _integritySnap = null;
        private Border _bottomDiagPill = null;

        private void SampleLiveVramTick()
        {
            var snap = DiagnosticsProbe.QueryLiveVram();
            if (snap.Valid || snap.DedicatedTotalMb > 0)
            {
                _vramHistory.Add(snap);
                if (_vramHistory.Count > 120) _vramHistory.RemoveAt(0);
                if (snap.DedicatedTotalMb > 0)
                {
                    _sys.VramTotalMb = (int)Math.Min(int.MaxValue, snap.DedicatedTotalMb);
                    _sys.VramUsedMb = (int)Math.Min(int.MaxValue, snap.LocalUsageMb);
                }
            }
        }

        private bool HasActiveDiagnostics()
        {
            return _cfg.DiagPassTiming
                || _cfg.DiagQueueGaps
                || _cfg.DiagResidencyTrace
                || _cfg.DiagBarrierStats
                || _cfg.DiagTimerLog
                || _cfg.DiagBenchCsv
                || (!string.IsNullOrEmpty(_cfg.DiagDredMode) && _cfg.DiagDredMode != "off");
        }

        private void AutoSaveConfig()
        {
            CoreServices.SaveConfig(_cfg, _padLayout);
        }

        private void ResetAllDiagnosticsOff()
        {
            _cfg.DiagPassTiming = false;
            _cfg.DiagQueueGaps = false;
            _cfg.DiagResidencyTrace = false;
            _cfg.DiagBarrierStats = false;
            _cfg.DiagTimerLog = false;
            _cfg.DiagBenchCsv = false;
            _cfg.DiagDredMode = "off";
            _cfg.DiagHitchMs = "65";
            _cfg.DiagStallSecs = "20";
            AutoSaveConfig();
            UpdateBottomActionBar();
            SwitchTab("diagnostics");
            SetStatus(T("diag_reset_done"), Theme.AccentGreen);
        }

        private UIElement BuildDiagnosticsPage()
        {
            if (!_runtimesChecked)
            {
                _runtimes = RuntimeManager.InspectAll(_cfg);
                _runtimesChecked = true;
            }
            if (_vramHistory.Count == 0) SampleLiveVramTick();

            var wrap = new StackPanel();

            var hdrGrid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            hdrGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hdrGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var titleStack = new StackPanel();
            titleStack.Children.Add(PageTitle(T("diag_title")));
            titleStack.Children.Add(PageSub(T("diag_sub")));
            hdrGrid.Children.Add(titleStack);

            var rightHdr = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            Action refreshAct = delegate
            {
                _sys = CoreServices.ProbeSystem(_cfg.RunnerPath);
                SampleLiveVramTick();
                _cacheSnap = PipelineCacheInspector.Inspect(_cfg);
                _benchSnap = BenchMetricsReader.ReadLatest(_cfg);
                _integritySnap = ReleaseIntegrityAuditor.Inspect(_cfg, _runtimes);
                SwitchTab("diagnostics");
                SetStatus(T("diag_refreshed"), Theme.AccentCyan);
            };
            var bRefresh = MakeGhostBtn("↻  " + T("diag_refresh"), 30, refreshAct);
            RegisterNavButton("diag:refresh", bRefresh, refreshAct);
            rightHdr.Children.Add(bRefresh);
            Grid.SetColumn(rightHdr, 1);
            hdrGrid.Children.Add(rightHdr);
            wrap.Children.Add(hdrGrid);

            // Native GARUDA horizontal underline sub-tab bar (exact match to BuildSettingsPage)
            var tabStripBorder = new Border
            {
                BorderBrush = Theme.BorderCard, BorderThickness = new Thickness(0, 0, 0, 1),
                Margin = new Thickness(0, 0, 0, 14)
            };
            var tabStrip = new WrapPanel();
            string[,] subTabs = new string[,]
            {
                { "perf_center", "dtab_perf" },
                { "health", "dtab_health" },
                { "cache", "dtab_cache" },
                { "vram", "dtab_vram" },
                { "gfx_diag", "dtab_gfx" }
            };
            for (int i = 0; i < subTabs.GetLength(0); i++)
            {
                string stKey = subTabs[i, 0];
                string stLbl = T(subTabs[i, 1]);
                bool isSel = (_diagSubTab == stKey);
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
                    _diagSubTab = stKey;
                    SwitchTab("diagnostics");
                };
                stBd.MouseEnter += delegate { if (!isSel) { stText.Foreground = Theme.TextPri; stBd.Background = Theme.B("#1038BDF8"); } };
                stBd.MouseLeave += delegate { if (!isSel) { stText.Foreground = Theme.TextSec; stBd.Background = Brushes.Transparent; } };
                stBd.MouseLeftButtonUp += delegate { pickSub(); };
                RegisterNav("diag:sub:" + stKey, stBd, pickSub);
                tabStrip.Children.Add(stBd);
            }
            tabStripBorder.Child = tabStrip;
            wrap.Children.Add(tabStripBorder);

            switch (_diagSubTab)
            {
                case "health": wrap.Children.Add(BuildDiagHealthTab()); break;
                case "cache": wrap.Children.Add(BuildDiagCacheTab()); break;
                case "vram": wrap.Children.Add(BuildDiagVramTab()); break;
                case "gfx_diag": wrap.Children.Add(BuildDiagGfxTab()); break;
                default: wrap.Children.Add(BuildDiagPerfCenterTab()); break;
            }
            return wrap;
        }

        private UIElement BuildMetricBar(string label, long used, long total, string unit, SolidColorBrush fillBrush)
        {
            var p = new StackPanel { Margin = new Thickness(0, 4, 0, 8) };
            var hdr = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            hdr.Children.Add(new TextBlock { Text = label, Foreground = Theme.TextSec, FontSize = 11.8 });
            double pct = (total > 0) ? Math.Min(100.0, (used * 100.0) / total) : 0.0;
            var valTxt = new TextBlock
            {
                Text = string.Format(CultureInfo.InvariantCulture, "{0} / {1} {2} ({3:F1}%)", used, total, unit, pct),
                Foreground = Theme.TextPri, FontSize = 11.4, FontFamily = new FontFamily("Consolas")
            };
            Grid.SetColumn(valTxt, 1);
            hdr.Children.Add(valTxt);
            p.Children.Add(hdr);

            var track = new Grid { Height = 9 };
            track.Children.Add(new Border { Background = Theme.B("#FF2D3748"), CornerRadius = new CornerRadius(4.5) });
            var fillGrid = new Grid();
            fillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.5, pct), GridUnitType.Star) });
            fillGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.01, 100.0 - pct), GridUnitType.Star) });
            fillGrid.Children.Add(new Border { Background = fillBrush, CornerRadius = new CornerRadius(4.5) });
            track.Children.Add(fillGrid);
            p.Children.Add(track);
            return p;
        }

        private UIElement BuildSparklineCanvas(List<double> values, double maxScale, double targetLine, SolidColorBrush lineBrush)
        {
            var bd = new Border
            {
                Background = Theme.B("#FF080D18"),
                BorderBrush = Theme.BorderCard,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8),
                Margin = new Thickness(0, 6, 0, 4)
            };
            double w = 820.0;
            double h = 84.0;
            var cv = new Canvas { Width = w, Height = h, ClipToBounds = true };

            // Target 33.33 ms / budget reference line
            if (targetLine > 0 && targetLine < maxScale)
            {
                double ty = h - (targetLine / maxScale) * (h - 6.0) - 3.0;
                cv.Children.Add(new Line
                {
                    X1 = 0, X2 = w, Y1 = ty, Y2 = ty,
                    Stroke = Theme.AccentGreen, StrokeThickness = 1,
                    StrokeDashArray = new DoubleCollection(new double[] { 4, 3 }),
                    Opacity = 0.7
                });
            }

            if (values != null && values.Count >= 2)
            {
                var pts = new PointCollection();
                for (int i = 0; i < values.Count; i++)
                {
                    double x = (i * w) / (values.Count - 1);
                    double clamped = Math.Max(0.0, Math.Min(maxScale, values[i]));
                    double y = h - (clamped / maxScale) * (h - 6.0) - 3.0;
                    pts.Add(new Point(x, y));
                }
                cv.Children.Add(new Polyline
                {
                    Points = pts,
                    Stroke = lineBrush,
                    StrokeThickness = 1.8
                });
            }
            bd.Child = new Viewbox { Stretch = Stretch.Fill, Height = h, Child = cv };
            return bd;
        }

        // ---- Sub-Tab 1: Performance Center ----
        private UIElement BuildDiagPerfCenterTab()
        {
            if (_benchSnap == null) _benchSnap = BenchMetricsReader.ReadLatest(_cfg);
            var wrap = new StackPanel();

            var summaryCard = new StackPanel();
            summaryCard.Children.Add(CardTitle(T("diag_perf_hdr")));
            summaryCard.Children.Add(new TextBlock
            {
                Text = T("diag_perf_note"),
                Foreground = Theme.TextMuted, FontSize = 11.2, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            });

            if (_benchSnap != null && _benchSnap.HasData)
            {
                var pills = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
                SolidColorBrush fpsBrush = (_benchSnap.BaseAvgFps >= 30.0) ? Theme.AccentGreen : Theme.AccentCyan;
                var pBase = MakePill(string.Format(CultureInfo.InvariantCulture, "BASE FPS: {0:F2}  (P50 {1:F1} ms)", _benchSnap.BaseAvgFps, _benchSnap.BaseP50Ms), fpsBrush, "#1F38BDF8");
                pBase.Margin = new Thickness(0, 0, 8, 6);
                pills.Children.Add(pBase);

                SolidColorBrush p95Brush = (_benchSnap.BaseP95Ms <= 33.33) ? Theme.AccentGreen : Theme.AccentAmber;
                var pPacing = MakePill(string.Format(CultureInfo.InvariantCulture, "P95 {0:F1} ms  •  P99 {1:F1} ms  •  Max {2:F1} ms", _benchSnap.BaseP95Ms, _benchSnap.BaseP99Ms, _benchSnap.BaseMaxMs), p95Brush, "#1E293B");
                pPacing.Margin = new Thickness(0, 0, 8, 6);
                pills.Children.Add(pPacing);

                var pSpikes = MakePill(string.Format(CultureInfo.InvariantCulture, ">33.33ms: {0}  •  >250ms: {1}  ({2} frames)", _benchSnap.FramesOver33Ms, _benchSnap.FramesOver250Ms, _benchSnap.SampleFrames),
                    _benchSnap.FramesOver250Ms == 0 ? Theme.AccentGreen : Theme.AccentRed, "#1E293B");
                pSpikes.Margin = new Thickness(0, 0, 8, 6);
                pills.Children.Add(pSpikes);
                summaryCard.Children.Add(pills);

                // Strictly separate Frame Generation status line
                AddStatusRow(summaryCard, "Frame Gen", _benchSnap.FgSummaryText,
                    _benchSnap.HasFgInfo ? Theme.AccentPurple : Theme.TextSec, "#1E293B");
                summaryCard.Children.Add(BuildSparklineCanvas(_benchSnap.SparkMs, 100.0, 33.33, Theme.AccentCyan));
                summaryCard.Children.Add(new TextBlock
                {
                    Text = "CSV: " + _benchSnap.SourceFile,
                    Foreground = Theme.TextMuted, FontSize = 10.5, FontFamily = new FontFamily("Consolas"),
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
            }
            else
            {
                summaryCard.Children.Add(MakePill(T("diag_no_csv"), Theme.TextSec, "#1E293B"));
            }
            wrap.Children.Add(MakeCard(summaryCard));

            // Quick Pacing & Telemetry Controls
            var ctrlCard = new StackPanel();
            ctrlCard.Children.Add(CardTitle(T("diag_perf_ctrls")));

            var cbHitch = MakeCombo(220, new[] {
                new ComboOpt("65", "65 ms (Default)"),
                new ComboOpt("33", "33 ms (Strict 30 FPS)"),
                new ComboOpt("100", "100 ms"),
                new ComboOpt("250", "250 ms"),
                new ComboOpt("0", "Off (0)")
            }, _cfg.DiagHitchMs, delegate(string v) { _cfg.DiagHitchMs = v; AutoSaveConfig(); });
            RegisterNavCombo("diag:hitch_ms", cbHitch);
            ctrlCard.Children.Add(MakeSettingRow(T("lbl_diag_hitch"), T("h_diag_hitch"), cbHitch));

            var chkBench = MakeToggle(_cfg.DiagBenchCsv, delegate(bool b) { _cfg.DiagBenchCsv = b; AutoSaveConfig(); UpdateBottomActionBar(); });
            RegisterNavCheck("diag:bench_csv", chkBench);
            ctrlCard.Children.Add(MakeSettingRow(T("lbl_diag_csv"), T("h_diag_csv"), chkBench));

            var chkPanel = MakeToggle(_cfg.ShowPanel, delegate(bool b) { _cfg.ShowPanel = b; AutoSaveConfig(); });
            RegisterNavCheck("diag:f3_panel", chkPanel);
            ctrlCard.Children.Add(MakeSettingRow(T("lbl_diag_panel"), T("h_diag_panel"), chkPanel));

            var cbSub = MakeCombo(220, new[] {
                // The same choices as Settings -> Advanced (5..12): a value picked there shows here as itself.
                new ComboOpt("auto", "Engine Default (Auto / 10)"),
                new ComboOpt("5", "5 (Stock)"),
                new ComboOpt("6", "6"),
                new ComboOpt("7", "7"),
                new ComboOpt("8", "8"),
                new ComboOpt("9", "9"),
                new ComboOpt("10", "10 (Recommended >=16T)"),
                new ComboOpt("11", "11"),
                new ComboOpt("12", "12 (Max)")
            }, _cfg.SubrenderWorkers, delegate(string v) { _cfg.SubrenderWorkers = v; AutoSaveConfig(); });
            RegisterNavCombo("diag:subrender", cbSub);
            ctrlCard.Children.Add(MakeSettingRow(T("lbl_subrender"), T("h_subrender"), cbSub));

            wrap.Children.Add(MakeCard(ctrlCard, 16, 0));
            return wrap;
        }

        // ---- Sub-Tab 2: System Health & Release Integrity ----
        private UIElement BuildDiagHealthTab()
        {
            var mem = DiagnosticsProbe.QueryMemoryHealth();
            if (_integritySnap == null) _integritySnap = ReleaseIntegrityAuditor.Inspect(_cfg, _runtimes);
            var wrap = new StackPanel();

            var healthCard = new StackPanel();
            healthCard.Children.Add(CardTitle(T("diag_health_hdr")));

            AddStatusRow(healthCard, T("diag_cpu_topo"),
                string.IsNullOrEmpty(_sys.CpuSummary) ? (Environment.ProcessorCount + "T") : _sys.CpuSummary,
                _sys.IsHybridCpu ? Theme.AccentCyan : Theme.TextPri, "#1E293B");

            AddStatusRow(healthCard, "HAGS",
                _sys.HagsEnabled ? T("diag_hags_on") : T("diag_hags_off"),
                _sys.HagsEnabled ? Theme.AccentGreen : Theme.AccentAmber,
                _sys.HagsEnabled ? "#2222C55E" : "#22F59E0B");

            AddStatusRow(healthCard, T("diag_power"),
                string.IsNullOrEmpty(_sys.PowerPlanText) ? "Balanced" : _sys.PowerPlanText,
                _sys.PowerPlanHigh ? Theme.AccentGreen : Theme.AccentAmber,
                _sys.PowerPlanHigh ? "#2222C55E" : "#22F59E0B");

            long commitGb = mem.AvailCommitMb / 1024;
            SolidColorBrush commitBrush = (commitGb >= 8) ? Theme.AccentGreen : (commitGb >= 4 ? Theme.AccentAmber : Theme.AccentRed);
            AddStatusRow(healthCard, T("diag_ram_commit"),
                string.Format(CultureInfo.InvariantCulture, "RAM {0}/{1} GiB free  •  Commit {2} GiB avail",
                    mem.AvailPhysMb / 1024, mem.TotalPhysMb / 1024, commitGb),
                commitBrush, "#1E293B");

            bool heapHigh = _sys.NvHeapText.IndexOf("1024") >= 0 || _sys.NvHeapText.IndexOf("2048") >= 0;
            AddStatusRow(healthCard, "NV Shader Heap", _sys.NvHeapText,
                heapHigh ? Theme.AccentGreen : Theme.AccentAmber, "#1E293B");

            long cacheFreeGb = DiagnosticsProbe.GetDriveFreeGb(CoreServices.GetCacheDir(_cfg));
            AddStatusRow(healthCard, T("diag_disk"),
                cacheFreeGb >= 0 ? (cacheFreeGb.ToString(CultureInfo.InvariantCulture) + " GiB free (" + System.IO.Path.GetPathRoot(CoreServices.GetCacheDir(_cfg)) + ")") : "—",
                cacheFreeGb >= 20 ? Theme.AccentGreen : Theme.AccentAmber, "#1E293B");

            var healthBtns = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
            Action unmuteAct = delegate
            {
                AudioUnmuter.ClearPersistedMuteForExe(null);
                SetStatus(T("diag_unmuted"), Theme.AccentGreen);
            };
            var bUnmute = MakeGhostBtn("🔊  " + T("diag_unmute"), 30, unmuteAct);
            bUnmute.Margin = new Thickness(0, 0, 8, 4);
            RegisterNavButton("diag:unmute", bUnmute, unmuteAct);
            healthBtns.Children.Add(bUnmute);

            Action gfxSettingsAct = delegate
            {
                try { Process.Start("ms-settings:display-advancedgraphics"); } catch { }
            };
            var bGfx = MakeGhostBtn("⚙  Windows Graphics Settings", 30, gfxSettingsAct);
            bGfx.Margin = new Thickness(0, 0, 8, 4);
            RegisterNavButton("diag:win_gfx", bGfx, gfxSettingsAct);
            healthBtns.Children.Add(bGfx);
            healthCard.Children.Add(healthBtns);
            wrap.Children.Add(MakeCard(healthCard));

            // Feature 5: Release & Binary SHA-256 Integrity Card
            var intCard = new StackPanel();
            intCard.Children.Add(CardTitle(T("diag_integrity_hdr")));
            intCard.Children.Add(new TextBlock
            {
                Text = T("diag_integrity_sub"),
                Foreground = Theme.TextMuted, FontSize = 11.2, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8)
            });

            for (int i = 0; i < _integritySnap.Items.Count; i++)
            {
                var it = _integritySnap.Items[i];
                string shortHash = (it.Sha256.Length >= 16) ? (it.Sha256.Substring(0, 16).ToUpperInvariant() + "...") : "MISSING";
                string detail = it.Exists
                    ? string.Format(CultureInfo.InvariantCulture, "{0}  •  {1:F1} MiB  •  PE:{2}", shortHash, it.SizeBytes / (1024.0 * 1024.0), it.PeValid ? "OK" : "BAD")
                    : "MISSING";
                AddStatusRow(intCard, it.Label, detail,
                    (it.Exists && it.PeValid) ? Theme.AccentGreen : Theme.AccentRed,
                    (it.Exists && it.PeValid) ? "#2222C55E" : "#22EF4444");
            }

            AddStatusRow(intCard, T("hw_runtimes"),
                string.Format(CultureInfo.InvariantCulture, "{0}/{1} SHA-256 Verified", _integritySnap.VerifiedRuntimes, _integritySnap.TotalRuntimes),
                (_integritySnap.VerifiedRuntimes == _integritySnap.TotalRuntimes) ? Theme.AccentGreen : Theme.AccentAmber, "#1E293B");

            AddStatusRow(intCard, "Shader Replace",
                string.Format(CultureInfo.InvariantCulture, "{0} external DXIL  •  {1} retired/foreign", _integritySnap.ValidShaderDxilCount, _integritySnap.ForeignShaderCount),
                _integritySnap.ForeignShaderCount == 0 ? Theme.AccentGreen : Theme.AccentAmber, "#1E293B");

            Action copyShaAct = delegate
            {
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < _integritySnap.Items.Count; i++)
                {
                    var it = _integritySnap.Items[i];
                    sb.AppendLine(it.Sha256 + "  " + it.FilePath);
                }
                try { Clipboard.SetText(sb.ToString()); SetStatus(T("diag_sha_copied"), Theme.AccentCyan); } catch { }
            };
            var bCopySha = MakeGhostBtn("📋  " + T("diag_copy_sha"), 30, copyShaAct);
            bCopySha.HorizontalAlignment = HorizontalAlignment.Left;
            bCopySha.Margin = new Thickness(0, 8, 0, 0);
            RegisterNavButton("diag:copy_sha", bCopySha, copyShaAct);
            intCard.Children.Add(bCopySha);

            wrap.Children.Add(MakeCard(intCard, 16, 0));
            return wrap;
        }

        // ---- Sub-Tab 3: Pipeline Cache Status (100% Read-Only) ----
        private UIElement BuildDiagCacheTab()
        {
            if (_cacheSnap == null) _cacheSnap = PipelineCacheInspector.Inspect(_cfg);
            var wrap = new StackPanel();
            var card = new StackPanel();
            card.Children.Add(CardTitle(T("diag_cache_hdr")));
            card.Children.Add(new TextBlock
            {
                Text = T("diag_cache_sub"),
                Foreground = Theme.TextMuted, FontSize = 11.2, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            });

            AddStatusRow(card, T("diag_cache_state"),
                _cacheSnap.FullPrecompileComplete ? T("diag_cache_warm") : T("diag_cache_cold"),
                _cacheSnap.FullPrecompileComplete ? Theme.AccentGreen : Theme.AccentAmber,
                _cacheSnap.FullPrecompileComplete ? "#2222C55E" : "#22F59E0B");

            AddStatusRow(card, T("diag_cache_recipes"),
                string.Format(CultureInfo.InvariantCulture, "{0:N0} compiled  •  {1:N0} drawn  •  {2:N0} masked",
                    _cacheSnap.CompiledRecipeCount, _cacheSnap.DrawnCount, _cacheSnap.MaskedCount),
                Theme.AccentCyan, "#1E293B");

            string tKey = !string.IsNullOrEmpty(_cacheSnap.LiveTranslatorKey) ? _cacheSnap.LiveTranslatorKey : _cacheSnap.TranslatorBuildKey;
            string tShort = tKey.Length > 20 ? (tKey.Substring(0, 20) + "...") : (string.IsNullOrEmpty(tKey) ? "—" : tKey);
            AddStatusRow(card, "Translator Freeze",
                tShort + (_cacheSnap.BinaryKeyMatches ? "  ✓ MATCH" : "  (check binary)"),
                _cacheSnap.BinaryKeyMatches ? Theme.AccentGreen : Theme.AccentAmber, "#1E293B");

            AddStatusRow(card, "UMD Driver / ABI",
                string.Format(CultureInfo.InvariantCulture, "UMD {0}  •  Root ABI v{1}  •  Stores: {2}",
                    string.IsNullOrEmpty(_cacheSnap.UmdDriverVersion) ? "—" : _cacheSnap.UmdDriverVersion,
                    string.IsNullOrEmpty(_cacheSnap.RootAbiVersion) ? "—" : _cacheSnap.RootAbiVersion,
                    _cacheSnap.BlobStoreDirs),
                Theme.TextSec, "#1E293B");

            card.Children.Add(new TextBlock
            {
                Text = "Path: " + _cacheSnap.PipelinesDir,
                Foreground = Theme.TextMuted, FontSize = 10.6, FontFamily = new FontFamily("Consolas"),
                Margin = new Thickness(0, 6, 0, 10), TextWrapping = TextWrapping.Wrap
            });

            var btns = new WrapPanel();
            Action recheckAct = delegate
            {
                _cacheSnap = PipelineCacheInspector.Inspect(_cfg);
                SwitchTab("diagnostics");
                SetStatus(T("diag_cache_rechecked"), Theme.AccentCyan);
            };
            var bRecheck = MakeGhostBtn("↻  " + T("rt_recheck"), 32, recheckAct);
            bRecheck.Margin = new Thickness(0, 0, 8, 4);
            RegisterNavButton("diag:cache_recheck", bRecheck, recheckAct);
            btns.Children.Add(bRecheck);

            Action openAct = delegate
            {
                try
                {
                    if (Directory.Exists(_cacheSnap.PipelinesDir))
                        Process.Start("explorer.exe", "\"" + _cacheSnap.PipelinesDir + "\"");
                }
                catch { }
            };
            var bOpen = MakeGhostBtn("📂  " + T("rt_open_folder"), 32, openAct);
            bOpen.Margin = new Thickness(0, 0, 8, 4);
            RegisterNavButton("diag:cache_open", bOpen, openAct);
            btns.Children.Add(bOpen);

            Action prepAct = delegate { StartPrepareShaders(); };
            var bPrep = MakeAccentBtn("◈  " + T("btn_prepare_shaders"), Theme.BlueGrad(), "#FF38BDF8", 32, prepAct);
            bPrep.IsEnabled = !IsProcessRunning() && !_runtimeBusy;
            RegisterNavButton("diag:cache_prep", bPrep, prepAct);
            btns.Children.Add(bPrep);

            card.Children.Add(btns);
            wrap.Children.Add(MakeCard(card, 16, 0));
            return wrap;
        }

        // ---- Sub-Tab 4: VRAM / Residency Monitor ----
        private UIElement BuildDiagVramTab()
        {
            var latest = (_vramHistory.Count > 0) ? _vramHistory[_vramHistory.Count - 1] : DiagnosticsProbe.QueryLiveVram();
            var wrap = new StackPanel();
            var card = new StackPanel();
            card.Children.Add(CardTitle(T("diag_vram_hdr")));
            card.Children.Add(new TextBlock
            {
                Text = T("diag_vram_sub"),
                Foreground = Theme.TextMuted, FontSize = 11.2, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            });

            long localDenom = (latest.LocalBudgetMb > 0) ? latest.LocalBudgetMb : Math.Max(1, latest.DedicatedTotalMb);
            double localPct = (localDenom > 0) ? (latest.LocalUsageMb * 100.0 / localDenom) : 0.0;
            SolidColorBrush localBrush = (localPct >= 92.0) ? Theme.AccentRed : (localPct >= 82.0 ? Theme.AccentAmber : Theme.AccentCyan);
            card.Children.Add(BuildMetricBar(T("diag_vram_local"), latest.LocalUsageMb, localDenom, "MiB", localBrush));

            long sharedDenom = (latest.NonLocalBudgetMb > 0) ? latest.NonLocalBudgetMb : Math.Max(1, latest.SharedTotalMb);
            card.Children.Add(BuildMetricBar(T("diag_vram_nonlocal"), latest.NonLocalUsageMb, sharedDenom, "MiB", Theme.AccentPurple));

            var vramPts = new List<double>();
            for (int i = 0; i < _vramHistory.Count; i++) vramPts.Add(_vramHistory[i].LocalUsageMb);
            card.Children.Add(BuildSparklineCanvas(vramPts, Math.Max(1024.0, (double)Math.Max(latest.DedicatedTotalMb, latest.LocalBudgetMb)), (double)latest.LocalBudgetMb * 0.90, localBrush));

            AddStatusRow(card, "Dedicated VRAM",
                string.Format(CultureInfo.InvariantCulture, "{0} MiB  •  DXGI Local Budget {1} MiB", latest.DedicatedTotalMb, latest.LocalBudgetMb),
                Theme.TextPri, "#1E293B");

            if (!string.IsNullOrEmpty(latest.DriverVersionText))
            {
                AddStatusRow(card, "DXGI UMD", latest.DriverVersionText, Theme.TextSec, "#1E293B");
            }

            // 8 GB Series S vs Series X advisory
            bool tight8Gb = latest.DedicatedTotalMb > 0 && latest.DedicatedTotalMb <= 8400;
            if (tight8Gb)
            {
                bool isSeriesX = (_cfg.Console == "series-x");
                AddStatusRow(card, "8 GB Advisory",
                    isSeriesX ? T("diag_8gb_warn_sx") : T("diag_8gb_ok_ss"),
                    isSeriesX ? Theme.AccentAmber : Theme.AccentGreen,
                    isSeriesX ? "#22F59E0B" : "#2222C55E");
            }

            wrap.Children.Add(MakeCard(card, 16, 0));
            return wrap;
        }

        // ---- Sub-Tab 5: Advanced Graphics Diagnostics (All Opt-In OFF by Default) ----
        private UIElement BuildDiagGfxTab()
        {
            var wrap = new StackPanel();
            var profCard = new StackPanel();
            profCard.Children.Add(CardTitle(T("diag_gfx_hdr")));
            profCard.Children.Add(new TextBlock
            {
                Text = T("diag_gfx_sub"),
                Foreground = Theme.TextMuted, FontSize = 11.2, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            });

            var chkPass = MakeToggle(_cfg.DiagPassTiming, delegate(bool b) { _cfg.DiagPassTiming = b; AutoSaveConfig(); UpdateBottomActionBar(); });
            RegisterNavCheck("diag:pass_timing", chkPass);
            profCard.Children.Add(MakeSettingRow("GARUDA_PASS_TIMING (GPU 8-Pass Timestamps)", T("h_diag_pass"), chkPass));

            var chkGaps = MakeToggle(_cfg.DiagQueueGaps, delegate(bool b) { _cfg.DiagQueueGaps = b; AutoSaveConfig(); UpdateBottomActionBar(); });
            RegisterNavCheck("diag:queue_gaps", chkGaps);
            profCard.Children.Add(MakeSettingRow("GARUDA_QUEUE_GAPS (MIXED_* Classifier)", T("h_diag_gaps"), chkGaps));

            var chkRes = MakeToggle(_cfg.DiagResidencyTrace, delegate(bool b) { _cfg.DiagResidencyTrace = b; AutoSaveConfig(); UpdateBottomActionBar(); });
            RegisterNavCheck("diag:res_trace", chkRes);
            profCard.Children.Add(MakeSettingRow("GARUDA_RESIDENCY_TRACE", T("h_diag_res"), chkRes));

            var chkBar = MakeToggle(_cfg.DiagBarrierStats, delegate(bool b) { _cfg.DiagBarrierStats = b; AutoSaveConfig(); UpdateBottomActionBar(); });
            RegisterNavCheck("diag:bar_stats", chkBar);
            profCard.Children.Add(MakeSettingRow("GARUDA_BARRIER_STATS", T("h_diag_bar"), chkBar));

            var chkTimer = MakeToggle(_cfg.DiagTimerLog, delegate(bool b) { _cfg.DiagTimerLog = b; AutoSaveConfig(); UpdateBottomActionBar(); });
            RegisterNavCheck("diag:timer_log", chkTimer);
            profCard.Children.Add(MakeSettingRow("GARUDA_TIMER_LOG", T("h_diag_timer"), chkTimer));

            var cbDred = MakeCombo(230, new[] {
                new ComboOpt("off", "Off (Default — 0% Overhead)"),
                new ComboOpt("faults", "faults (Page Fault Only)"),
                new ComboOpt("hw", "hw (HW Breadcrumbs + Faults)"),
                new ComboOpt("light", "light (Diag Build Breadcrumbs)"),
                new ComboOpt("1", "1 (Full Breadcrumbs + Markers)")
            }, _cfg.DiagDredMode, delegate(string v) { _cfg.DiagDredMode = v; AutoSaveConfig(); UpdateBottomActionBar(); });
            RegisterNavCombo("diag:dred", cbDred);
            profCard.Children.Add(MakeSettingRow("GARUDA_D3D12_DRED (Crash Forensics)", T("h_diag_dred"), cbDred));

            var cbStall = MakeCombo(230, new[] {
                new ComboOpt("20", "20 s (Default)"),
                new ComboOpt("10", "10 s (Aggressive)"),
                new ComboOpt("30", "30 s"),
                new ComboOpt("0", "Off (0)")
            }, _cfg.DiagStallSecs, delegate(string v) { _cfg.DiagStallSecs = v; AutoSaveConfig(); });
            RegisterNavCombo("diag:stall_secs", cbStall);
            profCard.Children.Add(MakeSettingRow("GARUDA_STALL_SECS (Watchdog Stack Dump)", T("h_diag_stall"), cbStall));

            var acts = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
            Action resetAct = delegate { ResetAllDiagnosticsOff(); };
            var bReset = MakeGhostBtn("↺  " + T("diag_reset_all"), 32, resetAct);
            bReset.Margin = new Thickness(0, 0, 8, 4);
            RegisterNavButton("diag:reset_all", bReset, resetAct);
            acts.Children.Add(bReset);

            Action exportAct = delegate
            {
                try
                {
                    string zip = ReleaseIntegrityAuditor.ExportDiagnosticsZip(_cfg, _sys, _runtimes);
                    SetStatus(TF("diag_exported", System.IO.Path.GetFileName(zip)), Theme.AccentGreen);
                    try { Process.Start("explorer.exe", "/select,\"" + zip + "\""); } catch { }
                }
                catch (Exception ex)
                {
                    SetStatus("Export error: " + ex.Message, Theme.AccentRed);
                }
            };
            var bExport = MakeAccentBtn("📦  " + T("diag_export_zip"), Theme.BlueGrad(), "#FF38BDF8", 32, exportAct);
            RegisterNavButton("diag:export_zip", bExport, exportAct);
            acts.Children.Add(bExport);

            profCard.Children.Add(acts);
            wrap.Children.Add(MakeCard(profCard, 16, 0));
            return wrap;
        }
    }
}
