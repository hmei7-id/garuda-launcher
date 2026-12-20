// Update card (Backup & Tools page) and the check at launcher start. Logic in Updater.cs.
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
        private UpdateInfo _update;          // latest release seen this session
        private string _updateState = "";    // "", checking, latest, available, downloading, installing, error
        private string _updateDetail = "";
        private bool _updateBusy;
        private bool _updateManual;          // the Home button asked: report the result in the status bar

        /// <summary>At launcher start (after the window shows): check GitHub; the release package installs a newer
        /// release by itself when the game is not running, then starts again.</summary>
        private void StartUpdateCheck(bool screenshotMode)
        {
            Updater.CleanupAfterUpdate();
            if (screenshotMode || !Updater.CheckEnabled) return;
            RunUpdate(Updater.CanSelfUpdate && Updater.AutoInstall, 4000);
        }

        private void ShowInstalledUpdateNotes()
        {
            if (!Updater.CanSelfUpdate) return;
            var state = Updater.ReadState();
            string installed, seen;
            if (!state.TryGetValue("installed", out installed) || installed != Updater.Version) return;
            if (state.TryGetValue("seen_notes", out seen) && seen == installed) return;

            string notes = "";
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CHANGELOG.md");
                var section = File.ReadLines(path)
                    .SkipWhile(line => !line.StartsWith("## [" + installed + "]", StringComparison.Ordinal))
                    .Skip(1).TakeWhile(line => !line.StartsWith("## ", StringComparison.Ordinal));
                notes = Updater.NotesSummary(new UpdateInfo { Notes = string.Join("\n", section) }, 12);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }

            Updater.WriteState("seen_notes", installed);
            string message = TF("upd_installed", installed);
            if (notes.Length > 0) message += "\n\n" + notes;
            MessageBox.Show(this, message, T("upd_hdr"), MessageBoxButton.OK, MessageBoxImage.Information);
        }

        /// <summary>Checks GitHub and, with <paramref name="install"/>, downloads + installs a newer release.</summary>
        private void RunUpdate(bool install, int delayMs)
        {
            if (_updateBusy) return;
            _updateBusy = true;
            var t = new Thread(delegate()
            {
                try
                {
                    if (delayMs > 0) Thread.Sleep(delayMs);
                    UiUpdate("checking", "");
                    string err;
                    var u = Updater.FetchLatest(out err);
                    if (u == null) { UiUpdate("error", err); return; }
                    _update = u;
                    if (!Updater.IsNewer(u)) { UiUpdate("latest", ""); return; }
                    UiUpdate("available", "");
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        AppendConsoleLog("sys", "[Update] " + TF("upd_available", u.Version));
                        SetStatus(TF("upd_available", u.Version), Theme.AccentAmber);
                    }));
                    if (!install || !Updater.CanSelfUpdate) return;
                    bool manualInstall = delayMs == 0;   // the Update button, not the check at start
                    if (!manualInstall && u.Version == Updater.SkippedVersion) { UiUpdate("available", T("upd_skipped")); return; }
                    if (IsProcessRunning() || Updater.EngineRunning()) { UiUpdate("available", T("upd_wait_game")); return; }
                    if (!Updater.CanWriteInstall())
                    {
                        // Program Files and other protected folders: one UAC prompt, the elevated copy installs, this
                        // (not elevated) launcher starts the new one.
                        if (!manualInstall) { UiUpdate("available", T("upd_need_admin")); return; }
                        UiUpdate("installing", "");
                        Dispatcher.Invoke(new Action(delegate { CoreServices.SaveConfig(_cfg, _padLayout); }));
                        int rc = Updater.RunElevated("--update-apply", 20 * 60 * 1000);
                        if (rc != 0) { UiUpdate("error", T(rc == -1 ? "upd_admin_refused" : "upd_admin_failed")); return; }
                        Dispatcher.Invoke(new Action(delegate
                        {
                            AppendConsoleLog("sys", "[Update] " + TF("upd_installed", u.Version));
                            Updater.Relaunch();
                            Application.Current.Shutdown();
                        }));
                        return;
                    }

                    string zip = Updater.Download(u, delegate(long done, long total)
                    {
                        string pct = total > 0 ? (done * 100 / total).ToString() + "%" : (done / 1048576).ToString() + " MB";
                        UiUpdate("downloading", pct);
                    }, out err);
                    if (zip == null) { UiUpdate("error", err); return; }
                    string pkg = TF(u.Small ? "upd_pkg_small" : "upd_pkg_full",
                        (u.DownloadBytes / 1048576.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture),
                        u.ChangedFiles >= 0 ? u.ChangedFiles.ToString() : "?");
                    Dispatcher.BeginInvoke(new Action(delegate { AppendConsoleLog("sys", "[Update] " + T("upd_sig_ok") + " " + pkg); }));

                    Dispatcher.Invoke(new Action(delegate
                    {
                        if (IsProcessRunning() || Updater.EngineRunning()) { SetUpdate("available", T("upd_wait_game")); return; }
                        SetUpdate("installing", "");
                        CoreServices.SaveConfig(_cfg, _padLayout);
                        string fail = Updater.Install(zip, u.Version);
                        if (fail != null)
                        {
                            SetUpdate("error", fail);
                            AppendConsoleLog("sys", "[Update] " + TF("upd_failed", fail));
                            return;
                        }
                        string done = TF("upd_installed", u.Version) + (u.EngineChanged ? " " + T("upd_engine_note") : "");
                        AppendConsoleLog("sys", "[Update] " + done);
                        SetStatus(done, Theme.AccentGreen);
                        if (u.EngineChanged) Updater.WriteState("engine_note", u.Version);
                        Updater.Relaunch();
                        Application.Current.Shutdown();
                    }));
                }
                catch (Exception ex) { UiUpdate("error", ex.Message); }
                finally { _updateBusy = false; }
            });
            t.IsBackground = true;
            t.Start();
        }

        /// <summary>Back to the version kept before the last update (asks first; one UAC prompt if the folder is protected).</summary>
        private void DoRollback(string version)
        {
            if (_updateBusy) return;
            if (IsProcessRunning() || Updater.EngineRunning()) { SetStatus(T("upd_wait_game"), Theme.AccentAmber); return; }
            if (MessageBox.Show(this, TF("upd_rollback_confirm", version, Updater.Version), "Garuda Launcher",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            CoreServices.SaveConfig(_cfg, _padLayout);
            string fail;
            if (Updater.CanWriteInstall()) fail = Updater.RollbackNow();
            else
            {
                int rc = Updater.RunElevated("--update-rollback", 10 * 60 * 1000);
                fail = rc == 0 ? null : T(rc == -1 ? "upd_admin_refused" : "upd_admin_failed");
            }
            if (fail != null)
            {
                SetUpdate("error", fail);
                AppendConsoleLog("sys", "[Update] " + TF("upd_failed", fail));
                return;
            }
            AppendConsoleLog("sys", "[Update] " + TF("upd_rolled_back", version));
            Updater.Relaunch();
            Application.Current.Shutdown();
        }

        private void UiUpdate(string state, string detail)
        {
            try { Dispatcher.BeginInvoke(new Action(delegate { SetUpdate(state, detail); })); } catch { }
        }

        private void SetUpdate(string state, string detail)
        {
            _updateState = state;
            _updateDetail = detail ?? "";
            if (_updateManual && (state == "latest" || state == "available" || state == "error"))
            {
                _updateManual = false;
                SetStatus(UpdateLineText(), state == "latest" ? Theme.AccentGreen : Theme.AccentAmber);
                if (_activeTab == "home" && state != "available") SwitchTab("home");
            }
            if (_activeTab == "home" && state == "available") SwitchTab("home");
            if (_activeTab == "tools" && state != "downloading") SwitchTab("tools");
            else if (_updateLine != null) _updateLine.Text = UpdateLineText();
        }

        private TextBlock _updateLine;

        private string UpdateLineText()
        {
            string latest = _update != null ? _update.Version : Updater.LastSeenLatest;
            switch (_updateState)
            {
                case "checking": return T("upd_checking");
                case "latest": return TF("upd_latest", Updater.CurrentVersion);
                case "available": return TF("upd_available", latest) + (_updateDetail.Length > 0 ? "  (" + _updateDetail + ")" : "");
                case "downloading": return TF("upd_downloading", latest, _updateDetail);
                case "installing": return T("upd_installing");
                case "error": return TF("upd_error", _updateDetail);
                default:
                    return string.IsNullOrEmpty(Updater.LastChecked) ? T("upd_never") : TF("upd_last", Updater.LastChecked, latest);
            }
        }

        /// <summary>The update card on the Backup &amp; Tools page.</summary>
        private UIElement BuildUpdateCard()
        {
            var p = new StackPanel();
            p.Children.Add(CardTitle("⬇  " + T("upd_hdr")));
            p.Children.Add(new TextBlock
            {
                Text = TF("upd_sub", Updater.Repo), Foreground = Theme.TextSec, FontSize = 11.4, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, -4, 0, 10)
            });

            var g = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Action<string, string, Brush> row = delegate(string k, string v, Brush fg)
            {
                int r = g.RowDefinitions.Count;
                g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var a = new TextBlock { Text = k, Foreground = Theme.TextMuted, FontSize = 11.6, Margin = new Thickness(0, 2, 0, 2) };
                var b = new TextBlock { Text = v, Foreground = fg, FontSize = 11.6, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 2) };
                Grid.SetRow(a, r); Grid.SetRow(b, r); Grid.SetColumn(b, 1);
                g.Children.Add(a); g.Children.Add(b);
            };
            row(T("upd_installed_lbl"), Updater.CurrentVersion + (Updater.CanSelfUpdate ? "" : "  (" + T("upd_dev_build") + ")"), Theme.TextPri);
            bool newer = _update != null && Updater.IsNewer(_update);
            string latest = _update != null ? _update.Version : (Updater.LastSeenLatest.Length > 0 ? Updater.LastSeenLatest : "—");
            row(T("upd_latest_lbl"), latest, newer ? (Brush)Theme.AccentAmber : Theme.TextPri);
            p.Children.Add(g);

            _updateLine = new TextBlock
            {
                Text = UpdateLineText(), FontSize = 11.6, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10),
                Foreground = _updateState == "error" ? Theme.AccentAmber : (newer ? Theme.AccentAmber : Theme.AccentGreen)
            };
            p.Children.Add(_updateLine);

            if (newer)
            {
                string notes = Updater.NotesSummary(_update, 6);
                if (notes.Length > 0)
                    p.Children.Add(new TextBlock { Text = notes, Foreground = Theme.TextSec, FontSize = 11.2, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) });
            }

            var btns = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
            Action actCheck = delegate { RunUpdate(false, 0); };
            var bCheck = MakeGhostBtn("↻  " + T("upd_btn_check"), 32, actCheck);
            bCheck.Margin = new Thickness(0, 0, 6, 6); btns.Children.Add(bCheck);
            RegisterNavButton("tools:upd_check", bCheck, actCheck);
            if (newer && Updater.CanSelfUpdate)
            {
                Action actNow = delegate { RunUpdate(true, 0); };
                var bNow = MakeAccentBtn("⬇  " + T("upd_btn_now"), Theme.PlayGrad(), "#FFFB7185", 32, actNow);
                bNow.Margin = new Thickness(0, 0, 6, 6); btns.Children.Add(bNow);
                RegisterNavButton("tools:upd_now", bNow, actNow);
            }
            string rbv = Updater.RollbackVersion;
            if (Updater.CanSelfUpdate && rbv.Length > 0)
            {
                Action actRb = delegate { DoRollback(rbv); };
                var bRb = MakeGhostBtn("\u21BA  " + TF("upd_btn_rollback", rbv), 32, actRb);
                bRb.Margin = new Thickness(0, 0, 6, 6); btns.Children.Add(bRb);
                RegisterNavButton("tools:upd_rollback", bRb, actRb);
            }
            string page = _update != null && newer ? _update.HtmlUrl : Updater.ReleasesPage;
            Action actPage = delegate { try { Process.Start(new ProcessStartInfo(page) { UseShellExecute = true }); } catch { } };
            var bPage = MakeGhostBtn("📄  " + T("upd_btn_page"), 32, actPage);
            bPage.Margin = new Thickness(0, 0, 6, 6); btns.Children.Add(bPage);
            RegisterNavButton("tools:upd_page", bPage, actPage);
            p.Children.Add(btns);

            var chkCheck = MakeToggle(Updater.CheckEnabled, delegate(bool b) { Updater.CheckEnabled = b; });
            RegisterNavCheck("tools:upd_auto_check", chkCheck);
            p.Children.Add(MakeSettingRow(T("upd_auto_check"), T("upd_auto_check_h"), chkCheck));
            if (Updater.CanSelfUpdate)
            {
                var chkInst = MakeToggle(Updater.AutoInstall, delegate(bool b) { Updater.AutoInstall = b; });
                RegisterNavCheck("tools:upd_auto_install", chkInst);
                p.Children.Add(MakeSettingRow(T("upd_auto_install"), T("upd_auto_install_h"), chkInst));
            }
            else
            {
                p.Children.Add(new TextBlock { Text = T("upd_dev_note"), Foreground = Theme.TextMuted, FontSize = 11, TextWrapping = TextWrapping.Wrap });
            }
            return MakeCard(p, 16, 0);
        }
    }

    public static partial class Strings
    {
        private static void AddUpdaterStrings()
        {
            Add("upd_hdr", "Update Launcher", "Launcher Update");
            Add("upd_sub", "Launcher memeriksa rilis terbaru di github.com/{0} setiap kali dibuka. Paket rilis memasang update sendiri: hanya rilis yang bertanda tangan digital kunci rilis Garuda yang dipasang, dan zip dicek SHA-256. Jika engine tidak berubah, yang diunduh hanya paket kecil launcher. Save, cache shader, dan setting mod tidak disentuh.",
                "The launcher checks the latest release on github.com/{0} each time it opens. The release package installs updates itself: only releases signed with the Garuda release key are installed, and the zip is checked by SHA-256. When the engine did not change only the small launcher package is downloaded. Saves, the shader cache and mod settings are left alone.");
            Add("upd_sig_ok", "Tanda tangan rilis valid.", "Release signature valid.");
            Add("upd_btn_rollback", "Kembali ke {0}", "Back to {0}");
            Add("upd_rollback_confirm", "Kembalikan launcher, engine, dan mod ke versi {0} (sebelum update ke {1})?\n\nSave, cache shader, dan setting Anda tidak disentuh. Versi {1} tidak akan dipasang otomatis lagi; tombol Update tetap bisa memasangnya.",
                "Return the launcher, engine and mods to version {0} (before the update to {1})?\n\nSaves, the shader cache and your settings are left alone. Version {1} will not be installed by itself again; the Update button can still install it.");
            Add("upd_rolled_back", "Kembali ke versi {0}. Launcher dibuka ulang.", "Back to version {0}. The launcher restarts.");
            Add("upd_skipped", "Anda kembali dari versi ini: tidak dipasang otomatis, tekan Update untuk memasangnya", "you rolled back from this version: not installed by itself, press Update to install it");
            Add("upd_need_admin", "folder launcher terproteksi (mis. Program Files): tekan Update, lalu izinkan Administrator", "the launcher folder is protected (e.g. Program Files): press Update, then allow Administrator");
            Add("upd_admin_refused", "izin Administrator ditolak atau dibatalkan; tidak ada yang diubah", "Administrator permission was refused or cancelled; nothing was changed");
            Add("upd_admin_failed", "update sebagai Administrator gagal; lihat Konsol", "the update as Administrator failed; see the Console");
            Add("upd_pkg_small", "Paket kecil (launcher saja): {0} MB, {1} file berubah.", "Small package (launcher only): {0} MB, {1} files changed.");
            Add("upd_pkg_full", "Paket penuh: {0} MB, {1} file berubah.", "Full package: {0} MB, {1} files changed.");
            Add("upd_engine_note", "Engine ikut diperbarui: loading pertama bisa sedikit lebih lama. Jika penerjemah shader-nya berubah, shader dikompilasi ulang sekali (bisa 15-25 menit); catatan rilis menyebutkannya.", "The engine was updated too: the first load can take a little longer. If its shader translator changed, shaders are compiled again once (up to 15-25 min); the release notes say so.");
            Add("upd_installed_lbl", "Versi terpasang", "Installed version");
            Add("upd_latest_lbl", "Terbaru di GitHub", "Latest on GitHub");
            Add("upd_dev_build", "build developer", "developer build");
            Add("upd_checking", "Memeriksa update di GitHub...", "Checking GitHub for updates...");
            Add("upd_latest", "Sudah versi terbaru ({0}).", "Up to date ({0}).");
            Add("upd_available", "Update {0} tersedia.", "Update {0} is available.");
            Add("upd_downloading", "Mengunduh update {0}... {1}", "Downloading update {0}... {1}");
            Add("upd_installing", "Memasang update... launcher akan dibuka ulang.", "Installing the update... the launcher will restart.");
            Add("upd_installed", "Update {0} terpasang.", "Update {0} installed.");
            Add("upd_failed", "Update gagal: {0}", "Update failed: {0}");
            Add("upd_error", "Tidak bisa memeriksa / memasang update: {0}", "Could not check / install the update: {0}");
            Add("upd_never", "Belum pernah diperiksa.", "Never checked.");
            Add("upd_last", "Terakhir diperiksa {0} (terbaru: {1}).", "Last checked {0} (latest: {1}).");
            Add("upd_wait_game", "dipasang setelah game ditutup", "installed after the game closes");
            Add("upd_btn_check", "Cek Update", "Check for Updates");
            Add("upd_home_available", "Update {0} Tersedia", "Update {0} Available");
            Add("upd_btn_now", "Update Sekarang", "Update Now");
            Add("upd_btn_page", "Halaman Rilis", "Release Page");
            Add("upd_auto_check", "Cek update saat launcher dibuka", "Check for updates when the launcher opens");
            Add("upd_auto_check_h", "Satu permintaan kecil ke GitHub setiap launcher dibuka.", "One small request to GitHub each time the launcher opens.");
            Add("upd_auto_install", "Pasang update otomatis", "Install updates automatically");
            Add("upd_auto_install_h", "Jika ada versi baru dan game tidak berjalan: unduh, verifikasi, pasang, lalu buka ulang launcher.", "When a new version exists and the game is not running: download, verify, install and restart the launcher.");
            Add("upd_dev_note", "Ini instalasi developer: update hanya diberitahukan. Paket rilis dari GitHub yang memasang update sendiri.", "This is a developer install: updates are only reported. The release package from GitHub installs updates itself.");
        }
    }
}
