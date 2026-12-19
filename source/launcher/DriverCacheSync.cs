// The NVIDIA driver's own shader cache follows the GPU's identity; this keeps it warm when that identity changes.
//
// The driver keeps the GPU code it compiled for an app's D3D12 pipelines in
//   %LOCALAPPDATA%\D3DSCache\<app hash>\<guid>_VEN_10DE&DEV_2544&SUBSYS_1500&REV_A1.dxcache
// one SQLite file per GPU identity: VEN/DEV/REV and the upper half of the PCI subsystem id. Some cards have two
// identities (Colorful's dual BIOS / one-key-OC switch: SUBSYS_15007377 vs SUBSYS_15017377). After a switch Windows
// sees a "new" GPU, the driver starts an empty file for it and the next start of the engine compiles every pipeline
// again (2026-12-17: 1500 -> 1501, ~97k pipelines, many minutes, plus in-world stutter for what was compiled while
// playing before).
//
// The files' contents do not depend on that identity: the same app_id row (exe path, profile version), the same
// compiler_id row (abi, version, "NVIDIA_AMPERE_GA106"), and 82.7 % of the keys the new file had after its first run
// were byte-for-byte keys of the old file (16-byte hashes of what was compiled). So before a start, with the engine
// not running, the entries the current identity's file lacks are copied in from the other identities' files of the
// same engine (INSERT OR IGNORE: nothing is deleted or changed), and a file for a brand-new identity starts as a copy
// of the fullest one (VACUUM INTO). Only when the compiler rows match: another driver version compiles differently.
//
// SQLite is Windows' own winsqlite3.dll (System32, Windows 10 and later): no extra file ships with the launcher.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace GarudaLauncher
{
    public static class DriverCacheSync
    {
        /// <summary>Fewer missing entries than this are left alone (a few pipelines compile in a blink).</summary>
        const long MinMissing = 64;
        /// <summary>Source keys per transaction: the WAL is checkpointed between batches and stays small.</summary>
        const long BatchKeys = 20000;

        static int _running;
        public static volatile string LastResult = "";
        /// <summary>A pass ran this launcher session with the engine not running (so its answer holds until a reboot).</summary>
        public static volatile bool DoneThisSession;
        public static bool IsRunning { get { return Thread.VolatileRead(ref _running) != 0; } }
        /// <summary>Raised on the worker's thread when a pass ends, with its result line.</summary>
        public static event Action<string> Finished;

        public static string LogPath { get { return Path.Combine(Paths.GarudaAppData, "driver-cache-sync.log"); } }

        public static void StartBackground(string runner)
        {
            try
            {
                if (!AmerBackend.IsAmer(runner)) return;
                var t = new Thread(delegate() { try { Run(runner); } catch { } });
                t.IsBackground = true;
                t.Priority = ThreadPriority.BelowNormal;
                t.Name = "garuda-driver-cache-sync";
                t.Start();
            }
            catch { }
        }

        /// <summary>One pass (the caller's thread); "busy" when one is already running.</summary>
        public static string Run(string runner)
        {
            if (Interlocked.CompareExchange(ref _running, 1, 0) != 0) return "busy";
            string r;
            var sw = Stopwatch.StartNew();
            try { r = RunCore(runner); }
            catch (Exception e) { r = "error: " + e.Message; }
            r += string.Format(CultureInfo.InvariantCulture, " ({0:0.0} s)", sw.Elapsed.TotalSeconds);
            LastResult = r;
            if (!r.StartsWith("skip: game running", StringComparison.Ordinal)) DoneThisSession = true;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
                File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  " + r + Environment.NewLine);
            }
            catch { }
            Interlocked.Exchange(ref _running, 0);
            var f = Finished;
            if (f != null) { try { f(r); } catch { } }
            return r;
        }

        static string RunCore(string runner)
        {
            if (string.IsNullOrEmpty(runner) || !File.Exists(runner)) return "skip: no engine";
            if (EngineRunning(runner)) return "skip: game running";
            string gpu = CurrentGpuSuffix();
            if (gpu == null) return "skip: no NVIDIA PCI adapter found";
            string folder = FindAppFolder(runner);
            if (folder == null) return "skip: the driver has no cache for this engine yet";

            var files = Directory.GetFiles(folder, "*.dxcache")
                .Where(f => f.EndsWith(".dxcache", StringComparison.OrdinalIgnoreCase)
                         && Path.GetFileName(f).IndexOf("_VEN_", StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
            string target = files.FirstOrDefault(f => f.EndsWith(gpu, StringComparison.OrdinalIgnoreCase));
            var others = files.Where(f => !string.Equals(f, target, StringComparison.OrdinalIgnoreCase)).ToList();
            string ident = Ident(gpu);
            if (others.Count == 0) return "ok: " + ident + " is the only GPU identity, nothing to follow";

            string created = "";
            if (target == null)
            {
                // A GPU identity the driver has no file for yet: start it from the fullest file of a matching compiler.
                string best = null; long bestKeys = -1;
                foreach (string o in others)
                {
                    long n = KeyCount(o);
                    if (n > bestKeys) { bestKeys = n; best = o; }
                }
                if (best == null || bestKeys <= 0) return "skip: no usable cache to start " + ident + " from";
                string name = Path.GetFileName(best);
                target = Path.Combine(folder, name.Substring(0, name.IndexOf("_VEN_", StringComparison.OrdinalIgnoreCase)) + gpu);
                string tmp = target + ".garuda-tmp";
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
                IntPtr db = Open(best, false);
                try { Exec(db, "VACUUM INTO '" + Sql(tmp) + "';"); }
                finally { Close(db); }
                File.Move(tmp, target);
                created = string.Format(CultureInfo.InvariantCulture, "new file for {0} from {1} ({2} entries); ", ident, Ident(best), bestKeys);
                others.Remove(best);
            }

            var parts = new List<string>();
            long added = 0;
            foreach (string src in others)
            {
                string note;
                long n = MergeInto(target, src, out note);
                added += n;
                parts.Add(Ident(src) + ": " + note);
            }
            return string.Format(CultureInfo.InvariantCulture, "ok: {0}{1} +{2} entries [{3}] -> {4} entries",
                created, ident, added, string.Join("; ", parts), KeyCount(target));
        }

        /// <summary>Copies the entries <paramref name="src"/> has and <paramref name="target"/> lacks; returns how many.</summary>
        static long MergeInto(string target, string src, out string note)
        {
            IntPtr db = Open(target, true);
            try
            {
                // The other identity's file is read only: not even SQLite's checkpoint at close may change it.
                // If that fails the pass ends with an error and nothing changed anywhere.
                Exec(db, "ATTACH DATABASE '" + Sql(ReadOnlyUri(src)) + "' AS src;");
                try
                {
                    string a = Text(db, "SELECT abi || '/' || version || '/' || family FROM main.compiler_id LIMIT 1;");
                    string b = Text(db, "SELECT abi || '/' || version || '/' || family FROM src.compiler_id LIMIT 1;");
                    if (a == null || !string.Equals(a, b, StringComparison.Ordinal)) { note = "other compiler (" + b + "), left alone"; return 0; }
                    long missing = Scalar(db, "SELECT count(*) FROM src.keys s WHERE NOT EXISTS (SELECT 1 FROM main.keys m WHERE m.key = s.key);");
                    if (missing < MinMissing) { note = missing + " missing, nothing to do"; return 0; }

                    long first = Scalar(db, "SELECT coalesce(min(keyid), 0) FROM src.keys;");
                    long last = Scalar(db, "SELECT coalesce(max(keyid), 0) FROM src.keys;");
                    long added = 0;
                    for (long lo = first; lo <= last; lo += BatchKeys)
                    {
                        long hi = lo + BatchKeys - 1;
                        long k0 = Scalar(db, "SELECT coalesce(max(keyid), 0) FROM main.keys;");
                        Exec(db, "BEGIN IMMEDIATE;");
                        try
                        {
                            Exec(db, string.Format(CultureInfo.InvariantCulture,
                                "INSERT INTO main.keys(key, last_accessed) SELECT s.key, s.last_accessed FROM src.keys s " +
                                "WHERE s.keyid BETWEEN {0} AND {1} AND NOT EXISTS (SELECT 1 FROM main.keys m WHERE m.key = s.key);", lo, hi));
                            Exec(db, string.Format(CultureInfo.InvariantCulture,
                                "INSERT OR IGNORE INTO main.vals(keyid, type, value) SELECT m.keyid, v.type, v.value " +
                                "FROM main.keys m JOIN src.keys s ON s.key = m.key JOIN src.vals v ON v.keyid = s.keyid WHERE m.keyid > {0};", k0));
                            Exec(db, "COMMIT;");
                        }
                        catch
                        {
                            try { Exec(db, "ROLLBACK;"); } catch { }
                            throw;
                        }
                        added += Scalar(db, string.Format(CultureInfo.InvariantCulture, "SELECT count(*) FROM main.keys WHERE keyid > {0};", k0));
                    }
                    note = string.Format(CultureInfo.InvariantCulture, "{0} missing, {1} copied", missing, added);
                    return added;
                }
                finally
                {
                    try { Exec(db, "DETACH DATABASE src;"); } catch { }
                    try { Exec(db, "PRAGMA main.wal_checkpoint(TRUNCATE);"); } catch { }
                }
            }
            finally { Close(db); }
        }

        // ---- where -------------------------------------------------------------------------------------

        static bool EngineRunning(string runner)
        {
            try
            {
                string full = Path.GetFullPath(runner);
                foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(runner)))
                {
                    try
                    {
                        string path = p.MainModule.FileName;
                        if (string.Equals(Path.GetFullPath(path), full, StringComparison.OrdinalIgnoreCase)) return true;
                    }
                    catch { return true; }   // cannot tell which one it is: assume it is ours
                    finally { p.Dispose(); }
                }
            }
            catch { }
            return false;
        }

        /// <summary>"_VEN_10DE&amp;DEV_2544&amp;SUBSYS_1501&amp;REV_A1.dxcache" for the NVIDIA adapter that is present now.</summary>
        public static string CurrentGpuSuffix()
        {
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT PNPDeviceID FROM Win32_VideoController"))
                {
                    foreach (ManagementObject o in s.Get())
                    {
                        using (o)
                        {
                            string pnp = o["PNPDeviceID"] as string;
                            if (string.IsNullOrEmpty(pnp)) continue;
                            var m = Regex.Match(pnp, @"^PCI\\VEN_(10DE)&DEV_([0-9A-F]{4})&SUBSYS_([0-9A-F]{8})&REV_([0-9A-F]{2})", RegexOptions.IgnoreCase);
                            if (!m.Success) continue;
                            return string.Format("_VEN_{0}&DEV_{1}&SUBSYS_{2}&REV_{3}.dxcache",
                                m.Groups[1].Value.ToUpperInvariant(), m.Groups[2].Value.ToUpperInvariant(),
                                m.Groups[3].Value.Substring(0, 4).ToUpperInvariant(), m.Groups[4].Value.ToUpperInvariant());
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        static string FolderMemoPath { get { return Path.Combine(Paths.GarudaAppData, "driver-cache-folder.txt"); } }

        /// <summary>The D3DSCache folder whose files say they belong to this engine's exe (app_id.exe_path). The one
        /// found last time is tried first; other apps' caches are only ever opened immutable (no lock, no -shm, no
        /// write of any kind), since they belong to other programs that may be running.</summary>
        static string FindAppFolder(string runner)
        {
            string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "D3DSCache");
            if (!Directory.Exists(root)) return null;
            string full = Path.GetFullPath(runner);
            string memo = null;
            try { if (File.Exists(FolderMemoPath)) memo = File.ReadAllText(FolderMemoPath).Trim(); } catch { }
            var dirs = new List<string>();
            if (!string.IsNullOrEmpty(memo) && Directory.Exists(memo)) dirs.Add(memo);
            try { dirs.AddRange(Directory.GetDirectories(root).Where(d => !string.Equals(d, memo, StringComparison.OrdinalIgnoreCase))); } catch { }
            foreach (string dir in dirs)
            {
                string f = null;
                try
                {
                    f = Directory.GetFiles(dir, "*.dxcache").FirstOrDefault(x =>
                        x.EndsWith(".dxcache", StringComparison.OrdinalIgnoreCase)
                        && Path.GetFileName(x).IndexOf("_VEN_", StringComparison.OrdinalIgnoreCase) >= 0);
                }
                catch { }
                if (f == null) continue;
                try
                {
                    IntPtr db = Open(Uri(f, "immutable=1"), false);
                    try
                    {
                        string exe = Text(db, "SELECT exe_path FROM app_id LIMIT 1;");
                        if (!string.IsNullOrEmpty(exe) && string.Equals(Path.GetFullPath(exe), full, StringComparison.OrdinalIgnoreCase))
                        {
                            try { File.WriteAllText(FolderMemoPath, dir); } catch { }
                            return dir;
                        }
                    }
                    finally { Close(db); }
                }
                catch { }
            }
            return null;
        }

        static long KeyCount(string file)
        {
            try
            {
                IntPtr db = Open(file, false);
                try { return Scalar(db, "SELECT count(*) FROM keys;"); }
                finally { Close(db); }
            }
            catch { return -1; }
        }

        static string Ident(string fileOrSuffix)
        {
            var m = Regex.Match(fileOrSuffix, @"SUBSYS_([0-9A-F]{4})", RegexOptions.IgnoreCase);
            return m.Success ? "SUBSYS_" + m.Groups[1].Value.ToUpperInvariant() : Path.GetFileName(fileOrSuffix);
        }

        static string Sql(string s) { return s.Replace("'", "''"); }

        static string ReadOnlyUri(string path) { return Uri(path, "mode=ro"); }

        /// <summary>file:///C:/.../x.dxcache?query ('&amp;' may stay in a URI's path; '%', '?', '#' and spaces may not).</summary>
        static string Uri(string path, string query)
        {
            var sb = new StringBuilder("file:///");
            foreach (char c in Path.GetFullPath(path).Replace('\\', '/'))
            {
                if (c == '%' || c == '?' || c == '#' || c == ' ') sb.Append('%').Append(((int)c).ToString("X2", CultureInfo.InvariantCulture));
                else sb.Append(c);
            }
            return sb.Append('?').Append(query).ToString();
        }

        // ---- winsqlite3 ----------------------------------------------------------------------------------

        const int SQLITE_OK = 0, SQLITE_ROW = 100, SQLITE_DONE = 101;
        const int SQLITE_OPEN_READONLY = 0x1, SQLITE_OPEN_READWRITE = 0x2, SQLITE_OPEN_URI = 0x40;

        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)]
        static extern int sqlite3_open_v2(byte[] filename, out IntPtr db, int flags, IntPtr vfs);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)]
        static extern int sqlite3_close_v2(IntPtr db);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)]
        static extern int sqlite3_busy_timeout(IntPtr db, int ms);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)]
        static extern int sqlite3_exec(IntPtr db, byte[] sql, IntPtr callback, IntPtr arg, out IntPtr errmsg);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)]
        static extern void sqlite3_free(IntPtr p);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)]
        static extern IntPtr sqlite3_errmsg(IntPtr db);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)]
        static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int nbyte, out IntPtr stmt, IntPtr tail);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)]
        static extern int sqlite3_step(IntPtr stmt);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)]
        static extern long sqlite3_column_int64(IntPtr stmt, int col);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)]
        static extern IntPtr sqlite3_column_text(IntPtr stmt, int col);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)]
        static extern int sqlite3_column_bytes(IntPtr stmt, int col);
        [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.StdCall)]
        static extern int sqlite3_finalize(IntPtr stmt);

        static byte[] Z(string s) { return Encoding.UTF8.GetBytes(s + "\0"); }

        static string Err(IntPtr db)
        {
            IntPtr p = sqlite3_errmsg(db);
            return p == IntPtr.Zero ? "?" : Marshal.PtrToStringAnsi(p);
        }

        static IntPtr Open(string file, bool write)
        {
            IntPtr db;
            // SQLITE_OPEN_URI lets ATTACH take a file: URI (MergeInto's read-only source); a plain path still opens as a path.
            int rc = sqlite3_open_v2(Z(file), out db, (write ? SQLITE_OPEN_READWRITE : SQLITE_OPEN_READONLY) | SQLITE_OPEN_URI, IntPtr.Zero);
            if (rc != SQLITE_OK)
            {
                string e = db != IntPtr.Zero ? Err(db) : rc.ToString(CultureInfo.InvariantCulture);
                if (db != IntPtr.Zero) sqlite3_close_v2(db);
                throw new IOException("sqlite open " + Path.GetFileName(file) + ": " + e);
            }
            sqlite3_busy_timeout(db, 5000);
            return db;
        }

        static void Close(IntPtr db) { if (db != IntPtr.Zero) sqlite3_close_v2(db); }

        static void Exec(IntPtr db, string sql)
        {
            IntPtr err;
            int rc = sqlite3_exec(db, Z(sql), IntPtr.Zero, IntPtr.Zero, out err);
            if (rc != SQLITE_OK)
            {
                string e = err != IntPtr.Zero ? Marshal.PtrToStringAnsi(err) : Err(db);
                if (err != IntPtr.Zero) sqlite3_free(err);
                throw new IOException("sqlite: " + e + " [" + (sql.Length > 80 ? sql.Substring(0, 80) + "..." : sql) + "]");
            }
        }

        static long Scalar(IntPtr db, string sql)
        {
            IntPtr st;
            if (sqlite3_prepare_v2(db, Z(sql), -1, out st, IntPtr.Zero) != SQLITE_OK) throw new IOException("sqlite: " + Err(db));
            try
            {
                int rc = sqlite3_step(st);
                if (rc == SQLITE_ROW) return sqlite3_column_int64(st, 0);
                if (rc == SQLITE_DONE) return 0;
                throw new IOException("sqlite: " + Err(db));
            }
            finally { sqlite3_finalize(st); }
        }

        static string Text(IntPtr db, string sql)
        {
            IntPtr st;
            if (sqlite3_prepare_v2(db, Z(sql), -1, out st, IntPtr.Zero) != SQLITE_OK) throw new IOException("sqlite: " + Err(db));
            try
            {
                if (sqlite3_step(st) != SQLITE_ROW) return null;
                IntPtr p = sqlite3_column_text(st, 0);
                if (p == IntPtr.Zero) return null;
                int n = sqlite3_column_bytes(st, 0);
                byte[] b = new byte[n];
                Marshal.Copy(p, b, 0, n);
                return Encoding.UTF8.GetString(b);
            }
            finally { sqlite3_finalize(st); }
        }
    }
}
