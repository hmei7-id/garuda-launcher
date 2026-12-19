// Save Game page logic: lists the title's save slots and copies, moves, imports, exports, deletes and restores them.
//
// The engine's own layout (VODKA crates/larp-hle/src/modules/xgamesave/layout.rs, mirrored read-only by VODKA's
// launcher save_import.rs):
//   <DataDir>\7952987A\saves\<profile>\<title>\<container>\v<N>\{0,1,..., blobs, manifest}
//   <container> = file_name(name) cut to 100 chars + "~" + FNV-1a 64 of the exact name (16 hex digits)
//   manifest    = length-prefixed (u32 LE) UTF-8 strings: container name, display name, then each blob name
//   blobs       = u32 LE blob count, committed before the manifest; blob i is the file "i"
// The newest v<N> whose manifest is complete is the slot's current version. The game names its story slots SARC0000,
// SARC0001, ...; blob "1" is the slot's header: u32 version (6), u32, 8 bytes, u32 unix time (UTC) at 0x10, then the
// slot's caption as UTF-16 from 0x24 (the mission's name, "(Simpan Otomatis) ..." for the autosave). Blob "0" is the
// game's own packed save (entropy 8.0): its contents (money, progress) are not editable here.
//
// Safety: every change first copies the whole saves folder to save-backups\ (MANIFEST.sha256 beside it), refuses
// while the game runs, writes a new slot as v1 with blobs, count and manifest last (the engine's commit order) and
// replaces the saves folder on restore by two renames.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace GarudaLauncher
{
    public sealed class SaveSlot
    {
        public string Profile;      // folder under saves\ (the user)
        public string Title;        // folder under the profile (the title's storage id)
        public string Name;         // container name, e.g. SARC0001
        public string Dir;          // the container folder
        public string VersionDir;   // its current v<N>
        public int Version;
        public int Number = -1;     // 1 for SARC0001; -1 for other containers
        public string Caption = ""; // from the header blob
        public DateTime? SavedUtc;  // from the header blob
        public DateTime Modified;   // the manifest's time
        public long Bytes;
        public List<string> Blobs = new List<string>();
        public string Display = "";

        public string Key { get { return Profile + "/" + Title + "/" + Name; } }
        public bool IsStory { get { return Number >= 0; } }
    }

    public sealed class SaveBackupInfo
    {
        public string Dir;
        public string Name;
        public DateTime When;
        public string Reason = "";
        public int Slots;
    }

    public static class SaveStore
    {
        public const string TitleId = "7952987A";
        public const string DefaultProfile = "0009000000000001";
        public const string DefaultTitle = "00000000-0000-0000-0000-00007952987a";
        const long Quota = 256L << 20;   // the engine's per user and title limit

        public static string SavesRoot { get { return Path.Combine(Paths.DataDir, Path.Combine(TitleId, "saves")); } }
        public static string NotesFile { get { return Path.Combine(Paths.GarudaAppData, "save-notes.txt"); } }

        // ---- layout ---------------------------------------------------------------------------------------------
        public static string FileNameOf(string name)
        {
            var sb = new StringBuilder();
            foreach (byte b in Encoding.UTF8.GetBytes(name))
            {
                bool keep = (b >= 'A' && b <= 'Z') || (b >= 'a' && b <= 'z') || (b >= '0' && b <= '9') || b == '-' || b == '_';
                if (keep) sb.Append((char)b); else sb.Append('%').Append(b.ToString("X2", CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        public static string ContainerFolderName(string name)
        {
            ulong h = 0xcbf29ce484222325UL;
            foreach (byte b in Encoding.UTF8.GetBytes(name))
            {
                h ^= b;
                h = unchecked(h * 0x100000001b3UL);
            }
            string readable = FileNameOf(name);
            if (readable.Length > 100) readable = readable.Substring(0, 100);
            return readable + "~" + h.ToString("x16", CultureInfo.InvariantCulture);
        }

        public static string StoryName(int number)
        {
            return "SARC" + number.ToString("D4", CultureInfo.InvariantCulture);
        }

        static bool IsLinked(string path)
        {
            try { return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0; }
            catch { return true; }
        }

        static List<string> ParseManifest(byte[] bytes)
        {
            var list = new List<string>();
            int i = 0;
            while (i < bytes.Length)
            {
                if (i + 4 > bytes.Length) return null;
                int len = BitConverter.ToInt32(bytes, i);
                i += 4;
                if (len < 0 || i + len > bytes.Length) return null;
                try { list.Add(new UTF8Encoding(false, true).GetString(bytes, i, len)); }
                catch { return null; }
                i += len;
            }
            return list.Count >= 2 ? list : null;
        }

        static byte[] BuildManifest(string name, string display, IList<string> blobs)
        {
            using (var ms = new MemoryStream())
            {
                var all = new List<string> { name, display };
                all.AddRange(blobs);
                foreach (string s in all)
                {
                    byte[] b = Encoding.UTF8.GetBytes(s);
                    ms.Write(BitConverter.GetBytes(b.Length), 0, 4);
                    ms.Write(b, 0, b.Length);
                }
                return ms.ToArray();
            }
        }

        static int VersionNumber(string folder)
        {
            if (folder.Length < 2 || folder[0] != 'v' || folder[1] == '0') return -1;
            int n;
            for (int i = 1; i < folder.Length; i++) if (folder[i] < '0' || folder[i] > '9') return -1;
            return int.TryParse(folder.Substring(1), NumberStyles.None, CultureInfo.InvariantCulture, out n) ? n : -1;
        }

        /// <summary>The newest complete version of a container folder, filled into a slot; null when none is.</summary>
        public static SaveSlot ReadContainer(string dir, bool checkName)
        {
            if (!Directory.Exists(dir) || IsLinked(dir)) return null;
            var versions = new List<KeyValuePair<int, string>>();
            foreach (string v in Directory.GetDirectories(dir))
            {
                int n = VersionNumber(Path.GetFileName(v));
                if (n > 0) versions.Add(new KeyValuePair<int, string>(n, v));
            }
            foreach (var kv in versions.OrderByDescending(k => k.Key))
            {
                string vdir = kv.Value;
                if (IsLinked(vdir)) return null;
                string mf = Path.Combine(vdir, "manifest");
                if (!File.Exists(mf)) continue;
                List<string> fields = ParseManifest(File.ReadAllBytes(mf));
                if (fields == null) continue;
                int blobCount = fields.Count - 2;
                string countFile = Path.Combine(vdir, "blobs");
                if (File.Exists(countFile))
                {
                    byte[] c = File.ReadAllBytes(countFile);
                    if (c.Length != 4 || BitConverter.ToInt32(c, 0) != blobCount) continue;
                }
                if (checkName && !string.Equals(Path.GetFileName(dir), ContainerFolderName(fields[0]), StringComparison.OrdinalIgnoreCase))
                    continue;
                long bytes = 0;
                bool complete = true;
                for (int b = 0; b < blobCount; b++)
                {
                    string bf = Path.Combine(vdir, b.ToString(CultureInfo.InvariantCulture));
                    if (!File.Exists(bf) || IsLinked(bf)) { complete = false; break; }
                    bytes += new FileInfo(bf).Length;
                }
                if (!complete) continue;
                var s = new SaveSlot
                {
                    Name = fields[0], Display = fields[1], Dir = dir, VersionDir = vdir, Version = kv.Key,
                    Bytes = bytes, Modified = File.GetLastWriteTime(mf)
                };
                s.Blobs.AddRange(fields.Skip(2));
                int num;
                if (s.Name.Length == 8 && s.Name.StartsWith("SARC", StringComparison.Ordinal) &&
                    int.TryParse(s.Name.Substring(4), NumberStyles.None, CultureInfo.InvariantCulture, out num))
                    s.Number = num;
                if (s.IsStory) ReadHeader(s);   // other containers (Player, settings) use other headers
                return s;
            }
            return null;
        }

        static void ReadHeader(SaveSlot s)
        {
            try
            {
                string hf = Path.Combine(s.VersionDir, "1");
                if (!File.Exists(hf) || new FileInfo(hf).Length > 4096) return;
                byte[] h = File.ReadAllBytes(hf);
                if (h.Length < 0x26) return;
                uint unix = BitConverter.ToUInt32(h, 0x10);
                if (unix > 1500000000u && unix < 4000000000u)
                    s.SavedUtc = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(unix);
                int end = 0x24;
                while (end + 1 < h.Length && (h[end] != 0 || h[end + 1] != 0)) end += 2;
                if (end > 0x24) s.Caption = Encoding.Unicode.GetString(h, 0x24, end - 0x24).Trim();
            }
            catch { }
        }

        /// <summary>Every slot under a saves root (profile\title\container).</summary>
        public static List<SaveSlot> ListSlots(string root)
        {
            var list = new List<SaveSlot>();
            if (!Directory.Exists(root)) return list;
            foreach (string prof in Directory.GetDirectories(root))
            {
                if (IsLinked(prof)) continue;
                foreach (string title in Directory.GetDirectories(prof))
                {
                    if (IsLinked(title)) continue;
                    foreach (string c in Directory.GetDirectories(title))
                    {
                        if (Path.GetFileName(c).IndexOf('~') < 0) continue;
                        SaveSlot s;
                        try { s = ReadContainer(c, true); } catch { s = null; }
                        if (s == null) continue;
                        s.Profile = Path.GetFileName(prof);
                        s.Title = Path.GetFileName(title);
                        list.Add(s);
                    }
                }
            }
            return list.OrderBy(s => s.IsStory ? 0 : 1).ThenBy(s => s.Number).ThenBy(s => s.Name, StringComparer.Ordinal).ToList();
        }

        public static List<SaveSlot> ListSlots() { return ListSlots(SavesRoot); }

        /// <summary>The folder story slots are written to: the existing profile\title, else the default pair.</summary>
        public static string TargetTitleDir(out string profile, out string title)
        {
            profile = DefaultProfile;
            title = DefaultTitle;
            var have = ListSlots().Where(s => s.IsStory).ToList();
            if (have.Count > 0)
            {
                var top = have.GroupBy(s => s.Profile + "\n" + s.Title).OrderByDescending(g => g.Count()).First().First();
                profile = top.Profile;
                title = top.Title;
            }
            else if (Directory.Exists(SavesRoot))
            {
                string p = Directory.GetDirectories(SavesRoot).FirstOrDefault();
                if (p != null)
                {
                    profile = Path.GetFileName(p);
                    string t = Directory.GetDirectories(p).FirstOrDefault();
                    if (t != null) title = Path.GetFileName(t);
                }
            }
            return Path.Combine(SavesRoot, Path.Combine(profile, title));
        }

        // ---- the game running -----------------------------------------------------------------------------------
        public static bool GameRunning(string runner)
        {
            var names = new List<string> { "garuda", "larp", "vodka" };
            try
            {
                if (!string.IsNullOrEmpty(runner)) names.Add(Path.GetFileNameWithoutExtension(runner));
            }
            catch { }
            foreach (string n in names.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (n.IndexOf("launcher", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                Process[] ps = null;
                try { ps = Process.GetProcessesByName(n); } catch { }
                if (ps == null) continue;
                bool any = ps.Length > 0;
                foreach (var p in ps) p.Dispose();
                if (any) return true;
            }
            return false;
        }

        // ---- backups --------------------------------------------------------------------------------------------
        /// <summary>Copies the whole saves folder to save-backups\saves-&lt;time&gt;-&lt;reason&gt;; returns the backup folder, or
        /// null when there is nothing to back up.</summary>
        public static string Backup(string reason)
        {
            string src = SavesRoot;
            if (!Directory.Exists(src) || Directory.GetFiles(src, "*", SearchOption.AllDirectories).Length == 0) return null;
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string tag = new string((reason ?? "manual").Where(ch => char.IsLetterOrDigit(ch) || ch == '-').ToArray());
            if (tag.Length == 0) tag = "manual";
            string dst = Path.Combine(Paths.SaveBackupsDir, "saves-" + stamp + "-" + tag);
            for (int i = 2; Directory.Exists(dst); i++) dst = Path.Combine(Paths.SaveBackupsDir, "saves-" + stamp + "-" + tag + "-" + i);
            string savesDst = Path.Combine(dst, Path.Combine(TitleId, "saves"));
            CopyTree(src, savesDst);
            var manifest = new List<string>();
            using (var sha = SHA256.Create())
            {
                foreach (string f in Directory.GetFiles(savesDst, "*", SearchOption.AllDirectories))
                {
                    string rel = f.Substring(dst.Length).TrimStart('\\', '/');
                    using (var fs = File.OpenRead(f))
                        manifest.Add(BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "") + "  " + rel);
                }
            }
            File.WriteAllLines(Path.Combine(dst, "MANIFEST.sha256"), manifest.ToArray(), Encoding.ASCII);
            File.WriteAllText(Path.Combine(dst, "REASON.txt"), (reason ?? "manual") + "\r\n" + src + "\r\n", Paths.Utf8NoBom);
            PruneBackups(dst);
            return dst;
        }

        /// <summary>The user's rule (2026-12-19): keep only the newest save backup. Removes every other folder and file
        /// in save-backups\ once `keep` is verified complete (its MANIFEST.sha256 matches its files).</summary>
        public static int PruneBackups(string keep)
        {
            int removed = 0;
            try
            {
                if (string.IsNullOrEmpty(keep) || !Directory.Exists(keep) || !VerifyBackup(keep)) return 0;
                string dir = Paths.SaveBackupsDir;
                string keepFull = Path.GetFullPath(keep).TrimEnd('\\');
                foreach (string d in Directory.GetDirectories(dir))
                {
                    if (string.Equals(Path.GetFullPath(d).TrimEnd('\\'), keepFull, StringComparison.OrdinalIgnoreCase)) continue;
                    try { Directory.Delete(d, true); removed++; } catch { }
                }
                foreach (string f in Directory.GetFiles(dir))
                {
                    try { File.Delete(f); removed++; } catch { }
                }
            }
            catch { }
            return removed;
        }

        /// <summary>True when every line of the backup's MANIFEST.sha256 matches its file.</summary>
        public static bool VerifyBackup(string dir)
        {
            string mf = Path.Combine(dir, "MANIFEST.sha256");
            if (!File.Exists(mf)) return false;
            string[] lines = File.ReadAllLines(mf);
            if (lines.Length == 0) return false;
            using (var sha = SHA256.Create())
            {
                foreach (string line in lines)
                {
                    int sp = line.IndexOf("  ", StringComparison.Ordinal);
                    if (sp != 64) return false;
                    string f = Path.Combine(dir, line.Substring(sp + 2));
                    if (!File.Exists(f)) return false;
                    using (var fs = File.OpenRead(f))
                        if (!string.Equals(BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", ""), line.Substring(0, 64), StringComparison.OrdinalIgnoreCase))
                            return false;
                }
            }
            return true;
        }

        static void CopyTree(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (string d in Directory.GetDirectories(from, "*", SearchOption.AllDirectories))
            {
                if (IsLinked(d)) throw new IOException("linked folder in the saves: " + d);
                Directory.CreateDirectory(Path.Combine(to, d.Substring(from.Length).TrimStart('\\', '/')));
            }
            foreach (string f in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
                File.Copy(f, Path.Combine(to, f.Substring(from.Length).TrimStart('\\', '/')), true);
        }

        /// <summary>The saves root inside a folder: the folder three levels above any container with a complete
        /// version (profile\title\container), else null.</summary>
        public static string FindSavesRoot(string dir)
        {
            if (!Directory.Exists(dir)) return null;
            foreach (string c in Directory.GetDirectories(dir, "*~*", SearchOption.AllDirectories))
            {
                SaveSlot s;
                try { s = ReadContainer(c, true); } catch { s = null; }
                if (s == null) continue;
                DirectoryInfo title = Directory.GetParent(c);
                DirectoryInfo prof = title == null ? null : title.Parent;
                DirectoryInfo root = prof == null ? null : prof.Parent;
                if (root != null && root.FullName.Length >= dir.TrimEnd('\\', '/').Length) return root.FullName;
            }
            return null;
        }

        /// <summary>The newest backups (at most `max` read; there can be hundreds), newest first; `total` counts every
        /// backup folder.</summary>
        public static List<SaveBackupInfo> ListBackups(int max, out int total)
        {
            var list = new List<SaveBackupInfo>();
            total = 0;
            string dir = Paths.SaveBackupsDir;
            if (!Directory.Exists(dir)) return list;
            var dirs = Directory.GetDirectories(dir).Select(d => new DirectoryInfo(d)).OrderByDescending(d => d.CreationTime).ToList();
            total = dirs.Count;
            foreach (var di in dirs)
            {
                if (list.Count >= max) break;
                try
                {
                    string root = FindSavesRoot(di.FullName);
                    if (root == null) { total--; continue; }
                    var b = new SaveBackupInfo { Dir = di.FullName, Name = di.Name, When = di.CreationTime };
                    string rf = Path.Combine(di.FullName, "REASON.txt");
                    if (File.Exists(rf)) b.Reason = (File.ReadAllLines(rf).FirstOrDefault() ?? "").Trim();
                    b.Slots = ListSlots(root).Count(s => s.IsStory);
                    list.Add(b);
                }
                catch { }
            }
            return list;
        }

        /// <summary>Replaces the saves folder with a backup's (after backing up the current one).</summary>
        public static void Restore(SaveBackupInfo backup)
        {
            string from = FindSavesRoot(backup.Dir);
            if (from == null) throw new IOException("no saves in " + backup.Dir);
            string live = SavesRoot;
            string stage = live + ".restore-" + DateTime.Now.ToString("HHmmss", CultureInfo.InvariantCulture);
            CopyTree(from, stage);          // first: the backup below keeps only itself, which removes `backup`
            Backup("before-restore");
            string old = null;
            if (Directory.Exists(live))
            {
                old = live + ".old-" + DateTime.Now.ToString("HHmmss", CultureInfo.InvariantCulture);
                Directory.Move(live, old);
            }
            try { Directory.Move(stage, live); }
            catch
            {
                if (old != null) Directory.Move(old, live);   // roll the first rename back
                throw;
            }
            if (old != null) { try { Directory.Delete(old, true); } catch { } }
        }

        // ---- slot writes ----------------------------------------------------------------------------------------
        /// <summary>Writes a slot's current version as container `targetName` (v1) under the user's profile\title. An
        /// existing container of that name is replaced. The caller has backed up first.</summary>
        public static string WriteSlot(SaveSlot src, string targetName)
        {
            if (src.Bytes > Quota) throw new IOException("save larger than 256 MB");
            string profile, title;
            string titleDir = TargetTitleDir(out profile, out title);
            Directory.CreateDirectory(titleDir);
            string target = Path.Combine(titleDir, ContainerFolderName(targetName));
            if (string.Equals(Path.GetFullPath(target).TrimEnd('\\'), Path.GetFullPath(src.Dir).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                throw new IOException("same slot");
            string stage = target + ".new";
            if (Directory.Exists(stage)) Directory.Delete(stage, true);
            string v1 = Path.Combine(stage, "v1");
            Directory.CreateDirectory(v1);
            for (int b = 0; b < src.Blobs.Count; b++)
            {
                string name = b.ToString(CultureInfo.InvariantCulture);
                File.Copy(Path.Combine(src.VersionDir, name), Path.Combine(v1, name), false);
            }
            File.WriteAllBytes(Path.Combine(v1, "blobs"), BitConverter.GetBytes(src.Blobs.Count));
            File.WriteAllBytes(Path.Combine(v1, "manifest"), BuildManifest(targetName, src.Display ?? "", src.Blobs));
            SaveSlot check = ReadContainer(stage, false);
            if (check == null || check.Name != targetName || check.Bytes != src.Bytes)
            {
                try { Directory.Delete(stage, true); } catch { }
                throw new IOException("the copied slot did not read back");
            }
            string old = null;
            if (Directory.Exists(target))
            {
                old = target + ".old";
                if (Directory.Exists(old)) Directory.Delete(old, true);
                Directory.Move(target, old);
            }
            try { Directory.Move(stage, target); }
            catch
            {
                if (old != null) Directory.Move(old, target);
                throw;
            }
            if (old != null) { try { Directory.Delete(old, true); } catch { } }
            return target;
        }

        public static void DeleteSlot(SaveSlot s)
        {
            string root = Path.GetFullPath(SavesRoot).TrimEnd('\\') + "\\";
            string dir = Path.GetFullPath(s.Dir);
            if (!dir.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new IOException("not a slot of the saves folder");
            Directory.Delete(dir, true);
        }

        // ---- export / import ------------------------------------------------------------------------------------
        /// <summary>A zip holding the slot's current version as saves\profile\title\container\v1 (imports anywhere).</summary>
        public static void ExportSlot(SaveSlot s, string zipPath)
        {
            if (File.Exists(zipPath)) File.Delete(zipPath);
            string baseRel = "saves/" + (string.IsNullOrEmpty(s.Profile) ? DefaultProfile : s.Profile) + "/" +
                             (string.IsNullOrEmpty(s.Title) ? DefaultTitle : s.Title) + "/" + Path.GetFileName(s.Dir) + "/v" +
                             s.Version.ToString(CultureInfo.InvariantCulture) + "/";
            using (var fs = new FileStream(zipPath, FileMode.CreateNew))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                foreach (string f in Directory.GetFiles(s.VersionDir))
                    zip.CreateEntryFromFile(f, baseRel + Path.GetFileName(f), CompressionLevel.Optimal);
                var info = zip.CreateEntry("garuda-save.txt");
                using (var w = new StreamWriter(info.Open(), Paths.Utf8NoBom))
                {
                    w.WriteLine("Garuda Launcher save export");
                    w.WriteLine("slot=" + s.Name);
                    w.WriteLine("caption=" + s.Caption);
                    w.WriteLine("saved_utc=" + (s.SavedUtc.HasValue ? s.SavedUtc.Value.ToString("s", CultureInfo.InvariantCulture) : ""));
                }
            }
        }

        /// <summary>Unpacks a zip into a fresh folder under the launcher's temp, refusing paths outside it and more
        /// than the save quota. Returns the folder.</summary>
        public static string UnpackZip(string zipPath)
        {
            string dst = Path.Combine(Path.GetTempPath(), "garuda-save-import-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(dst);
            string rootFull = Path.GetFullPath(dst).TrimEnd('\\') + "\\";
            long total = 0;
            using (var zip = ZipFile.OpenRead(zipPath))
            {
                foreach (var e in zip.Entries)
                {
                    if (string.IsNullOrEmpty(e.Name)) continue;   // a folder
                    string outF = Path.GetFullPath(Path.Combine(dst, e.FullName.Replace('/', '\\')));
                    if (!outF.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase)) throw new IOException("bad path in zip: " + e.FullName);
                    total += e.Length;
                    if (total > Quota * 2) throw new IOException("zip too large for a save");
                    Directory.CreateDirectory(Path.GetDirectoryName(outF));
                    e.ExtractToFile(outF, false);
                }
            }
            return dst;
        }

        /// <summary>Every complete slot found anywhere in a folder (a whole saves tree, one container, an export).</summary>
        public static List<SaveSlot> FindSlots(string dir)
        {
            var list = new List<SaveSlot>();
            if (!Directory.Exists(dir)) return list;
            var dirs = new List<string> { dir };
            dirs.AddRange(Directory.GetDirectories(dir, "*", SearchOption.AllDirectories));
            foreach (string c in dirs)
            {
                if (IsLinked(c)) continue;
                bool hasVersion = Directory.GetDirectories(c).Any(v => VersionNumber(Path.GetFileName(v)) > 0);
                if (!hasVersion) continue;
                SaveSlot s;
                try { s = ReadContainer(c, false); } catch { s = null; }
                if (s == null) continue;
                DirectoryInfo t = Directory.GetParent(c);
                s.Title = t != null ? t.Name : DefaultTitle;
                s.Profile = t != null && t.Parent != null ? t.Parent.Name : DefaultProfile;
                list.Add(s);
            }
            return list.OrderBy(s => s.IsStory ? 0 : 1).ThenBy(s => s.Number).ToList();
        }

        // ---- notes (the launcher's own; the save is not changed) ------------------------------------------------
        public static Dictionary<string, string> ReadNotes()
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!File.Exists(NotesFile)) return d;
                foreach (string line in File.ReadAllLines(NotesFile, Encoding.UTF8))
                {
                    int tab = line.IndexOf('\t');
                    if (tab > 0) d[line.Substring(0, tab)] = line.Substring(tab + 1);
                }
            }
            catch { }
            return d;
        }

        public static void WriteNote(string key, string note)
        {
            var d = ReadNotes();
            note = (note ?? "").Replace("\r", " ").Replace("\n", " ").Replace("\t", " ").Trim();
            if (note.Length == 0) d.Remove(key); else d[key] = note;
            Directory.CreateDirectory(Path.GetDirectoryName(NotesFile));
            File.WriteAllLines(NotesFile, d.Select(kv => kv.Key + "\t" + kv.Value).ToArray(), Paths.Utf8NoBom);
        }
    }
}
