// Auto Setting: reads the PC (CPU, RAM, GPU, driver, display, disks), checks the known causes of stutter and pipeline
// recompiles, fixes them (the NVIDIA driver shader cache limit first), and recommends the best launcher settings for
// this hardware. Checks follow VODKA v0.8.0's PC Setup page (launcher/src-tauri/src/platform/windows/checks.rs,
// GPL-3.0) plus Garuda's own findings (compat layer, DirectX shader cache auto-cleanup, CPU build of the engine).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace GarudaLauncher
{
    public enum TuneStatus { Ok, Info, Warn, Fail }

    public sealed class TuneCheck
    {
        public string Id;
        public string Title;
        public TuneStatus Status;
        public string Detail;
        public string FixLabel;      // null = nothing the launcher can fix
        public bool FixNeedsAdmin;   // one UAC prompt for all of them
        public bool AutoFix;         // part of the automatic anti-stutter fix at launcher start
    }

    public sealed class TuneRecommendation
    {
        public string Key;           // LauncherConfig field it sets
        public string Label;
        public string Current;
        public string Recommended;
        public string Reason;
        public bool Differs { get { return !string.Equals(Current, Recommended, StringComparison.Ordinal); } }
    }

    public sealed class HardwareFacts
    {
        public string CpuName = "";
        public int CpuCores;
        public int CpuThreads;
        public bool CpuX86V3;        // AVX2, FMA, BMI1/2, F16C, LZCNT, MOVBE: the generic engine build
        public bool CpuAlderLake;    // + AVX-VNNI, GFNI, VAES, VPCLMULQDQ, SHA, ADX: the optimized build (target-cpu=alderlake)
        public double RamGb;
        public double CommitLimitGb; // RAM + pagefile
        public string GpuName = "";
        public string GpuVendor = ""; // nvidia | amd | intel | other
        public int VramMb;
        public string DriverVersion = ""; // NVIDIA: 621.24; others: the Windows driver version
        public int NvDriverMajor, NvDriverMinor;
        public int HardwareAdapters;
        public int GpuTier;          // 1 entry .. 5 enthusiast
        public bool NvidiaAdaOrNewer;
        public bool NvidiaRtx;
        public int DisplayWidth, DisplayHeight, DisplayHz;
        public string OsText = "";
        public string CacheDir = "";
        public double CacheFreeGb = -1;
        public DriveMediaKind CacheDriveKind = DriveMediaKind.Unknown;
        public string CacheDriveBus = "";
        public bool HagsOn;
        public int HwSchMode;        // 2 on, 1 off, 0 unknown
        public bool PowerPlanHigh;
        public string PowerPlanName = "";
    }

    public sealed class TuneReport
    {
        public HardwareFacts Facts;
        public List<TuneCheck> Checks = new List<TuneCheck>();
        public List<TuneRecommendation> Recommendations = new List<TuneRecommendation>();
        public DateTime When = DateTime.Now;
        public int FixableAuto { get { return Checks.Count(c => c.AutoFix && c.FixLabel != null && c.Status >= TuneStatus.Warn); } }
        public int Problems { get { return Checks.Count(c => c.Status >= TuneStatus.Warn); } }
    }

    public static class AutoTune
    {
        public static volatile TuneReport Last;

        // ---- state (autotune.ini in the launcher's own folder) ------------------------------------------------

        static string StateFile { get { return Path.Combine(Paths.GarudaAppData, "autotune.ini"); } }

        public static Dictionary<string, string> ReadState()
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!File.Exists(StateFile)) return d;
                foreach (string line in File.ReadAllLines(StateFile, Encoding.UTF8))
                {
                    int eq = line.IndexOf('=');
                    if (eq > 0 && !line.TrimStart().StartsWith(";")) d[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
                }
            }
            catch { }
            return d;
        }

        public static void WriteState(string key, string value)
        {
            try
            {
                var d = ReadState();
                d[key] = value;
                Directory.CreateDirectory(Paths.GarudaAppData);
                var lines = new List<string> { "; Garuda Launcher - Auto Setting state" };
                foreach (var kv in d.OrderBy(x => x.Key, StringComparer.Ordinal)) lines.Add(kv.Key + "=" + kv.Value);
                File.WriteAllLines(StateFile, lines.ToArray(), Paths.Utf8NoBom);
            }
            catch { }
        }

        /// <summary>Fix the anti-stutter items by itself every time the launcher opens (default on).</summary>
        public static bool AutoFixEnabled
        {
            get { string v; return !ReadState().TryGetValue("auto_fix", out v) || v != "0"; }
            set { WriteState("auto_fix", value ? "1" : "0"); }
        }

        // ---- hardware ------------------------------------------------------------------------------------------

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
            public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
            public int dmFields;
            public int dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
            public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
            public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
        }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern bool EnumDisplaySettingsW(string lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode);

        [StructLayout(LayoutKind.Sequential)]
        class MemStatus
        {
            public uint dwLength = (uint)Marshal.SizeOf(typeof(MemStatus));
            public uint dwMemoryLoad;
            public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
        }
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GlobalMemoryStatusEx([In, Out] MemStatus m);

        [DllImport("kernel32.dll")]
        static extern bool IsProcessorFeaturePresent(uint feature);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr VirtualAlloc(IntPtr addr, UIntPtr size, uint type, uint protect);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool VirtualFree(IntPtr addr, UIntPtr size, uint type);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate void CpuidFn(int leaf, int subleaf, [Out] int[] regs);

        // push rbx; mov eax,ecx; mov ecx,edx; cpuid; mov [r8],eax; mov [r8+4],ebx; mov [r8+8],ecx; mov [r8+12],edx; pop rbx; ret
        static readonly byte[] CpuidCode = { 0x53, 0x89, 0xC8, 0x89, 0xD1, 0x0F, 0xA2, 0x41, 0x89, 0x00, 0x41, 0x89, 0x58, 0x04,
                                             0x41, 0x89, 0x48, 0x08, 0x41, 0x89, 0x50, 0x0C, 0x5B, 0xC3 };

        /// <summary>CPUID (eax, ebx, ecx, edx) of one leaf, or null when it cannot run (x64 only).</summary>
        static int[] Cpuid(int leaf, int sub)
        {
            if (IntPtr.Size != 8) return null;
            IntPtr mem = IntPtr.Zero;
            try
            {
                mem = VirtualAlloc(IntPtr.Zero, (UIntPtr)4096, 0x3000 /* COMMIT|RESERVE */, 0x40 /* EXECUTE_READWRITE */);
                if (mem == IntPtr.Zero) return null;
                Marshal.Copy(CpuidCode, 0, mem, CpuidCode.Length);
                var fn = (CpuidFn)Marshal.GetDelegateForFunctionPointer(mem, typeof(CpuidFn));
                var r = new int[4];
                fn(leaf, sub, r);
                return r;
            }
            catch { return null; }
            finally { if (mem != IntPtr.Zero) VirtualFree(mem, UIntPtr.Zero, 0x8000 /* RELEASE */); }
        }

        static bool Bit(int v, int b) { return (v & (1 << b)) != 0; }

        static void ReadCpuFeatures(HardwareFacts f)
        {
            int[] l0 = Cpuid(0, 0);
            int[] l1 = Cpuid(1, 0);
            if (l0 == null || l1 == null) { f.CpuX86V3 = IsProcessorFeaturePresent(40 /* PF_AVX2 */); return; }
            int max = l0[0];
            int[] l7 = max >= 7 ? Cpuid(7, 0) : new int[4];
            int[] l71 = max >= 7 ? Cpuid(7, 1) : new int[4];
            int[] e1 = Cpuid(unchecked((int)0x80000001), 0) ?? new int[4];
            bool osAvx = IsProcessorFeaturePresent(39 /* PF_AVX_INSTRUCTIONS_AVAILABLE */) || IsProcessorFeaturePresent(40);
            bool fma = Bit(l1[2], 12), movbe = Bit(l1[2], 22), popcnt = Bit(l1[2], 23), aes = Bit(l1[2], 25), avx = Bit(l1[2], 28),
                 f16c = Bit(l1[2], 29), pclmul = Bit(l1[2], 1);
            bool bmi1 = Bit(l7[1], 3), avx2 = Bit(l7[1], 5), bmi2 = Bit(l7[1], 8), adx = Bit(l7[1], 19), sha = Bit(l7[1], 29);
            bool gfni = Bit(l7[2], 8), vaes = Bit(l7[2], 9), vpclmul = Bit(l7[2], 10);
            bool avxvnni = Bit(l71[0], 4);
            bool lzcnt = Bit(e1[2], 5);
            f.CpuX86V3 = osAvx && avx && avx2 && fma && bmi1 && bmi2 && f16c && lzcnt && movbe && popcnt;
            f.CpuAlderLake = f.CpuX86V3 && aes && pclmul && adx && sha && gfni && vaes && vpclmul && avxvnni;
        }

        static readonly string[] VirtualAdapterWords = { "MICROSOFT", "VIRTUAL", "PARSEC", "IDD", "SPACEDESK", "MIRAGE", "DISPLAYLINK", "REMOTE" };

        static string NvidiaVersion(string winVer)
        {
            // Windows driver version 32.0.16.2124 -> NVIDIA 621.24 (the last five digits).
            if (string.IsNullOrEmpty(winVer)) return "";
            string digits = winVer.Replace(".", "");
            if (digits.Length < 5) return winVer;
            string last5 = digits.Substring(digits.Length - 5);
            return last5.Substring(0, 3) + "." + last5.Substring(3);
        }

        public static int GpuTierOf(string name, int vramMb)
        {
            string u = (name ?? "").ToUpperInvariant();
            int tier = 0;
            var m = Regex.Match(u, @"RTX\s*(\d{2})(\d{2})(\s*TI)?(\s*SUPER)?");
            if (m.Success)
            {
                int gen = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                int cls = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                bool plus = m.Groups[3].Success || m.Groups[4].Success;
                int baseTier = cls >= 90 ? 5 : cls >= 80 ? 4 : cls >= 70 ? 3 : cls >= 60 ? 2 : 1;
                if (gen >= 40 && cls >= 60) baseTier++;
                if (gen >= 50 && cls >= 70) baseTier++;
                if (plus && cls >= 60) baseTier++;
                if (gen == 20) baseTier = Math.Max(1, baseTier - 1);
                tier = baseTier;
            }
            else if ((m = Regex.Match(u, @"RX\s*(\d{4})")).Success)
            {
                int n = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                int gen = n / 1000, cls = (n / 100) % 10;
                tier = cls >= 9 ? 5 : cls >= 8 ? 4 : cls >= 7 ? 3 : cls >= 6 ? 2 : 1;
                if (gen >= 7 && cls >= 7) tier++;
                if (gen >= 9 && cls >= 0) tier = Math.Max(tier, cls >= 7 ? 5 : 3);
            }
            else if (u.Contains("ARC")) tier = u.Contains("B5") || u.Contains("A770") ? 2 : 1;
            else tier = 1;
            if (vramMb > 0 && vramMb < 7000) tier = Math.Min(tier, 1);
            else if (vramMb > 0 && vramMb < 11000) tier = Math.Min(tier, 3);
            return Math.Max(1, Math.Min(5, tier));
        }

        static void ReadGpus(HardwareFacts f)
        {
            try
            {
                using (var cls = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}"))
                {
                    if (cls == null) return;
                    long bestMem = -1;
                    foreach (string sub in cls.GetSubKeyNames())
                    {
                        try
                        {
                            using (var k = cls.OpenSubKey(sub))
                            {
                                if (k == null) continue;
                                string desc = Convert.ToString(k.GetValue("DriverDesc") ?? "");
                                string dev = Convert.ToString(k.GetValue("MatchingDeviceId") ?? "").ToUpperInvariant();
                                if (desc.Length == 0) continue;
                                string vendor = dev.Contains("VEN_10DE") ? "nvidia" : dev.Contains("VEN_1002") ? "amd" : dev.Contains("VEN_8086") ? "intel" : "";
                                if (vendor.Length == 0)
                                {
                                    string ud = desc.ToUpperInvariant();
                                    vendor = ud.Contains("NVIDIA") ? "nvidia" : (ud.Contains("RADEON") || ud.Contains("AMD")) ? "amd" : ud.Contains("INTEL") ? "intel" : "";
                                }
                                string udesc = desc.ToUpperInvariant();
                                if (vendor.Length == 0 || VirtualAdapterWords.Any(w => udesc.Contains(w))) continue;
                                object v = k.GetValue("HardwareInformation.qwMemorySize");
                                long bytes = 0;
                                if (v is long) bytes = (long)v;
                                else if (v is byte[] && ((byte[])v).Length >= 8) bytes = BitConverter.ToInt64((byte[])v, 0);
                                else if (v is int) bytes = (uint)(int)v;
                                else
                                {
                                    object v2 = k.GetValue("HardwareInformation.MemorySize");
                                    if (v2 is int) bytes = (uint)(int)v2;
                                    else if (v2 is byte[] && ((byte[])v2).Length >= 4) bytes = BitConverter.ToUInt32((byte[])v2, 0);
                                }
                                f.HardwareAdapters++;
                                // the discrete card wins over an integrated one with the same or less memory
                                long score = bytes + (vendor == "intel" && !udesc.Contains("ARC") ? 0 : (1L << 40));
                                if (score > bestMem)
                                {
                                    bestMem = score;
                                    f.GpuName = desc;
                                    f.GpuVendor = vendor;
                                    f.VramMb = (int)(bytes >> 20);
                                    string wv = Convert.ToString(k.GetValue("DriverVersion") ?? "");
                                    f.DriverVersion = vendor == "nvidia" ? NvidiaVersion(wv) : wv;
                                }
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
            if (f.GpuVendor == "nvidia")
            {
                var m = Regex.Match(f.DriverVersion, @"^(\d+)\.(\d+)$");
                if (m.Success)
                {
                    f.NvDriverMajor = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                    f.NvDriverMinor = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                }
                string u = f.GpuName.ToUpperInvariant();
                f.NvidiaRtx = u.Contains("RTX");
                f.NvidiaAdaOrNewer = Regex.IsMatch(u, @"RTX\s*(40|50|60)\d\d\b") || u.Contains("RTX PRO") || Regex.IsMatch(u, @"\bADA\b");
            }
            // The class key keeps old driver instances (e.g. the same card under two PCI subsystem ids): count the
            // display devices that are present on the PCI bus instead (virtual displays are ROOT\ devices).
            try
            {
                int pci = 0;
                using (var s = new System.Management.ManagementObjectSearcher("SELECT PNPDeviceID FROM Win32_VideoController"))
                    foreach (System.Management.ManagementObject o in s.Get())
                        if (Convert.ToString(o["PNPDeviceID"] ?? "").StartsWith("PCI\\", StringComparison.OrdinalIgnoreCase)) pci++;
                if (pci > 0) f.HardwareAdapters = pci;
            }
            catch { }
            f.GpuTier = GpuTierOf(f.GpuName, f.VramMb);
        }

        static int RegDword(RegistryKey root, string path, string name, int def)
        {
            try
            {
                using (var k = root.OpenSubKey(path))
                {
                    object v = k == null ? null : k.GetValue(name);
                    if (v is int) return (int)v;
                }
            }
            catch { }
            return def;
        }

        public static HardwareFacts Detect(LauncherConfig cfg)
        {
            var f = new HardwareFacts();
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                    if (k != null) f.CpuName = Convert.ToString(k.GetValue("ProcessorNameString") ?? "").Trim();
            }
            catch { }
            f.CpuThreads = Environment.ProcessorCount;
            f.CpuCores = f.CpuThreads;
            try
            {
                using (var s = new System.Management.ManagementObjectSearcher("SELECT NumberOfCores FROM Win32_Processor"))
                {
                    int cores = 0;
                    foreach (System.Management.ManagementObject o in s.Get()) cores += Convert.ToInt32(o["NumberOfCores"], CultureInfo.InvariantCulture);
                    if (cores > 0) f.CpuCores = cores;
                }
            }
            catch { }
            ReadCpuFeatures(f);

            try
            {
                var m = new MemStatus();
                if (GlobalMemoryStatusEx(m))
                {
                    f.RamGb = m.ullTotalPhys / 1073741824.0;
                    f.CommitLimitGb = m.ullTotalPageFile / 1073741824.0;
                }
            }
            catch { }

            ReadGpus(f);

            try
            {
                var d = new DEVMODE { dmSize = (short)Marshal.SizeOf(typeof(DEVMODE)) };
                if (EnumDisplaySettingsW(null, -1, ref d))
                {
                    f.DisplayWidth = d.dmPelsWidth; f.DisplayHeight = d.dmPelsHeight; f.DisplayHz = d.dmDisplayFrequency;
                }
            }
            catch { }

            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (k != null)
                    {
                        string build = Convert.ToString(k.GetValue("CurrentBuildNumber") ?? "");
                        int b; int.TryParse(build, out b);
                        string prod = Convert.ToString(k.GetValue("ProductName") ?? "Windows");
                        if (b >= 22000) prod = prod.Replace("Windows 10", "Windows 11");
                        f.OsText = prod + " (build " + build + "." + Convert.ToString(k.GetValue("UBR") ?? "0") + ")";
                    }
                }
            }
            catch { }

            try
            {
                f.CacheDir = CoreServices.GetCacheDir(cfg ?? new LauncherConfig());
                string root = Path.GetPathRoot(Path.GetFullPath(f.CacheDir));
                f.CacheFreeGb = new DriveInfo(root).AvailableFreeSpace / 1073741824.0;
                string bus;
                f.CacheDriveKind = StorageProbe.DetectDriveMedia(f.CacheDir, out bus);
                f.CacheDriveBus = bus;
            }
            catch { }

            f.HwSchMode = RegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 0);
            f.HagsOn = f.HwSchMode == 2;
            ReadPowerPlan(f);
            return f;
        }

        static void ReadPowerPlan(HardwareFacts f)
        {
            try
            {
                string o = RunHidden("powercfg.exe", "/getactivescheme", 4000);
                var m = Regex.Match(o, @"\(([^)]+)\)");
                f.PowerPlanName = m.Success ? m.Groups[1].Value.Trim() : "";
                string u = o.ToUpperInvariant();
                f.PowerPlanHigh = u.Contains("8C5E7FDA-E8BF-4A96-9A85-A6E23A8C635C") || u.Contains("E9A42B02-D5DF-448D-AA00-03F14749EB61")
                    || u.Contains("HIGH PERFORMANCE") || u.Contains("ULTIMATE") || u.Contains("KINERJA TINGGI") || u.Contains("PERFORMA TINGGI");
            }
            catch { }
        }

        static string RunHidden(string exe, string args, int timeoutMs)
        {
            try
            {
                var psi = new ProcessStartInfo(exe, args)
                {
                    UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true
                };
                using (var p = Process.Start(psi))
                {
                    if (p == null) return "";
                    var t = p.StandardOutput.ReadToEndAsync();
                    if (!p.WaitForExit(timeoutMs)) { try { p.Kill(); } catch { } return ""; }
                    return t.Result;
                }
            }
            catch { return ""; }
        }

        // ---- engine CPU builds (release layout: garuda_engine\cpu\garuda-adl.exe / garuda-generic.exe) ---------

        public static string EngineCpuDir(string runner)
        {
            try { return Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(runner)), "cpu"); } catch { return null; }
        }

        static string Sha256(string file)
        {
            using (var s = File.OpenRead(file))
            using (var h = SHA256.Create())
                return BitConverter.ToString(h.ComputeHash(s)).Replace("-", "");
        }

        /// <summary>"adl", "generic" or "" (unknown / not a release layout): which CPU build bin\garuda.exe is.</summary>
        public static string InstalledEngineBuild(string runner)
        {
            try
            {
                string dir = EngineCpuDir(runner);
                if (dir == null || !Directory.Exists(dir) || !File.Exists(runner)) return "";
                string cur = Sha256(runner);
                string adl = Path.Combine(dir, "garuda-adl.exe"), gen = Path.Combine(dir, "garuda-generic.exe");
                if (File.Exists(adl) && Sha256(adl) == cur) return "adl";
                if (File.Exists(gen) && Sha256(gen) == cur) return "generic";
            }
            catch { }
            return "";
        }

        /// <summary>Puts the CPU build that fits this processor in place as bin\garuda.exe; null on success.</summary>
        public static string InstallEngineBuild(string runner, string build)
        {
            try
            {
                if (IsEngineRunning()) return "game running";
                string src = Path.Combine(EngineCpuDir(runner), build == "adl" ? "garuda-adl.exe" : "garuda-generic.exe");
                if (!File.Exists(src)) return "missing " + src;
                string tmp = runner + ".new";
                File.Copy(src, tmp, true);
                if (File.Exists(runner)) File.Delete(runner);
                File.Move(tmp, runner);
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }

        static bool IsEngineRunning()
        {
            foreach (string n in new[] { "garuda", "larp", "vodka" })
            {
                try { if (Process.GetProcessesByName(n).Length > 0) return true; } catch { }
            }
            return false;
        }

        // ---- checks --------------------------------------------------------------------------------------------

        const string DxCacheKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VolumeCaches\DirectX Shader Cache";
        const string LayersKey = @"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers";
        const string GpuPrefKey = @"Software\Microsoft\DirectX\UserGpuPreferences";
        static readonly string[] Remappers = { "ds4windows", "dsx", "rewasd", "rewasdengine", "x360ce", "joytokey", "antimicrox" };
        static readonly string[] Overlays = { "rtss", "msiafterburner" };

        static string S(string lang, string key) { return Strings.Get(lang, key); }
        static string F(string lang, string key, params object[] a) { return Strings.Fmt(lang, key, a); }

        static TuneCheck Make(string id, string lang, TuneStatus st, string detail)
        {
            return new TuneCheck { Id = id, Title = S(lang, "at_chk_" + id), Status = st, Detail = detail };
        }

        static List<string> CompatLayerHits(RegistryKey root, LauncherConfig cfg)
        {
            var hits = new List<string>();
            var targets = new List<string>();
            try { targets.Add(Path.GetFullPath(Process.GetCurrentProcess().MainModule.FileName)); } catch { }
            if (cfg != null && !string.IsNullOrEmpty(cfg.RunnerPath)) { try { targets.Add(Path.GetFullPath(cfg.RunnerPath)); } catch { } }
            try
            {
                using (var k = root.OpenSubKey(LayersKey))
                {
                    if (k == null) return hits;
                    foreach (string name in k.GetValueNames())
                    {
                        string n = name;
                        string fileName = "";
                        try { fileName = Path.GetFileName(n); } catch { }
                        if (targets.Any(t => string.Equals(t, n, StringComparison.OrdinalIgnoreCase))
                            || string.Equals(fileName, "Garuda-Launcher.exe", StringComparison.OrdinalIgnoreCase)
                            || (string.Equals(fileName, "garuda.exe", StringComparison.OrdinalIgnoreCase) && n.IndexOf("garuda_engine", StringComparison.OrdinalIgnoreCase) >= 0))
                            hits.Add(n);
                    }
                }
            }
            catch { }
            return hits;
        }

        static string GpuPrefValue(string exe)
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(GpuPrefKey))
                    return k == null ? "" : Convert.ToString(k.GetValue(exe) ?? "");
            }
            catch { return ""; }
        }

        static HashSet<string> RunningProcessNames()
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try { foreach (var p in Process.GetProcesses()) { try { set.Add(p.ProcessName); } catch { } p.Dispose(); } } catch { }
            return set;
        }

        public static List<TuneCheck> RunChecks(LauncherConfig cfg, HardwareFacts f)
        {
            string lang = cfg != null ? cfg.Language : "id";
            var list = new List<TuneCheck>();
            string runner = cfg != null ? cfg.RunnerPath : null;
            bool nvidia = f.GpuVendor == "nvidia";

            // 1. NVIDIA driver shader cache limit + shader heap bit (the engine's own `nvprofile` checks both)
            if (nvidia && CoreServices.HasVodkaNvProfile(runner))
            {
                string text;
                int code = CoreServices.NvProfileExitCode(runner, 8000, out text);
                bool unlimited = text.IndexOf("limit unlimited", StringComparison.OrdinalIgnoreCase) >= 0;
                TuneCheck c;
                if (code == 0 && unlimited) c = Make("nv_cache", lang, TuneStatus.Ok, S(lang, "at_nv_cache_ok"));
                else if (code == 0) c = Make("nv_cache", lang, TuneStatus.Warn, F(lang, "at_nv_cache_limited", text));
                else if (code == 2) c = Make("nv_cache", lang, TuneStatus.Fail, S(lang, "at_nv_cache_missing"));
                else c = Make("nv_cache", lang, TuneStatus.Info, F(lang, "at_nv_cache_unknown", code));
                if (c.Status >= TuneStatus.Warn) { c.FixLabel = S(lang, "at_fix_nv_cache"); c.FixNeedsAdmin = true; c.AutoFix = true; }
                list.Add(c);
            }
            else if (nvidia)
                list.Add(Make("nv_cache", lang, TuneStatus.Info, S(lang, "at_nv_cache_noengine")));

            // 2. Windows' own cleanup deleting the DirectX shader cache (Storage Sense / Disk Cleanup "Autorun")
            {
                int autorun = RegDword(Registry.LocalMachine, DxCacheKey, "Autorun", -1);
                var c = autorun == 0
                    ? Make("dx_autoclean", lang, TuneStatus.Ok, S(lang, "at_dx_autoclean_ok"))
                    : Make("dx_autoclean", lang, TuneStatus.Warn, S(lang, "at_dx_autoclean_on"));
                if (c.Status == TuneStatus.Warn) { c.FixLabel = S(lang, "at_fix_dx_autoclean"); c.FixNeedsAdmin = true; c.AutoFix = true; }
                list.Add(c);
            }

            // 3. Compatibility mode on the launcher / engine (__COMPAT_LAYER: 7-minute loads, dips; 2026-12-17)
            {
                var hku = CompatLayerHits(Registry.CurrentUser, cfg);
                var hklm = CompatLayerHits(Registry.LocalMachine, cfg);
                if (hku.Count + hklm.Count == 0) list.Add(Make("compat", lang, TuneStatus.Ok, S(lang, "at_compat_ok")));
                else
                {
                    var c = Make("compat", lang, TuneStatus.Fail, F(lang, "at_compat_on", string.Join(", ", hku.Concat(hklm).Select(Path.GetFileName).ToArray())));
                    c.FixLabel = S(lang, "at_fix_compat"); c.FixNeedsAdmin = hklm.Count > 0; c.AutoFix = true;
                    list.Add(c);
                }
            }

            // 4. Which GPU runs the engine (PCs with two GPUs)
            if (f.HardwareAdapters >= 2 && !string.IsNullOrEmpty(runner))
            {
                string v = GpuPrefValue(Path.GetFullPath(runner));
                bool high = Regex.IsMatch(v, @"GpuPreference\s*=\s*2", RegexOptions.IgnoreCase);
                var c = high ? Make("gpu_pref", lang, TuneStatus.Ok, S(lang, "at_gpu_pref_ok"))
                             : Make("gpu_pref", lang, TuneStatus.Warn, S(lang, "at_gpu_pref_bad"));
                if (!high) { c.FixLabel = S(lang, "at_fix_gpu_pref"); c.AutoFix = true; }
                list.Add(c);
            }

            // 5. Shader cache drive type (SSD vs HDD) & free space
            if (f.CacheDriveKind == DriveMediaKind.Hdd)
            {
                var c = Make("cache_ssd", lang, TuneStatus.Fail, F(lang, "at_cache_hdd_bad", f.CacheDir));
                if (StorageProbe.ListSsdDrives().Count > 0) { c.FixLabel = S(lang, "at_fix_cache_ssd"); c.AutoFix = true; }
                list.Add(c);
            }
            else if (f.CacheDriveKind == DriveMediaKind.Ssd)
            {
                list.Add(Make("cache_ssd", lang, TuneStatus.Ok, F(lang, "at_cache_ssd_ok", string.IsNullOrEmpty(f.CacheDriveBus) ? "SSD" : f.CacheDriveBus, f.CacheDir)));
            }
            if (f.CacheFreeGb >= 0)
            {
                var st = f.CacheFreeGb < 10 ? TuneStatus.Fail : f.CacheFreeGb < 20 ? TuneStatus.Warn : TuneStatus.Ok;
                list.Add(Make("disk", lang, st, F(lang, st == TuneStatus.Ok ? "at_disk_ok" : "at_disk_low", f.CacheFreeGb.ToString("0.0", CultureInfo.InvariantCulture), f.CacheDir)));
            }

            // 6. RAM + pagefile (commit limit): pipeline workers and the shader compiler crash with os error 1455 when it runs out
            {
                TuneStatus st = TuneStatus.Ok;
                string key = "at_mem_ok";
                if (f.RamGb > 0 && f.RamGb < 15) { st = TuneStatus.Warn; key = "at_mem_low_ram"; }
                else if (f.CommitLimitGb > 0 && f.CommitLimitGb < f.RamGb + 12) { st = TuneStatus.Warn; key = "at_mem_low_pagefile"; }
                var c = Make("memory", lang, st, F(lang, key, f.RamGb.ToString("0", CultureInfo.InvariantCulture), f.CommitLimitGb.ToString("0", CultureInfo.InvariantCulture)));
                if (st != TuneStatus.Ok) c.FixLabel = S(lang, "at_fix_open_pagefile");
                list.Add(c);
            }

            // 7. NVIDIA driver version (VODKA's floor 572.16 for DLSS 4 / frame generation)
            if (nvidia && f.NvDriverMajor > 0)
            {
                bool ok = f.NvDriverMajor > 572 || (f.NvDriverMajor == 572 && f.NvDriverMinor >= 16);
                var c = Make("driver", lang, ok ? TuneStatus.Ok : TuneStatus.Warn, F(lang, ok ? "at_driver_ok" : "at_driver_old", f.DriverVersion));
                if (!ok) c.FixLabel = S(lang, "at_fix_driver");
                list.Add(c);
            }

            // 8. Hardware-accelerated GPU scheduling (DLSS frame generation needs it)
            if (nvidia)
            {
                bool wantsDlssFg = cfg != null && cfg.FgMode != "0" && (cfg.FgType == "dlss" || (cfg.FgType == "auto" && f.NvidiaAdaOrNewer));
                TuneStatus st = f.HagsOn ? TuneStatus.Ok : (wantsDlssFg ? TuneStatus.Warn : TuneStatus.Info);
                var c = Make("hags", lang, st, S(lang, f.HagsOn ? "at_hags_on" : (f.HwSchMode == 0 ? "at_hags_unknown" : "at_hags_off")));
                if (!f.HagsOn && f.HwSchMode != 0) { c.FixLabel = S(lang, "at_fix_hags"); c.FixNeedsAdmin = true; }
                list.Add(c);
            }

            // 9. Power plan
            {
                var c = Make("power", lang, f.PowerPlanHigh ? TuneStatus.Ok : TuneStatus.Info, F(lang, f.PowerPlanHigh ? "at_power_ok" : "at_power_balanced", f.PowerPlanName));
                if (!f.PowerPlanHigh) c.FixLabel = S(lang, "at_fix_power");
                list.Add(c);
            }

            // 10. Engine build for this CPU
            {
                string build = AmerBackend.IsAmer(runner) ? InstalledEngineBuild(runner) : "";
                bool hasCpuDir = !string.IsNullOrEmpty(runner) && Directory.Exists(EngineCpuDir(runner) ?? "");
                TuneCheck c;
                if (!f.CpuX86V3) c = Make("cpu", lang, TuneStatus.Fail, F(lang, "at_cpu_unsupported", f.CpuName));
                else if (build == "adl" && !f.CpuAlderLake)
                {
                    c = Make("cpu", lang, TuneStatus.Fail, F(lang, "at_cpu_need_generic", f.CpuName));
                    c.FixLabel = S(lang, "at_fix_cpu_generic"); c.AutoFix = true;
                }
                else if (build == "generic" && f.CpuAlderLake)
                {
                    c = Make("cpu", lang, TuneStatus.Info, F(lang, "at_cpu_can_adl", f.CpuName));
                    c.FixLabel = S(lang, "at_fix_cpu_adl");
                }
                else if (build.Length > 0)
                    c = Make("cpu", lang, TuneStatus.Ok, F(lang, build == "adl" ? "at_cpu_ok_adl" : "at_cpu_ok_generic", f.CpuName));
                else
                    c = Make("cpu", lang, hasCpuDir || f.CpuAlderLake ? TuneStatus.Ok : TuneStatus.Info,
                        F(lang, f.CpuAlderLake ? "at_cpu_info_adl" : "at_cpu_info_v3", f.CpuName));
                list.Add(c);
            }

            // 11. Controller remappers / overlays (information only)
            {
                var procs = RunningProcessNames();
                var rem = Remappers.Where(procs.Contains).ToList();
                list.Add(Make("remap", lang, rem.Count > 0 ? TuneStatus.Warn : TuneStatus.Ok,
                    rem.Count > 0 ? F(lang, "at_remap_on", string.Join(", ", rem.ToArray())) : S(lang, "at_remap_ok")));
                var ov = Overlays.Where(procs.Contains).ToList();
                if (ov.Count > 0) list.Add(Make("overlay", lang, TuneStatus.Info, F(lang, "at_overlay_on", string.Join(", ", ov.ToArray()))));
            }

            // 12. Ray Reconstruction: runtime present, and not on a card it is too heavy for
            if (cfg != null && nvidia && cfg.DlssRr && f.GpuTier > 0 && f.GpuTier < 4)
                list.Add(Make("rr", lang, TuneStatus.Warn, S(lang, "at_rr_heavy")));
            else if (cfg != null && nvidia && (cfg.DlssRr || cfg.Ps5Pro))
                list.Add(Make("rr", lang, AmerBackend.RrRuntimeInstalled() ? TuneStatus.Ok : TuneStatus.Info,
                    S(lang, AmerBackend.RrRuntimeInstalled() ? "at_rr_ok" : "at_rr_missing")));

            if (nvidia && f.VramMb == 8192 && Regex.IsMatch(f.GpuName, @"\bRTX\s+3060\b(?!\s+Ti\b)", RegexOptions.IgnoreCase)
                && AmerBackend.IsGarudaBuild(runner) && AmerBackend.HasXess(runner))
            {
                string chunk = CoreServices.ParseExtraOverrides(cfg.ExtraOverrides)
                    .LastOrDefault(kv => string.Equals(kv.Key, "LARP_GEOMETRY_CHUNK_MB", StringComparison.OrdinalIgnoreCase)).Value;
                if (chunk == "4")
                    list.Add(Make("geometry_chunk", lang, TuneStatus.Warn, S(lang, "at_geometry_chunk_4")));
                else if (chunk == "1" || chunk == "2")
                    list.Add(Make("geometry_chunk", lang, TuneStatus.Info, F(lang, "at_geometry_chunk_custom", chunk)));
                else
                    list.Add(Make("geometry_chunk", lang, TuneStatus.Info, S(lang, "at_geometry_chunk_auto")));
            }
            return list;
        }

        // ---- recommendations -----------------------------------------------------------------------------------

        static bool XessFgReady(LauncherConfig cfg)
        {
            return cfg != null && AmerBackend.HasXess(cfg.RunnerPath) && File.Exists(Path.Combine(Paths.IntelXeSSDir, "libxess_fg.dll"));
        }

        /// <summary>The settings this PC should run with. Never below 720p internal (the user's floor), no world
        /// density cuts (no visual cuts for FPS): only profile, resolution/upscaler, frame generation, cap, pipelines.</summary>
        public static LauncherConfig RecommendedConfig(LauncherConfig cur, HardwareFacts f, out Dictionary<string, string> reasons)
        {
            string lang = cur != null ? cur.Language : "id";
            reasons = new Dictionary<string, string>();
            var r = new LauncherConfig();
            CopyPicture(cur, r);
            int tier = f.GpuTier;
            int vram = f.VramMb > 0 ? f.VramMb : (int)AmerBackend.GpuVramMb();
            bool nvidia = f.GpuVendor == "nvidia", amd = f.GpuVendor == "amd", intel = f.GpuVendor == "intel";

            // console profile: 8 GB cards stay on Series S (VRAM would spill into shared memory on Series X)
            bool pro = tier >= 5 && vram >= 15000;
            string console = (vram >= 11500 && tier >= 4) ? "series-x" : "series-s";
            r.SetConsole(pro ? "ps5-pro" : console);
            reasons["console"] = F(lang, pro ? "at_why_console_pro" : (console == "series-x" ? "at_why_console_x" : "at_why_console_s"), vram / 1024.0);

            // output follows the display; internal render never under 720p
            int h = f.DisplayHeight > 0 ? f.DisplayHeight : 1080;
            string res;
            string dlss = "quality";
            if (r.Console == "series-x" && h >= 2100 && tier >= 5) { res = "sx_4k"; dlss = "performance"; }
            else if (r.Console == "series-x" && h >= 1400 && tier >= 4) { res = "sx_1440"; dlss = "quality"; }
            else if (r.Console == "series-x" && h >= 1400) res = "sx_1080_1440";
            else if (r.Console == "series-x") res = tier >= 5 ? "sx_1080_dlaa" : "sx_720_dlss";
            else res = tier >= 4 ? "ss_1080_dlaa" : "ss_720_dlss";
            r.SetResMode(res);
            if (res == "sx_4k" || res == "sx_1440") r.DlssMode = dlss;
            reasons["res"] = F(lang, "at_why_res", f.DisplayWidth, f.DisplayHeight);

            // upscaler: DLSS on RTX, XeSS on Intel Arc (when the engine and runtime have it), FSR elsewhere
            if (nvidia && f.NvidiaRtx) r.Upscaler = "dlss";
            else if (intel && AmerBackend.HasXess(cur != null ? cur.RunnerPath : null) && File.Exists(Path.Combine(Paths.IntelXeSSDir, "libxess.dll"))) r.Upscaler = "xess";
            else r.Upscaler = "fsr";
            r.DlssPreset = "auto";
            reasons["upscaler"] = S(lang, nvidia && f.NvidiaRtx ? "at_why_up_dlss" : (r.Upscaler == "xess" ? "at_why_up_xess" : "at_why_up_fsr"));

            // frame generation: 2x; DLSS-G on RTX 40+, XeSS FG on RTX 20/30 (measured lighter than DLSS-G INT8 there), FSR else
            if (vram < 7000 && tier <= 1) { r.FgMode = "0"; reasons["fg"] = S(lang, "at_why_fg_off"); }
            else
            {
                r.FgMode = "2";
                if (nvidia && f.NvidiaAdaOrNewer) r.FgType = "dlss";
                else if ((nvidia || intel) && XessFgReady(cur)) r.FgType = "xess";
                else r.FgType = "fsr";
                reasons["fg"] = S(lang, r.FgType == "dlss" ? "at_why_fg_dlss" : (r.FgType == "xess" ? "at_why_fg_xess" : "at_why_fg_fsr"));
            }

            // frame cap (the game's own frames; FG doubles what is shown)
            int hz = f.DisplayHz > 0 ? f.DisplayHz : 60;
            r.FpsCap = tier >= 5 || (tier >= 4 && hz >= 100) ? "60" : (tier >= 3 && hz >= 100 ? "40" : "30");
            reasons["fps"] = F(lang, "at_why_fps", hz);

            // pipelines: all at load (no first-draw hitches) with 30 GB+ RAM
            r.AmerPipelineMode = f.RamGb >= 30 ? "all" : "drawn";
            reasons["pipes"] = F(lang, r.AmerPipelineMode == "all" ? "at_why_pipes_all" : "at_why_pipes_drawn", f.RamGb.ToString("0", CultureInfo.InvariantCulture));

            // texture detail only when the card cannot hold full textures
            r.AmerTextureDetail = vram > 0 && vram < 5500 ? "2" : (vram > 0 && vram < 7500 ? "1" : "full");
            reasons["tex"] = S(lang, r.AmerTextureDetail == "full" ? "at_why_tex_full" : "at_why_tex_low");

            // Ray Reconstruction: kept as chosen on strong RTX cards, off below (-18% FPS on the RTX 3060)
            r.DlssRr = nvidia && f.NvidiaRtx && tier >= 4 && cur != null && cur.DlssRr;
            reasons["rr"] = S(lang, nvidia && f.NvidiaRtx && tier >= 4 ? "at_why_rr_keep" : "at_why_rr_off");
            r.NormalizeState();
            return r;
        }

        static void CopyPicture(LauncherConfig from, LauncherConfig to)
        {
            if (from == null) return;
            to.Language = from.Language; to.RunnerPath = from.RunnerPath; to.GameDir = from.GameDir;
            to.Console = from.Console; to.Ps5Pro = from.Ps5Pro; to.ResMode = from.ResMode; to.DlssMode = from.DlssMode;
            to.Upscaler = from.Upscaler; to.DlssPreset = from.DlssPreset; to.FgMode = from.FgMode; to.FgType = from.FgType;
            to.FpsCap = from.FpsCap; to.AmerPipelineMode = from.AmerPipelineMode; to.AmerTextureDetail = from.AmerTextureDetail;
            to.DlssRr = from.DlssRr;
        }

        static string ConsoleText(LauncherConfig c) { return c.Ps5Pro && c.Console == "series-x" ? "PS5 Pro" : (c.Console == "series-x" ? "Xbox Series X" : "Xbox Series S"); }
        static string ResText(LauncherConfig c)
        {
            string i, o, s, cli;
            c.GetResolutionInfo(out i, out o, out s, out cli);
            Func<string, string> shortRes = delegate(string x)
            {
                var m = Regex.Match(x ?? "", @"\(([^)]+)\)");
                return m.Success ? m.Groups[1].Value : (x ?? "");
            };
            string a = shortRes(i), b = shortRes(o);
            return (a == b ? b + " native" : a + " -> " + b) + (c.DlssMode != "off" ? " (" + c.DlssMode + ")" : "");
        }
        static string FgText(string lang, LauncherConfig c) { return c.FgMode == "0" ? S(lang, "at_off") : c.FgMode + "x " + (c.FgType ?? "auto").ToUpperInvariant(); }
        static string CapText(string lang, LauncherConfig c) { return c.FpsCap == "1000" ? S(lang, "at_uncapped") : c.FpsCap + " FPS"; }
        static string TexText(string lang, LauncherConfig c) { return c.AmerTextureDetail == "1" ? S(lang, "amer_tex_1") : (c.AmerTextureDetail == "2" ? S(lang, "amer_tex_2") : S(lang, "amer_tex_full")); }

        public static List<TuneRecommendation> Recommend(LauncherConfig cur, HardwareFacts f)
        {
            string lang = cur != null ? cur.Language : "id";
            Dictionary<string, string> why;
            var r = RecommendedConfig(cur, f, out why);
            var list = new List<TuneRecommendation>();
            Action<string, string, string, string, string> add = delegate(string key, string label, string c, string rec, string reason)
            {
                list.Add(new TuneRecommendation { Key = key, Label = label, Current = c, Recommended = rec, Reason = reason });
            };
            add("console", S(lang, "at_rec_console"), ConsoleText(cur), ConsoleText(r), why["console"]);
            add("res", S(lang, "at_rec_res"), ResText(cur), ResText(r), why["res"]);
            add("upscaler", S(lang, "at_rec_upscaler"), (cur.Upscaler ?? "auto").ToUpperInvariant(), r.Upscaler.ToUpperInvariant(), why["upscaler"]);
            add("fg", S(lang, "at_rec_fg"), FgText(lang, cur), FgText(lang, r), why["fg"]);
            add("fps", S(lang, "at_rec_fps"), CapText(lang, cur), CapText(lang, r), why["fps"]);
            add("pipes", S(lang, "at_rec_pipes"), cur.AmerPipelineMode == "all" ? S(lang, "amer_pipes_all") : S(lang, "amer_pipes_drawn"),
                r.AmerPipelineMode == "all" ? S(lang, "amer_pipes_all") : S(lang, "amer_pipes_drawn"), why["pipes"]);
            add("tex", S(lang, "at_rec_tex"), TexText(lang, cur), TexText(lang, r), why["tex"]);
            if (f.GpuVendor == "nvidia")
                add("rr", S(lang, "at_rec_rr"), S(lang, cur.DlssRr ? "at_on" : "at_off"), S(lang, r.DlssRr ? "at_on" : "at_off"), why["rr"]);
            return list;
        }

        /// <summary>Sets the recommended values on <paramref name="cfg"/> (the caller saves).</summary>
        public static void ApplyRecommended(LauncherConfig cfg, HardwareFacts f)
        {
            Dictionary<string, string> why;
            var r = RecommendedConfig(cfg, f, out why);
            cfg.SetConsole(r.Ps5Pro ? "ps5-pro" : r.Console);
            cfg.SetResMode(r.ResMode);
            cfg.DlssMode = r.DlssMode;
            cfg.Upscaler = r.Upscaler;
            cfg.DlssPreset = r.DlssPreset;
            cfg.FgMode = r.FgMode;
            if (r.FgMode != "0") cfg.FgType = r.FgType;
            cfg.FpsCap = r.FpsCap;
            cfg.AmerPipelineMode = r.AmerPipelineMode;
            cfg.AmerTextureDetail = r.AmerTextureDetail;
            cfg.DlssRr = r.DlssRr;
            cfg.NormalizeState();
            WriteState("applied", DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
        }

        public static TuneReport Run(LauncherConfig cfg)
        {
            var rep = new TuneReport();
            rep.Facts = Detect(cfg);
            rep.Checks = RunChecks(cfg, rep.Facts);
            try { rep.Recommendations = Recommend(cfg, rep.Facts); } catch { }
            Last = rep;
            return rep;
        }

        // ---- fixes ---------------------------------------------------------------------------------------------

        /// <summary>Fixes that need no administrator rights; returns what was done.</summary>
        public static List<string> FixUser(LauncherConfig cfg, IEnumerable<string> ids, HardwareFacts f)
        {
            var done = new List<string>();
            var set = new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase);
            if (set.Contains("cache_ssd") && cfg != null)
            {
                bool isLarp = cfg.EngineChoice == "larp" || AmerBackend.IsLarpEngine(cfg.RunnerPath);
                string ssdDir = StorageProbe.RecommendedSsdCacheDir(CoreServices.GetCacheDir(cfg), isLarp);
                if (!string.IsNullOrEmpty(ssdDir))
                {
                    CoreServices.SetCustomCacheDirForActiveEngine(cfg, ssdDir);
                    try { Directory.CreateDirectory(ssdDir); } catch { }
                    done.Add("cache_ssd: " + ssdDir);
                }
            }
            if (set.Contains("compat"))
            {
                try
                {
                    using (var k = Registry.CurrentUser.OpenSubKey(LayersKey, true))
                    {
                        if (k != null) foreach (string n in CompatLayerHits(Registry.CurrentUser, cfg)) { k.DeleteValue(n, false); done.Add("compat: " + Path.GetFileName(n)); }
                    }
                }
                catch { }
            }
            if (set.Contains("gpu_pref") && cfg != null && !string.IsNullOrEmpty(cfg.RunnerPath))
            {
                try
                {
                    string exe = Path.GetFullPath(cfg.RunnerPath);
                    string cur = GpuPrefValue(exe);
                    var sb = new StringBuilder("GpuPreference=2;");
                    foreach (string part in cur.Split(';'))
                        if (part.Trim().Length > 0 && !part.Trim().StartsWith("GpuPreference", StringComparison.OrdinalIgnoreCase)) sb.Append(part).Append(';');
                    using (var k = Registry.CurrentUser.CreateSubKey(GpuPrefKey)) k.SetValue(exe, sb.ToString(), RegistryValueKind.String);
                    done.Add("gpu_pref");
                }
                catch { }
            }
            if (set.Contains("power"))
            {
                RunHidden("powercfg.exe", "/setactive 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c", 5000);
                done.Add("power");
            }
            if (set.Contains("memory"))
            {
                try { Process.Start(new ProcessStartInfo("SystemPropertiesPerformance.exe") { UseShellExecute = true }); done.Add("memory: dialog"); } catch { }
            }
            if (set.Contains("driver"))
            {
                try { Process.Start(new ProcessStartInfo("https://www.nvidia.com/en-us/geforce/drivers/") { UseShellExecute = true }); done.Add("driver: page"); } catch { }
            }
            if (set.Contains("cpu") && cfg != null && f != null && f.CpuX86V3)
            {
                string want = f.CpuAlderLake ? "adl" : "generic";   // the fastest build this CPU can run
                if (InstallEngineBuild(cfg.RunnerPath, want) == null) done.Add("cpu: " + want);
            }
            return done;
        }

        /// <summary>Runs in the elevated copy (--autotune-fix-elevated): NVIDIA profile, DirectX cache cleanup, HKLM
        /// compat layers, HAGS. Returns 0 when everything asked was done.</summary>
        public static int FixElevated(string idsCsv, string runner)
        {
            var set = new HashSet<string>((idsCsv ?? "").Split(','), StringComparer.OrdinalIgnoreCase);
            int failed = 0;
            if (set.Contains("nv_cache") && !string.IsNullOrEmpty(runner) && File.Exists(runner))
            {
                try
                {
                    var psi = new ProcessStartInfo(runner, "nvprofile") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(runner) };
                    using (var p = Process.Start(psi)) { if (p == null || !p.WaitForExit(60000) || p.ExitCode != 0) failed++; }
                }
                catch { failed++; }
            }
            if (set.Contains("dx_autoclean"))
            {
                try { using (var k = Registry.LocalMachine.CreateSubKey(DxCacheKey)) k.SetValue("Autorun", 0, RegistryValueKind.DWord); }
                catch { failed++; }
            }
            if (set.Contains("compat"))
            {
                try
                {
                    using (var k = Registry.LocalMachine.OpenSubKey(LayersKey, true))
                    {
                        var cfg = new LauncherConfig { RunnerPath = runner };
                        if (k != null) foreach (string n in CompatLayerHits(Registry.LocalMachine, cfg)) k.DeleteValue(n, false);
                    }
                }
                catch { failed++; }
            }
            if (set.Contains("hags"))
            {
                try { using (var k = Registry.LocalMachine.CreateSubKey(@"SYSTEM\CurrentControlSet\Control\GraphicsDrivers")) k.SetValue("HwSchMode", 2, RegistryValueKind.DWord); }
                catch { failed++; }
            }
            return failed == 0 ? 0 : 1;
        }

        /// <summary>One UAC prompt for all administrator fixes; false when declined or failed.</summary>
        public static bool RequestElevated(IEnumerable<string> ids, string runner)
        {
            string csv = string.Join(",", ids.ToArray());
            if (csv.Length == 0) return true;
            try
            {
                string self = Process.GetCurrentProcess().MainModule.FileName;
                var psi = new ProcessStartInfo(self, "--autotune-fix-elevated " + csv + " \"" + (runner ?? "") + "\"")
                {
                    Verb = "runas", UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden
                };
                using (var p = Process.Start(psi))
                {
                    if (p == null) return false;
                    p.WaitForExit(120000);
                    return p.HasExited && p.ExitCode == 0;
                }
            }
            catch { return false; }   // UAC declined
        }

        /// <summary>Fixes the given checks: user-level ones at once, administrator ones behind one UAC prompt.</summary>
        public static string Fix(LauncherConfig cfg, IEnumerable<TuneCheck> checks, HardwareFacts f, bool allowUac)
        {
            var list = checks.Where(c => c.FixLabel != null).ToList();
            var done = FixUser(cfg, list.Select(c => c.Id), f);
            var admin = list.Where(c => c.FixNeedsAdmin).Select(c => c.Id).Distinct().ToList();
            string result = done.Count > 0 ? string.Join(", ", done.ToArray()) : "";
            if (admin.Count > 0)
            {
                if (!allowUac) return result + (result.Length > 0 ? "; " : "") + "admin: " + string.Join(",", admin.ToArray()) + " (pending)";
                bool ok = RequestElevated(admin, cfg != null ? cfg.RunnerPath : null);
                result += (result.Length > 0 ? "; " : "") + "admin " + string.Join(",", admin.ToArray()) + (ok ? " ok" : " declined/failed");
                if (!ok) WriteState("uac_declined", DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            }
            return result;
        }

        /// <summary>The UAC prompt of the automatic fix is offered at most once a day after the user declined it.</summary>
        public static bool UacAllowedToday()
        {
            string v;
            return !ReadState().TryGetValue("uac_declined", out v) || v != DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        public static string FormatReport(TuneReport r)
        {
            var sb = new StringBuilder();
            var f = r.Facts;
            sb.AppendLine("CPU=" + f.CpuName + " cores=" + f.CpuCores + " threads=" + f.CpuThreads + " x86-64-v3=" + f.CpuX86V3 + " alderlake-features=" + f.CpuAlderLake);
            sb.AppendLine("RAM_GB=" + f.RamGb.ToString("0.0", CultureInfo.InvariantCulture) + " COMMIT_GB=" + f.CommitLimitGb.ToString("0.0", CultureInfo.InvariantCulture));
            sb.AppendLine("GPU=" + f.GpuName + " vendor=" + f.GpuVendor + " vram_mb=" + f.VramMb + " driver=" + f.DriverVersion + " tier=" + f.GpuTier + " adapters=" + f.HardwareAdapters + " ada+=" + f.NvidiaAdaOrNewer);
            sb.AppendLine("DISPLAY=" + f.DisplayWidth + "x" + f.DisplayHeight + "@" + f.DisplayHz + " OS=" + f.OsText);
            sb.AppendLine("CACHE=" + f.CacheDir + " free_gb=" + f.CacheFreeGb.ToString("0.0", CultureInfo.InvariantCulture) + " HAGS=" + f.HwSchMode + " POWER=" + f.PowerPlanName + " high=" + f.PowerPlanHigh);
            foreach (var c in r.Checks) sb.AppendLine("CHECK " + c.Id + "=" + c.Status + (c.FixLabel != null ? " fix" + (c.FixNeedsAdmin ? "(admin)" : "") + (c.AutoFix ? "(auto)" : "") : "") + " | " + c.Detail);
            foreach (var x in r.Recommendations) sb.AppendLine("REC " + x.Key + ": " + x.Current + " -> " + x.Recommended + (x.Differs ? "  *" : ""));
            return sb.ToString();
        }
    }
}
