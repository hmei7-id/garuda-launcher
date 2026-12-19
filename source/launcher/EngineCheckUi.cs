// Garuda Launcher: the "Cek Engine" card (Backup & Alat) and its strings (EngineCheck.cs).
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GarudaLauncher
{
    public partial class MainWindow
    {
        private TextBlock _engineCheckLine;
        private bool _engineCheckRunning;

        private UIElement BuildEngineCheckCard()
        {
            var p = new StackPanel();
            p.Children.Add(CardTitle("\u2714  " + T("ec_hdr")));
            p.Children.Add(new TextBlock
            {
                Text = T("ec_sub"), Foreground = Theme.TextSec, FontSize = 11.4, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, -4, 0, 10)
            });
            _engineCheckLine = new TextBlock
            {
                Text = T("ec_idle"), Foreground = Theme.TextSec, FontSize = 11.6, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            };
            p.Children.Add(_engineCheckLine);
            var btns = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
            Action actRun = delegate { RunEngineCheck(); };
            var bRun = MakeGhostBtn("\u25B6  " + T("ec_btn_run"), 32, actRun);
            bRun.Margin = new Thickness(0, 0, 6, 6); btns.Children.Add(bRun);
            RegisterNavButton("tools:engine_check", bRun, actRun);
            Action actLogs = delegate
            {
                try
                {
                    Directory.CreateDirectory(EngineLogs.Dir);
                    Process.Start(new ProcessStartInfo(EngineLogs.Dir) { UseShellExecute = true });
                }
                catch { }
            };
            var bLogs = MakeGhostBtn("\uD83D\uDCC1  " + T("ec_btn_logs"), 32, actLogs);
            bLogs.Margin = new Thickness(0, 0, 6, 6); btns.Children.Add(bLogs);
            RegisterNavButton("tools:engine_logs", bLogs, actLogs);
            p.Children.Add(btns);
            return MakeCard(p, 16, 0);
        }

        private void RunEngineCheck()
        {
            if (_engineCheckRunning) return;
            _engineCheckRunning = true;
            if (_engineCheckLine != null) { _engineCheckLine.Text = T("ec_running"); _engineCheckLine.Foreground = Theme.AccentAmber; }
            SetStatus(T("ec_running"), Theme.AccentAmber);
            var cfg = _cfg;
            var t = new Thread(delegate()
            {
                EngineCheckResult r = null;
                try
                {
                    r = EngineCheck.Run(cfg, delegate(string s)
                    {
                        Dispatcher.BeginInvoke(new Action(delegate { AppendConsoleLog("sys", "[Cek Engine] " + s); }));
                    });
                }
                catch (Exception ex) { r = new EngineCheckResult { Error = ex.Message }; }
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    _engineCheckRunning = false;
                    foreach (string l in r.Lines()) AppendConsoleLog("sys", "[Cek Engine] " + l);
                    string text;
                    SolidColorBrush color;
                    if (!r.Started) { text = TF("ec_failed", r.Error); color = Theme.AccentAmber; }
                    else
                    {
                        text = TF("ec_result", OnOff(r.Rain), OnOff(r.Weather), OnOff(r.Parachute), r.Owned, r.Dictionaries, r.Problems.Count);
                        color = r.AllGood ? Theme.AccentGreen : Theme.AccentAmber;
                        if (r.AllGood) text = T("ec_ok") + "  " + text;
                    }
                    if (_engineCheckLine != null) { _engineCheckLine.Text = text; _engineCheckLine.Foreground = color; }
                    SetStatus(text, color);
                }));
            });
            t.IsBackground = true;
            t.Start();
        }

        private string OnOff(string state)
        {
            if (string.IsNullOrEmpty(state)) return "?";
            if (state.StartsWith("on")) return T("ec_on");
            if (state == "not seen") return T("ec_notseen");
            return state;
        }
    }

    public static partial class Strings
    {
        private static void AddEngineCheckStrings()
        {
            Add("ec_hdr", "Cek Engine", "Engine Check");
            Add("ec_sub", "Menjalankan engine sebentar (maks. 80 detik) dengan pengaturan launcher dan cache shader yang sama, diminimize dan dimute, memakai salinan setting saja (save tidak dibuka). Lalu melaporkan apakah Perbaikan Hujan, Perbaikan Cuaca, Pengaman Parasut, DLC, dan kamus bahasa Indonesia aktif, plus error yang muncul. Log setiap sesi main juga disimpan (3 terakhir) untuk audit bug.",
                "Runs the engine briefly (up to 80 s) with the launcher's settings and the same shader cache, minimised and muted, on a copy of the settings only (the save is not opened). Then reports whether the Rain Fix, Weather Fix, Parachute Guard, add-ons and Indonesian dictionaries came up, and any errors. Each play's engine log is kept too (the last 3) for bug audits.");
            Add("ec_idle", "Belum dijalankan. Tutup game dulu sebelum menekan Cek Engine.", "Not run yet. Close the game before pressing Engine Check.");
            Add("ec_running", "Cek engine berjalan (±1 menit, jendela diminimize dan dimute)...", "Engine check running (about 1 minute, window minimised and muted)...");
            Add("ec_btn_run", "Cek Engine", "Check Engine");
            Add("ec_btn_logs", "Folder Log Engine", "Engine Log Folder");
            Add("ec_failed", "Cek engine tidak bisa berjalan: {0}", "The engine check could not run: {0}");
            Add("ec_result", "Hujan: {0} · Cuaca: {1} · Parasut: {2} · DLC: {3} · Kamus: {4} · Error: {5}", "Rain: {0} · Weather: {1} · Parachute: {2} · Add-ons: {3} · Dictionaries: {4} · Errors: {5}");
            Add("ec_ok", "Semua aktif.", "All on.");
            Add("ec_on", "aktif", "on");
            Add("ec_notseen", "tidak terlihat", "not seen");
        }
    }
}
