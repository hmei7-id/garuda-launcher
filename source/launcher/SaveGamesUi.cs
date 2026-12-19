// Save Game page: the slots (caption, time, size; export, copy, move, note, delete), import from a zip or a folder,
// backups (back up now, restore). Logic in SaveGames.cs.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GarudaLauncher
{
    public sealed partial class MainWindow
    {
        private const int SaveSlotMax = 15;

        private static string HumanBytes(long b)
        {
            if (b >= 1L << 20) return (b / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
            return Math.Max(1, (int)Math.Round(b / 1024.0)).ToString(CultureInfo.InvariantCulture) + " KB";
        }

        private string SlotTitle(SaveSlot s)
        {
            return s.IsStory ? TF("sv_slot", s.Number.ToString("D2", CultureInfo.InvariantCulture)) : T("sv_other") + " · " + s.Name;
        }

        private string SlotCaption(SaveSlot s)
        {
            if (!string.IsNullOrEmpty(s.Caption)) return s.Caption;
            return string.IsNullOrEmpty(s.Display) ? s.Name : s.Display;
        }

        /// <summary>Runs a save change: refused while the game runs; errors go to the status bar; the page is rebuilt.</summary>
        private void SaveOp(Func<string> op)
        {
            if (IsProcessRunning() || SaveStore.GameRunning(_cfg.RunnerPath))
            {
                SetStatus(T("sv_busy"), Theme.AccentRed);
                MessageBox.Show(this, T("sv_busy"), "Garuda Launcher", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            try
            {
                string msg = op();
                if (!string.IsNullOrEmpty(msg)) SetStatus(msg, Theme.AccentGreen);
            }
            catch (Exception ex)
            {
                string m = TF("sv_failed", ex.Message);
                SetStatus(m, Theme.AccentRed);
                MessageBox.Show(this, m, "Garuda Launcher", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            SwitchTab("saves");
        }

        private static string ShortBackup(string dir) { return dir == null ? "-" : Path.GetFileName(dir); }

        /// <summary>A small themed dialog: a prompt and a combo box (choices) or a text box (choices null).</summary>
        private string AskDialog(string prompt, ComboOpt[] choices, string current)
        {
            var win = new Window
            {
                Owner = this, Title = "Garuda Launcher", Width = 460, SizeToContent = SizeToContent.Height,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, ResizeMode = ResizeMode.NoResize,
                WindowStyle = WindowStyle.ToolWindow, Background = Theme.BgPage, ShowInTaskbar = false
            };
            var sp = new StackPanel { Margin = new Thickness(18) };
            sp.Children.Add(new TextBlock { Text = prompt, Foreground = Theme.TextPri, FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) });
            string result = null;
            ComboBox cb = null;
            TextBox tb = null;
            if (choices != null)
            {
                cb = new ComboBox { Height = 32 };
                foreach (var o in choices) cb.Items.Add(o);
                cb.SelectedIndex = Math.Max(0, Array.FindIndex(choices, o => o.Value == current));
                sp.Children.Add(cb);
            }
            else
            {
                tb = new TextBox { Text = current ?? "", Height = 30, FontSize = 13, VerticalContentAlignment = VerticalAlignment.Center };
                sp.Children.Add(tb);
            }
            var btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
            var ok = MakeAccentBtn("✓  " + T("sv_ok"), Theme.BlueGrad(), "#FF38BDF8", 30, delegate
            {
                if (cb != null) { var o = cb.SelectedItem as ComboOpt; result = o == null ? null : o.Value; }
                else result = tb.Text;
                win.DialogResult = true;
            });
            ok.IsDefault = true;
            var cancel = MakeGhostBtn("✕  " + T("sv_cancel"), 30, delegate { win.DialogResult = false; });
            cancel.IsCancel = true;
            cancel.Margin = new Thickness(8, 0, 0, 0);
            btns.Children.Add(ok);
            btns.Children.Add(cancel);
            sp.Children.Add(btns);
            win.Content = sp;
            win.Loaded += delegate { if (tb != null) { tb.Focus(); tb.SelectAll(); } else cb.Focus(); };
            return win.ShowDialog() == true ? result : null;
        }

        /// <summary>Asks for a story slot number 0..15, listing what each holds; null when cancelled.</summary>
        private int? AskSlotNumber(List<SaveSlot> live, int preferred, int exclude)
        {
            var opts = new List<ComboOpt>();
            for (int n = 0; n <= SaveSlotMax; n++)
            {
                if (n == exclude) continue;
                var used = live.FirstOrDefault(s => s.Number == n);
                string nn = n.ToString("D2", CultureInfo.InvariantCulture);
                opts.Add(new ComboOpt(n.ToString(CultureInfo.InvariantCulture),
                    used != null ? TF("sv_slot_used", nn, SlotCaption(used)) : TF("sv_slot_free", nn)));
            }
            int pick = preferred;
            if (pick == exclude || pick < 0 || pick > SaveSlotMax)
            {
                var free = opts.FirstOrDefault(o => !live.Any(s => s.Number.ToString(CultureInfo.InvariantCulture) == o.Value));
                pick = int.Parse((free ?? opts[0]).Value, CultureInfo.InvariantCulture);
            }
            string got = AskDialog(T("sv_pick_slot"), opts.ToArray(), pick.ToString(CultureInfo.InvariantCulture));
            if (got == null) return null;
            int num = int.Parse(got, CultureInfo.InvariantCulture);
            var taken = live.FirstOrDefault(s => s.Number == num);
            if (taken != null && MessageBox.Show(this, TF("sv_overwrite", num.ToString("D2", CultureInfo.InvariantCulture), SlotCaption(taken)),
                    "Garuda Launcher", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return null;
            return num;
        }

        private void ImportFrom(string folder, string sourceLabel, string tempToDelete)
        {
            try
            {
                List<SaveSlot> found = SaveStore.FindSlots(folder);
                if (found.Count == 0)
                {
                    MessageBox.Show(this, T("sv_import_none"), "Garuda Launcher", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                List<SaveSlot> live = SaveStore.ListSlots();
                List<KeyValuePair<SaveSlot, string>> plan = new List<KeyValuePair<SaveSlot, string>>();
                if (found.Count == 1)
                {
                    SaveSlot one = found[0];
                    if (one.IsStory)
                    {
                        int? num = AskSlotNumber(live, one.Number, -1);
                        if (!num.HasValue) return;
                        plan.Add(new KeyValuePair<SaveSlot, string>(one, SaveStore.StoryName(num.Value)));
                    }
                    else plan.Add(new KeyValuePair<SaveSlot, string>(one, one.Name));
                }
                else
                {
                    var opts = new List<ComboOpt> { new ComboOpt("*", T("sv_import_all")) };
                    for (int i = 0; i < found.Count; i++)
                        opts.Add(new ComboOpt(i.ToString(CultureInfo.InvariantCulture), SlotTitle(found[i]) + " · " + SlotCaption(found[i])));
                    string got = AskDialog(TF("sv_import_pick", found.Count), opts.ToArray(), "*");
                    if (got == null) return;
                    if (got == "*")
                    {
                        var clash = found.Where(f => live.Any(l => l.Name == f.Name)).ToList();
                        if (clash.Count > 0 && MessageBox.Show(this,
                                TF("sv_overwrite", string.Join(", ", clash.Select(c => c.IsStory ? c.Number.ToString("D2", CultureInfo.InvariantCulture) : c.Name).ToArray()), "…"),
                                "Garuda Launcher", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                            return;
                        foreach (var f in found) plan.Add(new KeyValuePair<SaveSlot, string>(f, f.Name));
                    }
                    else
                    {
                        SaveSlot one = found[int.Parse(got, CultureInfo.InvariantCulture)];
                        if (one.IsStory)
                        {
                            int? num = AskSlotNumber(live, one.Number, -1);
                            if (!num.HasValue) return;
                            plan.Add(new KeyValuePair<SaveSlot, string>(one, SaveStore.StoryName(num.Value)));
                        }
                        else plan.Add(new KeyValuePair<SaveSlot, string>(one, one.Name));
                    }
                }
                SaveOp(delegate
                {
                    string bk = SaveStore.Backup("before-import");
                    foreach (var p in plan) SaveStore.WriteSlot(p.Key, p.Value);
                    return TF("sv_done_import", plan.Count, ShortBackup(bk));
                });
            }
            catch (Exception ex)
            {
                SetStatus(TF("sv_failed", ex.Message), Theme.AccentRed);
                MessageBox.Show(this, TF("sv_failed", ex.Message), "Garuda Launcher", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                if (tempToDelete != null) { try { Directory.Delete(tempToDelete, true); } catch { } }
            }
        }

        private static void OpenFolder(string dir)
        {
            try
            {
                Directory.CreateDirectory(dir);
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + dir + "\"") { UseShellExecute = true });
            }
            catch { }
        }

        private UIElement BuildSavesPage()
        {
            var wrap = new StackPanel();
            wrap.Children.Add(PageTitle(T("nav_saves")));
            wrap.Children.Add(PageSub(T("sv_sub")));

            // toolbar
            var bar = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
            Action actZip = delegate
            {
                using (var dlg = new System.Windows.Forms.OpenFileDialog())
                {
                    dlg.Filter = "Save zip (*.zip)|*.zip";
                    if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                    string tmp = null;
                    try { tmp = SaveStore.UnpackZip(dlg.FileName); }
                    catch (Exception ex)
                    {
                        SetStatus(TF("sv_failed", ex.Message), Theme.AccentRed);
                        MessageBox.Show(this, TF("sv_failed", ex.Message), "Garuda Launcher", MessageBoxButton.OK, MessageBoxImage.Error);
                        if (tmp != null) { try { Directory.Delete(tmp, true); } catch { } }
                        return;
                    }
                    ImportFrom(tmp, dlg.FileName, tmp);
                }
            };
            Action actDir = delegate
            {
                using (var dlg = new System.Windows.Forms.FolderBrowserDialog())
                {
                    if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                    ImportFrom(dlg.SelectedPath, dlg.SelectedPath, null);
                }
            };
            Action actBackup = delegate
            {
                SaveOp(delegate
                {
                    string bk = SaveStore.Backup("manual");
                    return bk == null ? T("sv_none") : TF("sv_done_backup", ShortBackup(bk));
                });
            };
            Action actOpen = delegate { OpenFolder(SaveStore.SavesRoot); };
            Action actOpenBk = delegate { OpenFolder(Paths.SaveBackupsDir); };
            Action actRefresh = delegate { SwitchTab("saves"); };

            var bZip = MakeAccentBtn("📥  " + T("sv_import_zip"), Theme.BlueGrad(), "#FF38BDF8", 32, actZip);
            var bDir = MakeGhostBtn("📂  " + T("sv_import_dir"), 32, actDir);
            var bBk = MakeGhostBtn("💾  " + T("sv_backup_now"), 32, actBackup);
            var bOpen = MakeGhostBtn("📂  " + T("sv_open_saves"), 32, actOpen);
            var bOpenBk = MakeGhostBtn("📂  " + T("sv_open_backups"), 32, actOpenBk);
            var bRef = MakeGhostBtn("↻  " + T("sv_refresh"), 32, actRefresh);
            Button[] tb = { bZip, bDir, bBk, bOpen, bOpenBk, bRef };
            Action[] ta = { actZip, actDir, actBackup, actOpen, actOpenBk, actRefresh };
            string[] tk = { "zip", "dir", "backup", "open", "openbk", "refresh" };
            for (int i = 0; i < tb.Length; i++)
            {
                tb[i].Margin = new Thickness(0, 0, 8, 8);
                bar.Children.Add(tb[i]);
                RegisterNavButton("saves:" + tk[i], tb[i], ta[i]);
            }
            wrap.Children.Add(bar);
            wrap.Children.Add(new TextBlock
            {
                Text = TF("sv_folder", SaveStore.SavesRoot), Foreground = Theme.TextMuted, FontSize = 11,
                FontFamily = new FontFamily("Consolas"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12)
            });

            // slots
            List<SaveSlot> slots;
            try { slots = SaveStore.ListSlots(); } catch { slots = new List<SaveSlot>(); }
            Dictionary<string, string> notes = SaveStore.ReadNotes();
            var slotCard = new StackPanel();
            slotCard.Children.Add(CardTitle(TF("sv_slots_hdr", slots.Count(s => s.IsStory))));
            if (slots.Count == 0)
                slotCard.Children.Add(new TextBlock { Text = T("sv_none"), Foreground = Theme.TextSec, FontSize = 12, TextWrapping = TextWrapping.Wrap });
            foreach (SaveSlot s0 in slots)
            {
                SaveSlot s = s0;
                var row = new Grid { Margin = new Thickness(0, 0, 0, 8) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var rowBg = new Border
                {
                    Background = Theme.B("#14FFFFFF"), BorderBrush = Theme.BorderCard, BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10), Padding = new Thickness(12, 9, 10, 9), Child = row
                };

                var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                var head = new WrapPanel();
                head.Children.Add(MakePill(SlotTitle(s), s.IsStory ? Theme.AccentCyan : Theme.TextSec, s.IsStory ? "#1A38BDF8" : "#14FFFFFF"));
                head.Children.Add(new TextBlock
                {
                    Text = SlotCaption(s), Foreground = Theme.TextPri, FontSize = 13.5, FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis
                });
                info.Children.Add(head);
                DateTime when = s.SavedUtc.HasValue ? s.SavedUtc.Value.ToLocalTime() : s.Modified;
                info.Children.Add(new TextBlock
                {
                    Text = TF("sv_saved_at", when.ToString("dd MMM yyyy HH:mm", CultureInfo.InvariantCulture)) + "  ·  " +
                           TF("sv_ver", s.Version, HumanBytes(s.Bytes)),
                    Foreground = Theme.TextSec, FontSize = 11.3, Margin = new Thickness(0, 4, 0, 0)
                });
                string note;
                if (notes.TryGetValue(s.Key, out note) && !string.IsNullOrEmpty(note))
                    info.Children.Add(new TextBlock
                    {
                        Text = "✏  " + note, Foreground = Theme.AccentAmber, FontSize = 11.3, TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 3, 0, 0)
                    });
                row.Children.Add(info);

                var acts = new WrapPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
                Action aExport = delegate
                {
                    using (var dlg = new System.Windows.Forms.SaveFileDialog())
                    {
                        dlg.Filter = "Save zip (*.zip)|*.zip";
                        string cap = new string(SlotCaption(s).Where(ch => char.IsLetterOrDigit(ch) || ch == ' ' || ch == '-').ToArray()).Trim();
                        dlg.FileName = "garuda-save-" + s.Name + (cap.Length > 0 ? "-" + cap.Replace(' ', '_') : "") + ".zip";
                        if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                        try
                        {
                            SaveStore.ExportSlot(s, dlg.FileName);
                            SetStatus(TF("sv_done_export", dlg.FileName), Theme.AccentGreen);
                        }
                        catch (Exception ex) { SetStatus(TF("sv_failed", ex.Message), Theme.AccentRed); }
                    }
                };
                Action aCopy = delegate
                {
                    int? num = AskSlotNumber(slots, -1, s.Number);
                    if (!num.HasValue) return;
                    SaveOp(delegate
                    {
                        string bk = SaveStore.Backup("before-copy");
                        SaveStore.WriteSlot(s, SaveStore.StoryName(num.Value));
                        return TF("sv_done_copy", s.Number.ToString("D2", CultureInfo.InvariantCulture), num.Value.ToString("D2", CultureInfo.InvariantCulture), ShortBackup(bk));
                    });
                };
                Action aMove = delegate
                {
                    int? num = AskSlotNumber(slots, -1, s.Number);
                    if (!num.HasValue) return;
                    SaveOp(delegate
                    {
                        string bk = SaveStore.Backup("before-move");
                        SaveStore.WriteSlot(s, SaveStore.StoryName(num.Value));
                        SaveStore.DeleteSlot(s);
                        string oldKey = s.Key;
                        string n;
                        if (notes.TryGetValue(oldKey, out n))
                        {
                            SaveStore.WriteNote(oldKey, "");
                            SaveStore.WriteNote(s.Profile + "/" + s.Title + "/" + SaveStore.StoryName(num.Value), n);
                        }
                        return TF("sv_done_move", s.Number.ToString("D2", CultureInfo.InvariantCulture), num.Value.ToString("D2", CultureInfo.InvariantCulture), ShortBackup(bk));
                    });
                };
                Action aNote = delegate
                {
                    string cur;
                    notes.TryGetValue(s.Key, out cur);
                    string got = AskDialog(T("sv_note_prompt") + "\n" + SlotTitle(s) + " · " + SlotCaption(s), null, cur ?? "");
                    if (got == null) return;
                    try { SaveStore.WriteNote(s.Key, got); SetStatus(T("sv_done_note"), Theme.AccentGreen); }
                    catch (Exception ex) { SetStatus(TF("sv_failed", ex.Message), Theme.AccentRed); }
                    SwitchTab("saves");
                };
                Action aDelete = delegate
                {
                    string label = s.IsStory ? s.Number.ToString("D2", CultureInfo.InvariantCulture) : s.Name;
                    if (MessageBox.Show(this, TF("sv_confirm_delete", label, SlotCaption(s)), "Garuda Launcher",
                            MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
                    SaveOp(delegate
                    {
                        string bk = SaveStore.Backup("before-delete");
                        SaveStore.DeleteSlot(s);
                        return TF("sv_done_delete", label, ShortBackup(bk));
                    });
                };
                var list = new List<KeyValuePair<Button, Action>>();
                list.Add(new KeyValuePair<Button, Action>(MakeSmallBtn("⬇  " + T("sv_export"), "#FF1E3A5F", aExport), aExport));
                if (s.IsStory)
                {
                    list.Add(new KeyValuePair<Button, Action>(MakeSmallBtn("📋  " + T("sv_copy"), "#FF1E293B", aCopy), aCopy));
                    list.Add(new KeyValuePair<Button, Action>(MakeSmallBtn("⇄  " + T("sv_move"), "#FF1E293B", aMove), aMove));
                }
                list.Add(new KeyValuePair<Button, Action>(MakeSmallBtn("✏  " + T("sv_note"), "#FF1E293B", aNote), aNote));
                if (s.IsStory)
                    list.Add(new KeyValuePair<Button, Action>(MakeSmallBtn("🗑  " + T("sv_delete"), "#FF5B1D24", aDelete), aDelete));
                string[] keys = { "export", "copy", "move", "note", "delete" };
                for (int i = 0; i < list.Count; i++)
                {
                    var b = list[i].Key;
                    b.Height = 28; b.FontSize = 11; b.Padding = new Thickness(9, 0, 9, 0); b.Margin = new Thickness(4, 2, 0, 2);
                    acts.Children.Add(b);
                    RegisterNavButton("saves:slot:" + s.Key + ":" + i.ToString(CultureInfo.InvariantCulture), b, list[i].Value);
                }
                Grid.SetColumn(acts, 1);
                row.Children.Add(acts);
                slotCard.Children.Add(rowBg);
            }
            wrap.Children.Add(MakeCard(slotCard, 16, 14));

            // backups
            List<SaveBackupInfo> backups;
            int backupTotal = 0;
            try { backups = SaveStore.ListBackups(12, out backupTotal); } catch { backups = new List<SaveBackupInfo>(); }
            var bkCard = new StackPanel();
            bkCard.Children.Add(CardTitle(TF("sv_backups_hdr", backupTotal)));
            if (backups.Count == 0)
                bkCard.Children.Add(new TextBlock { Text = T("sv_backups_none"), Foreground = Theme.TextSec, FontSize = 12 });
            foreach (SaveBackupInfo b0 in backups)
            {
                SaveBackupInfo b = b0;
                var row = new Grid { Margin = new Thickness(0, 0, 0, 6) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                info.Children.Add(new TextBlock { Text = b.Name, Foreground = Theme.TextPri, FontSize = 12, FontFamily = new FontFamily("Consolas"), TextTrimming = TextTrimming.CharacterEllipsis });
                info.Children.Add(new TextBlock
                {
                    Text = TF("sv_backup_line", b.Slots, b.When.ToString("dd MMM yyyy HH:mm", CultureInfo.InvariantCulture)) +
                           (string.IsNullOrEmpty(b.Reason) ? "" : "  ·  " + b.Reason),
                    Foreground = Theme.TextSec, FontSize = 11
                });
                row.Children.Add(info);
                var acts = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
                Action aRestore = delegate
                {
                    if (MessageBox.Show(this, TF("sv_confirm_restore", b.Name), "Garuda Launcher", MessageBoxButton.YesNo,
                            MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
                    SaveOp(delegate { SaveStore.Restore(b); return TF("sv_done_restore", b.Name); });
                };
                Action aOpenB = delegate { OpenFolder(b.Dir); };
                var br = MakeSmallBtn("↺  " + T("sv_restore"), "#FF1E3A5F", aRestore);
                var bo = MakeSmallBtn("📂  " + T("sv_open"), "#FF1E293B", aOpenB);
                foreach (var x in new[] { br, bo }) { x.Height = 26; x.FontSize = 11; x.Padding = new Thickness(9, 0, 9, 0); x.Margin = new Thickness(4, 2, 0, 2); acts.Children.Add(x); }
                RegisterNavButton("saves:bk:restore:" + b.Name, br, aRestore);
                RegisterNavButton("saves:bk:open:" + b.Name, bo, aOpenB);
                Grid.SetColumn(acts, 1);
                row.Children.Add(acts);
                bkCard.Children.Add(row);
            }
            wrap.Children.Add(MakeCard(bkCard, 16, 14));

            // what "edit" can mean here
            var ed = new StackPanel();
            ed.Children.Add(CardTitle("ℹ  " + T("sv_edit_hdr")));
            ed.Children.Add(new TextBlock { Text = T("sv_edit_info"), Foreground = Theme.TextSec, FontSize = 11.8, TextWrapping = TextWrapping.Wrap });
            wrap.Children.Add(MakeCard(ed, 16, 0));
            return wrap;
        }
    }
}
