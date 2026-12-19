using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace GarudaLauncher
{
    public sealed class MemoryHealthInfo
    {
        public long TotalPhysMb = 0;
        public long AvailPhysMb = 0;
        public long TotalCommitMb = 0;
        public long AvailCommitMb = 0;
        public uint MemoryLoadPct = 0;
    }

    public sealed class VramSnapshot
    {
        public bool Valid = false;
        public long DedicatedTotalMb = 0;
        public long LocalUsageMb = 0;
        public long LocalBudgetMb = 0;
        public long NonLocalUsageMb = 0;
        public long NonLocalBudgetMb = 0;
        public long SharedTotalMb = 0;
        public bool ReBarDetected = false;
        public string DriverVersionText = "";
        public DateTime SampledUtc = DateTime.UtcNow;
    }

    public sealed class PipelineCacheSnapshot
    {
        public string CacheDir = "";
        public string PipelinesDir = "";
        public string ManifestPath = "";
        public bool ManifestExists = false;
        public bool FullPrecompileComplete = false;
        public long CompiledRecipeCount = 0;
        public string TranslatorBuildKey = "";
        public string RootAbiVersion = "";
        public string UmdDriverVersion = "";
        public string AdapterId = "";
        public long DrawnCount = 0;
        public long MaskedCount = 0;
        public int BlobStoreDirs = 0;
        public bool BinaryKeyMatches = false;
        public string LiveTranslatorKey = "";
    }

    public sealed class BenchSummary
    {
        public bool HasData = false;
        public string SourceFile = "";
        public int SampleFrames = 0;
        public double BaseAvgFps = 0;
        public double BaseP50Ms = 0;
        public double BaseP95Ms = 0;
        public double BaseP99Ms = 0;
        public double BaseMaxMs = 0;
        public int FramesOver33Ms = 0;
        public int FramesOver250Ms = 0;
        public bool HasFgInfo = false;
        public string FgSummaryText = "";
        public List<double> SparkMs = new List<double>();
    }

    public sealed class IntegrityItem
    {
        public string Label = "";
        public string FilePath = "";
        public bool Exists = false;
        public bool PeValid = false;
        public long SizeBytes = 0;
        public string Sha256 = "";
    }

    public sealed class ReleaseIntegritySnapshot
    {
        public List<IntegrityItem> Items = new List<IntegrityItem>();
        public int ValidShaderDxilCount = 0;
        public int ForeignShaderCount = 0;
        public int VerifiedRuntimes = 0;
        public int TotalRuntimes = 0;
    }

    public static class DiagnosticsProbe
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        private const int RelationProcessorCore = 0;

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetLogicalProcessorInformationEx(
            int relationshipType, IntPtr buffer, ref uint returnLength);

        [DllImport("powrprof.dll")]
        private static extern uint PowerGetActiveScheme(IntPtr userRootPowerKey, out IntPtr activePolicyGuid);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr hMem);

        private static readonly Guid GuidPowerSaver = new Guid("a1841308-3541-4fab-bc81-f71556f20b4a");
        private static readonly Guid GuidBalanced = new Guid("381b4222-f694-41f0-9685-ff5bb260df2e");
        private static readonly Guid GuidHighPerf = new Guid("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");
        private static readonly Guid GuidUltimatePerf = new Guid("e9a42b02-d5df-448d-aa00-03f14749eb61");

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DXGI_ADAPTER_DESC1_EX
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string Description;
            public uint VendorId;
            public uint DeviceId;
            public uint SubSysId;
            public uint Revision;
            public UIntPtr DedicatedVideoMemory;
            public UIntPtr DedicatedSystemMemory;
            public UIntPtr SharedSystemMemory;
            public uint AdapterLuidLow;
            public int AdapterLuidHigh;
            public uint Flags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DXGI_QUERY_VIDEO_MEMORY_INFO
        {
            public ulong Budget;
            public ulong CurrentUsage;
            public ulong AvailableForReservation;
            public ulong CurrentReservation;
        }

        [ComImport, Guid("770aae78-f26f-4dba-a829-253c83d1b387"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IDXGIFactory1Ex
        {
            [PreserveSig] int SetPrivateData(ref Guid name, uint dataSize, IntPtr data);
            [PreserveSig] int SetPrivateDataInterface(ref Guid name, IntPtr unk);
            [PreserveSig] int GetPrivateData(ref Guid name, ref uint dataSize, IntPtr data);
            [PreserveSig] int GetParent(ref Guid riid, out IntPtr parent);
            [PreserveSig] int EnumAdapters(uint adapter, out IntPtr ppAdapter);
            [PreserveSig] int MakeWindowAssociation(IntPtr hwnd, uint flags);
            [PreserveSig] int GetWindowAssociation(out IntPtr hwnd);
            [PreserveSig] int CreateSwapChain(IntPtr device, IntPtr desc, out IntPtr swapChain);
            [PreserveSig] int CreateSoftwareAdapter(IntPtr module, out IntPtr adapter);
            [PreserveSig] int EnumAdapters1(uint adapter, out IDXGIAdapter1Ex ppAdapter);
            [PreserveSig] int IsCurrent();
        }

        [ComImport, Guid("29038f61-3839-4626-91fd-086879011a05"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IDXGIAdapter1Ex
        {
            [PreserveSig] int SetPrivateData(ref Guid name, uint dataSize, IntPtr data);
            [PreserveSig] int SetPrivateDataInterface(ref Guid name, IntPtr unk);
            [PreserveSig] int GetPrivateData(ref Guid name, ref uint dataSize, IntPtr data);
            [PreserveSig] int GetParent(ref Guid riid, out IntPtr parent);
            [PreserveSig] int EnumOutputs(uint output, out IntPtr ppOutput);
            [PreserveSig] int GetDesc(IntPtr desc);
            [PreserveSig] int CheckInterfaceSupport(ref Guid ifaceName, out long umdVersion);
            [PreserveSig] int GetDesc1(out DXGI_ADAPTER_DESC1_EX desc);
        }

        [ComImport, Guid("645967A4-1392-4310-A798-8053CE3E93FD"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IDXGIAdapter3Ex
        {
            // IDXGIObject (4)
            [PreserveSig] int SetPrivateData(ref Guid name, uint dataSize, IntPtr data);
            [PreserveSig] int SetPrivateDataInterface(ref Guid name, IntPtr unk);
            [PreserveSig] int GetPrivateData(ref Guid name, ref uint dataSize, IntPtr data);
            [PreserveSig] int GetParent(ref Guid riid, out IntPtr parent);
            // IDXGIAdapter (3)
            [PreserveSig] int EnumOutputs(uint output, out IntPtr ppOutput);
            [PreserveSig] int GetDesc(IntPtr desc);
            [PreserveSig] int CheckInterfaceSupport(ref Guid ifaceName, out long umdVersion);
            // IDXGIAdapter1 (1)
            [PreserveSig] int GetDesc1(out DXGI_ADAPTER_DESC1_EX desc);
            // IDXGIAdapter2 (1)
            [PreserveSig] int GetDesc2(IntPtr desc2);
            // IDXGIAdapter3 (5)
            [PreserveSig] int RegisterHardwareContentProtectionTeardownStatusEvent(IntPtr hEvent, out uint cookie);
            [PreserveSig] int UnregisterHardwareContentProtectionTeardownStatus(uint cookie);
            [PreserveSig] int QueryVideoMemoryInfo(uint nodeIndex, int memorySegmentGroup, out DXGI_QUERY_VIDEO_MEMORY_INFO info);
            [PreserveSig] int SetVideoMemoryReservation(uint nodeIndex, int memorySegmentGroup, ulong reservation);
            [PreserveSig] int RegisterVideoMemoryBudgetChangeNotificationEvent(IntPtr hEvent, out uint cookie);
            [PreserveSig] int UnregisterVideoMemoryBudgetChangeNotification(uint cookie);
        }

        [DllImport("dxgi.dll")]
        private static extern int CreateDXGIFactory1(ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppFactory);

        private static int PopCount64(ulong v)
        {
            int c = 0;
            while (v != 0)
            {
                v &= (v - 1);
                c++;
            }
            return c;
        }

        public static MemoryHealthInfo QueryMemoryHealth()
        {
            var res = new MemoryHealthInfo();
            try
            {
                var st = new MEMORYSTATUSEX();
                st.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
                if (GlobalMemoryStatusEx(ref st))
                {
                    res.TotalPhysMb = (long)(st.ullTotalPhys >> 20);
                    res.AvailPhysMb = (long)(st.ullAvailPhys >> 20);
                    res.TotalCommitMb = (long)(st.ullTotalPageFile >> 20);
                    res.AvailCommitMb = (long)(st.ullAvailPageFile >> 20);
                    res.MemoryLoadPct = st.dwMemoryLoad;
                }
            }
            catch { }
            return res;
        }

        public static void ProbeCpuTopology(SystemStatus st)
        {
            int totalLogical = Environment.ProcessorCount;
            st.FastCores = 0;
            st.FastLogical = 0;
            st.SlowCores = 0;
            st.SlowLogical = 0;
            st.IsHybridCpu = false;

            IntPtr buf = IntPtr.Zero;
            try
            {
                uint len = 0;
                GetLogicalProcessorInformationEx(RelationProcessorCore, IntPtr.Zero, ref len);
                if (len > 0 && len < (4u << 20))
                {
                    buf = Marshal.AllocHGlobal((int)len);
                    if (GetLogicalProcessorInformationEx(RelationProcessorCore, buf, ref len))
                    {
                        var coreClasses = new List<byte>();
                        var coreLogical = new List<int>();
                        byte maxClass = 0;
                        byte minClass = 255;

                        int off = 0;
                        while (off + 8 <= (int)len)
                        {
                            int rel = Marshal.ReadInt32(buf, off);
                            int size = Marshal.ReadInt32(buf, off + 4);
                            if (size <= 8 || off + size > (int)len) break;
                            if (rel == RelationProcessorCore && size >= 48)
                            {
                                // PROCESSOR_RELATIONSHIP begins at off + 8:
                                // byte Flags (off+8), byte EfficiencyClass (off+9), byte[20] Reserved, ushort GroupCount (off+30)
                                // GROUP_AFFINITY[0] begins at off + 32: UIntPtr Mask (8 bytes on x64)
                                byte eff = Marshal.ReadByte(buf, off + 9);
                                ushort groupCount = (ushort)Marshal.ReadInt16(buf, off + 30);
                                int logical = 0;
                                for (int g = 0; g < groupCount; g++)
                                {
                                    int gOff = off + 32 + g * 16;
                                    if (gOff + 8 <= off + size)
                                    {
                                        ulong mask = (ulong)Marshal.ReadInt64(buf, gOff);
                                        logical += PopCount64(mask);
                                    }
                                }
                                if (logical <= 0) logical = 1;
                                coreClasses.Add(eff);
                                coreLogical.Add(logical);
                                if (eff > maxClass) maxClass = eff;
                                if (eff < minClass) minClass = eff;
                            }
                            off += size;
                        }

                        if (coreClasses.Count > 0)
                        {
                            if (maxClass > minClass)
                            {
                                st.IsHybridCpu = true;
                                for (int i = 0; i < coreClasses.Count; i++)
                                {
                                    if (coreClasses[i] == maxClass)
                                    {
                                        st.FastCores++;
                                        st.FastLogical += coreLogical[i];
                                    }
                                    else
                                    {
                                        st.SlowCores++;
                                        st.SlowLogical += coreLogical[i];
                                    }
                                }
                            }
                            else
                            {
                                st.FastCores = coreClasses.Count;
                                st.FastLogical = totalLogical;
                            }
                        }
                    }
                }
            }
            catch { }
            finally
            {
                if (buf != IntPtr.Zero) Marshal.FreeHGlobal(buf);
            }

            if (st.IsHybridCpu)
            {
                st.CpuSummary = string.Format(CultureInfo.InvariantCulture,
                    "Hybrid {0}P ({1}T) + {2}E ({3}T) = {4}T  •  Win11 CpuSets",
                    st.FastCores, st.FastLogical, st.SlowCores, st.SlowLogical, totalLogical);
            }
            else
            {
                st.CpuSummary = string.Format(CultureInfo.InvariantCulture,
                    "{0} Cores / {1} Logical Threads",
                    Math.Max(1, st.FastCores), totalLogical);
            }
        }

        public static bool ProbeHagsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", false))
                {
                    if (key != null)
                    {
                        object v = key.GetValue("HwSchMode");
                        if (v != null && Convert.ToInt32(v, CultureInfo.InvariantCulture) == 2) return true;
                    }
                }
            }
            catch { }
            return false;
        }

        public static void ProbePowerPlan(SystemStatus st)
        {
            st.PowerPlanText = "Balanced";
            st.PowerPlanHigh = false;
            IntPtr pGuid = IntPtr.Zero;
            try
            {
                if (PowerGetActiveScheme(IntPtr.Zero, out pGuid) == 0 && pGuid != IntPtr.Zero)
                {
                    byte[] bytes = new byte[16];
                    Marshal.Copy(pGuid, bytes, 0, 16);
                    var g = new Guid(bytes);
                    if (g == GuidHighPerf)
                    {
                        st.PowerPlanText = "High Performance";
                        st.PowerPlanHigh = true;
                    }
                    else if (g == GuidUltimatePerf)
                    {
                        st.PowerPlanText = "Ultimate Performance";
                        st.PowerPlanHigh = true;
                    }
                    else if (g == GuidPowerSaver)
                    {
                        st.PowerPlanText = "Power Saver (Not Recommended)";
                        st.PowerPlanHigh = false;
                    }
                    else if (g == GuidBalanced)
                    {
                        st.PowerPlanText = "Balanced";
                        st.PowerPlanHigh = true;
                    }
                    else
                    {
                        st.PowerPlanText = "Custom (" + g.ToString("D").Substring(0, 8) + ")";
                        st.PowerPlanHigh = true;
                    }
                }
            }
            catch { }
            finally
            {
                if (pGuid != IntPtr.Zero) LocalFree(pGuid);
            }
        }

        public static VramSnapshot QueryLiveVram()
        {
            var snap = new VramSnapshot();
            object factoryObj = null;
            try
            {
                Guid iid = new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
                if (CreateDXGIFactory1(ref iid, out factoryObj) != 0 || factoryObj == null) return snap;
                var factory = (IDXGIFactory1Ex)factoryObj;

                IDXGIAdapter1Ex bestAdapter = null;
                DXGI_ADAPTER_DESC1_EX bestDesc = new DXGI_ADAPTER_DESC1_EX();
                ulong bestVram = 0;

                for (uint i = 0; i < 16; i++)
                {
                    IDXGIAdapter1Ex ad = null;
                    int hr = factory.EnumAdapters1(i, out ad);
                    if (hr != 0 || ad == null) break;
                    DXGI_ADAPTER_DESC1_EX desc;
                    if (ad.GetDesc1(out desc) == 0 && (desc.Flags & 2u) == 0)
                    {
                        ulong vram = desc.DedicatedVideoMemory.ToUInt64();
                        if (bestAdapter == null || vram > bestVram)
                        {
                            if (bestAdapter != null) try { Marshal.ReleaseComObject(bestAdapter); } catch { }
                            bestAdapter = ad;
                            bestDesc = desc;
                            bestVram = vram;
                            continue;
                        }
                    }
                    try { Marshal.ReleaseComObject(ad); } catch { }
                }

                if (bestAdapter != null)
                {
                    try
                    {
                        snap.DedicatedTotalMb = (long)(bestDesc.DedicatedVideoMemory.ToUInt64() >> 20);
                        snap.SharedTotalMb = (long)(bestDesc.SharedSystemMemory.ToUInt64() >> 20);

                        // Query UMD version via CheckInterfaceSupport(IDXGIDevice)
                        try
                        {
                            Guid dxgiDevIid = new Guid("54ec77fa-1377-44e6-8c32-88fd5f44c84c");
                            long umd = 0;
                            if (bestAdapter.CheckInterfaceSupport(ref dxgiDevIid, out umd) == 0 && umd != 0)
                            {
                                ulong u = (ulong)umd;
                                snap.DriverVersionText = string.Format(CultureInfo.InvariantCulture,
                                    "{0}.{1}.{2}.{3}",
                                    (u >> 48) & 0xFFFF, (u >> 32) & 0xFFFF, (u >> 16) & 0xFFFF, u & 0xFFFF);
                            }
                        }
                        catch { }

                        // Query IDXGIAdapter3::QueryVideoMemoryInfo for LOCAL (0) and NON_LOCAL (1)
                        IntPtr unk = Marshal.GetIUnknownForObject(bestAdapter);
                        try
                        {
                            Guid iid3 = new Guid("645967A4-1392-4310-A798-8053CE3E93FD");
                            IntPtr ptr3 = IntPtr.Zero;
                            if (Marshal.QueryInterface(unk, ref iid3, out ptr3) == 0 && ptr3 != IntPtr.Zero)
                            {
                                try
                                {
                                    var ad3 = (IDXGIAdapter3Ex)Marshal.GetObjectForIUnknown(ptr3);
                                    try
                                    {
                                        DXGI_QUERY_VIDEO_MEMORY_INFO localInfo;
                                        if (ad3.QueryVideoMemoryInfo(0, 0, out localInfo) == 0)
                                        {
                                            snap.LocalBudgetMb = (long)(localInfo.Budget >> 20);
                                            snap.LocalUsageMb = (long)(localInfo.CurrentUsage >> 20);
                                            snap.Valid = true;
                                        }
                                        DXGI_QUERY_VIDEO_MEMORY_INFO nonLocalInfo;
                                        if (ad3.QueryVideoMemoryInfo(0, 1, out nonLocalInfo) == 0)
                                        {
                                            snap.NonLocalBudgetMb = (long)(nonLocalInfo.Budget >> 20);
                                            snap.NonLocalUsageMb = (long)(nonLocalInfo.CurrentUsage >> 20);
                                        }
                                    }
                                    finally
                                    {
                                        try { Marshal.ReleaseComObject(ad3); } catch { }
                                    }
                                }
                                finally
                                {
                                    Marshal.Release(ptr3);
                                }
                            }
                        }
                        finally
                        {
                            Marshal.Release(unk);
                        }
                    }
                    finally
                    {
                        try { Marshal.ReleaseComObject(bestAdapter); } catch { }
                    }
                }
            }
            catch { }
            finally
            {
                if (factoryObj != null) try { Marshal.ReleaseComObject(factoryObj); } catch { }
            }
            snap.SampledUtc = DateTime.UtcNow;
            return snap;
        }

        public static void EnrichSystemStatus(SystemStatus st)
        {
            if (st == null) return;
            ProbeCpuTopology(st);
            st.HagsEnabled = ProbeHagsEnabled();
            ProbePowerPlan(st);
            var vram = QueryLiveVram();
            if (vram.DedicatedTotalMb > 0)
            {
                st.VramTotalMb = (int)Math.Min(int.MaxValue, vram.DedicatedTotalMb);
                st.VramUsedMb = (int)Math.Min(int.MaxValue, vram.LocalUsageMb);
                // Keep GpuText non-identifying (capacity & budget tier only)
                st.GpuText = string.Format(CultureInfo.InvariantCulture,
                    "D3D12 Dedicated {0} MiB (Budget {1} MiB)",
                    vram.DedicatedTotalMb, vram.LocalBudgetMb);
            }
        }

        public static long GetDriveFreeGb(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path)) return -1;
                string root = Path.GetPathRoot(Path.GetFullPath(path));
                if (string.IsNullOrEmpty(root)) return -1;
                var di = new DriveInfo(root);
                return di.AvailableFreeSpace >> 30;
            }
            catch { return -1; }
        }
    }

    public static class PipelineCacheInspector
    {
        private static string ExtractJsonString(string json, string key)
        {
            if (string.IsNullOrEmpty(json)) return "";
            var m = Regex.Match(json, "\"" + Regex.Escape(key) + "\"\\s*:\\s*\"([^\"]*)\"");
            return m.Success ? m.Groups[1].Value : "";
        }

        private static long ExtractJsonLong(string json, string key)
        {
            if (string.IsNullOrEmpty(json)) return 0;
            var m = Regex.Match(json, "\"" + Regex.Escape(key) + "\"\\s*:\\s*(-?\\d+)");
            long v;
            return (m.Success && long.TryParse(m.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) ? v : 0;
        }

        private static bool ExtractJsonBool(string json, string key)
        {
            if (string.IsNullOrEmpty(json)) return false;
            var m = Regex.Match(json, "\"" + Regex.Escape(key) + "\"\\s*:\\s*(true|false)");
            return m.Success && string.Equals(m.Groups[1].Value, "true", StringComparison.OrdinalIgnoreCase);
        }

        private static long CountNonEmptyLines(string path)
        {
            try
            {
                if (!File.Exists(path)) return 0;
                long c = 0;
                using (var sr = new StreamReader(path, Encoding.UTF8))
                {
                    string line;
                    while ((line = sr.ReadLine()) != null)
                    {
                        if (line.Trim().Length > 0) c++;
                    }
                }
                return c;
            }
            catch { return 0; }
        }

        public static PipelineCacheSnapshot Inspect(LauncherConfig cfg)
        {
            var snap = new PipelineCacheSnapshot();
            try
            {
                snap.CacheDir = CoreServices.GetCacheDir(cfg);
                snap.PipelinesDir = Path.Combine(snap.CacheDir, "pipelines");
                snap.ManifestPath = Path.Combine(snap.PipelinesDir, "precompile-manifest.json");
                string transTxt = Path.Combine(snap.CacheDir, "translator.txt");
                if (File.Exists(transTxt))
                {
                    string raw = File.ReadAllText(transTxt, Encoding.UTF8).Trim();
                    string[] toks = raw.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    if (toks.Length > 0) snap.LiveTranslatorKey = toks[0];
                }

                if (File.Exists(snap.ManifestPath))
                {
                    snap.ManifestExists = true;
                    string json = File.ReadAllText(snap.ManifestPath, Encoding.UTF8);
                    snap.FullPrecompileComplete = ExtractJsonBool(json, "full_precompile_complete");
                    snap.CompiledRecipeCount = ExtractJsonLong(json, "compiled_recipe_count");
                    snap.TranslatorBuildKey = ExtractJsonString(json, "translator_build_key");
                    long abi = ExtractJsonLong(json, "root_abi_version");
                    snap.RootAbiVersion = abi > 0 ? abi.ToString(CultureInfo.InvariantCulture) : ExtractJsonString(json, "root_abi_version");
                    snap.AdapterId = ExtractJsonString(json, "adapter_id");
                    long umdRaw = ExtractJsonLong(json, "umd_driver_version");
                    if (umdRaw > 0)
                    {
                        ulong u = (ulong)umdRaw;
                        snap.UmdDriverVersion = string.Format(CultureInfo.InvariantCulture,
                            "{0}.{1}.{2}.{3}",
                            (u >> 48) & 0xFFFF, (u >> 32) & 0xFFFF, (u >> 16) & 0xFFFF, u & 0xFFFF);
                    }
                    else
                    {
                        snap.UmdDriverVersion = ExtractJsonString(json, "umd_driver_version");
                    }
                }

                snap.DrawnCount = CountNonEmptyLines(Path.Combine(snap.PipelinesDir, "drawn-pipelines.txt"));
                snap.MaskedCount = CountNonEmptyLines(Path.Combine(snap.PipelinesDir, "masked-pipelines.txt"));
                if (Directory.Exists(snap.PipelinesDir))
                {
                    snap.BlobStoreDirs = Directory.GetDirectories(snap.PipelinesDir, "blobs-windows-v1-*").Length;
                }

                // Fast check whether runner binary carries the same frozen translator key
                string checkKey = !string.IsNullOrEmpty(snap.LiveTranslatorKey) ? snap.LiveTranslatorKey : snap.TranslatorBuildKey;
                if (!string.IsNullOrEmpty(checkKey) && checkKey.Length >= 16 && !string.IsNullOrEmpty(cfg.RunnerPath) && File.Exists(cfg.RunnerPath))
                {
                    string prefix = checkKey.Split(' ')[0];
                    if (prefix.Length >= 32)
                    {
                        byte[] needle = Encoding.ASCII.GetBytes(prefix);
                        snap.BinaryKeyMatches = FileContainsAsciiBytes(cfg.RunnerPath, needle);
                    }
                }
            }
            catch { }
            return snap;
        }

        private static bool FileContainsAsciiBytes(string path, byte[] needle)
        {
            try
            {
                const int Chunk = 1 << 20;
                byte[] buf = new byte[Chunk + needle.Length];
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    int carry = 0;
                    while (true)
                    {
                        int n = fs.Read(buf, carry, Chunk);
                        if (n <= 0) return false;
                        int total = carry + n;
                        int limit = total - needle.Length;
                        byte first = needle[0];
                        for (int i = 0; i <= limit; i++)
                        {
                            if (buf[i] != first) continue;
                            bool ok = true;
                            for (int j = 1; j < needle.Length; j++)
                            {
                                if (buf[i + j] != needle[j]) { ok = false; break; }
                            }
                            if (ok) return true;
                        }
                        carry = Math.Min(needle.Length - 1, total);
                        if (carry > 0) Buffer.BlockCopy(buf, total - carry, buf, 0, carry);
                    }
                }
            }
            catch { return false; }
        }
    }

    public static class BenchMetricsReader
    {
        public static BenchSummary ReadLatest(LauncherConfig cfg)
        {
            var res = new BenchSummary();
            try
            {
                var candidates = new List<FileInfo>();
                string[] dirs = new[]
                {
                    Paths.LogsDir,
                    @"F:\project_six\evidence"
                };
                for (int d = 0; d < dirs.Length; d++)
                {
                    if (!Directory.Exists(dirs[d])) continue;
                    try
                    {
                        string[] csvs = Directory.GetFiles(dirs[d], "*frames*.csv", d == 0 ? SearchOption.TopDirectoryOnly : SearchOption.AllDirectories);
                        for (int i = 0; i < csvs.Length; i++) candidates.Add(new FileInfo(csvs[i]));
                        string[] benchCsvs = Directory.GetFiles(dirs[d], "bench-*.csv", SearchOption.TopDirectoryOnly);
                        for (int i = 0; i < benchCsvs.Length; i++) candidates.Add(new FileInfo(benchCsvs[i]));
                    }
                    catch { }
                }

                if (candidates.Count == 0) return res;
                candidates.Sort(delegate(FileInfo a, FileInfo b) { return b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc); });
                FileInfo latest = candidates[0];
                res.SourceFile = latest.FullName;

                var intervals = new List<double>(4096);
                using (var sr = new StreamReader(latest.FullName, Encoding.UTF8))
                {
                    string header = sr.ReadLine();
                    if (string.IsNullOrEmpty(header)) return res;
                    string[] cols = header.Split(',');
                    int msCol = -1;
                    int dtCol = -1;
                    for (int i = 0; i < cols.Length; i++)
                    {
                        string c = cols[i].Trim().ToLowerInvariant();
                        if (c == "frame_ms" || c == "dt_ms" || c == "interval_ms" || c == "ms") msCol = i;
                        else if (c == "dt_us" || c == "interval_us") dtCol = i;
                    }
                    if (msCol < 0 && dtCol < 0 && cols.Length >= 2) msCol = 1;

                    string line;
                    while ((line = sr.ReadLine()) != null)
                    {
                        string[] parts = line.Split(',');
                        double val = 0;
                        if (msCol >= 0 && msCol < parts.Length && double.TryParse(parts[msCol].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out val))
                        {
                            if (val > 0.1 && val < 30000.0) intervals.Add(val);
                        }
                        else if (dtCol >= 0 && dtCol < parts.Length && double.TryParse(parts[dtCol].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out val))
                        {
                            double ms = val / 1000.0;
                            if (ms > 0.1 && ms < 30000.0) intervals.Add(ms);
                        }
                    }
                }

                if (intervals.Count < 10) return res;
                // Keep last 4000 frames for representative pacing summary
                int start = Math.Max(0, intervals.Count - 4000);
                var slice = intervals.GetRange(start, intervals.Count - start);
                res.SampleFrames = slice.Count;

                // Build 80-point sparkline downsampled cleanly
                int points = Math.Min(80, slice.Count);
                for (int i = 0; i < points; i++)
                {
                    int idx = (i * (slice.Count - 1)) / Math.Max(1, points - 1);
                    res.SparkMs.Add(slice[idx]);
                }

                double sum = 0;
                for (int i = 0; i < slice.Count; i++)
                {
                    double ms = slice[i];
                    sum += ms;
                    if (ms > 33.333) res.FramesOver33Ms++;
                    if (ms > 250.0) res.FramesOver250Ms++;
                }
                double meanMs = sum / slice.Count;
                res.BaseAvgFps = meanMs > 0 ? (1000.0 / meanMs) : 0;

                slice.Sort();
                res.BaseP50Ms = slice[(slice.Count - 1) * 50 / 100];
                res.BaseP95Ms = slice[(slice.Count - 1) * 95 / 100];
                res.BaseP99Ms = slice[(slice.Count - 1) * 99 / 100];
                res.BaseMaxMs = slice[slice.Count - 1];
                res.HasData = true;

                // Keep FG strictly separate — report active launcher FG config
                if (cfg != null && cfg.FgMode != "0")
                {
                    res.HasFgInfo = true;
                    string bk = (cfg.FgType == "fsr" || cfg.FgType == "fsr4") ? "FSR 3.1"
                        : (cfg.FgType == "xess" ? "XeSS FG" : "DLSS-G");
                    res.FgSummaryText = string.Format(CultureInfo.InvariantCulture,
                        "{0} {1}x (Displayed ~{2:F1} FPS — separate from Base FPS)",
                        bk, cfg.FgMode, res.BaseAvgFps * int.Parse(cfg.FgMode, CultureInfo.InvariantCulture));
                }
                else
                {
                    res.HasFgInfo = false;
                    res.FgSummaryText = "Frame Generation OFF (Pure Base Rendered FPS)";
                }
            }
            catch { }
            return res;
        }
    }

    public static class ReleaseIntegrityAuditor
    {
        // Strict VODKA `8ad015a` shader filename predicate: never touch custom non-shader files.
        private static readonly Regex ReleaseShaderRx = new Regex(
            @"^[0-9a-f]{16}\.(vertex|pixel|compute|mesh|amplification|geometry|hull|domain)\.(hlsl|dxil|meta)$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static bool IsReleaseShaderName(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return false;
            return ReleaseShaderRx.IsMatch(fileName);
        }

        /// Hardcoded read-only path guard enforcing GEMINI.md §2 protected directories.
        public static bool IsProtectedPath(string fullPath)
        {
            if (string.IsNullOrWhiteSpace(fullPath)) return true;
            string norm;
            try { norm = Path.GetFullPath(fullPath).TrimEnd('\\', '/').ToLowerInvariant(); }
            catch { return true; }

            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData).TrimEnd('\\', '/').ToLowerInvariant();
            string[] protectedRoots = new[]
            {
                localApp + @"\garuda\data\7952987a\saves",
                localApp + @"\garuda\data\7952987a\storage",
                localApp + @"\garuda\save-backups",
                localApp + @"\garuda\nvidia-sdk",
                localApp + @"\garuda\amd-fidelityfx",
                localApp + @"\garuda\mfg-unlocker",
                @"c:\games\project",
                @"f:\larp-1.2.3",
                @"f:\larp-720p-runtime"
            };
            for (int i = 0; i < protectedRoots.Length; i++)
            {
                string r = protectedRoots[i];
                if (norm == r || norm.StartsWith(r + "\\", StringComparison.Ordinal)) return true;
            }
            return false;
        }

        public static bool HasValidPeHeader(string filePath)
        {
            try
            {
                if (!File.Exists(filePath)) return false;
                var fi = new FileInfo(filePath);
                if (fi.Length < 64) return false;
                byte[] hdr = new byte[2];
                using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    if (fs.Read(hdr, 0, 2) != 2) return false;
                }
                return hdr[0] == (byte)'M' && hdr[1] == (byte)'Z';
            }
            catch { return false; }
        }

        public static string ComputeSha256(string filePath)
        {
            try
            {
                using (var sha = SHA256.Create())
                using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    byte[] h = sha.ComputeHash(fs);
                    var sb = new StringBuilder(h.Length * 2);
                    for (int i = 0; i < h.Length; i++) sb.Append(h[i].ToString("x2", CultureInfo.InvariantCulture));
                    return sb.ToString();
                }
            }
            catch { return ""; }
        }

        /// Atomic pre-mutation staged verifier (`vodka 2e252a4` concept): validates that every
        /// staged file is non-empty, has valid PE header (if `.exe`/`.dll`), and matches expected
        /// SHA-256 BEFORE touching any destination path; strictly blocks protected paths.
        public static bool VerifyAndPromoteStagedFiles(
            string stageDir,
            string destDir,
            IDictionary<string, string> expectedSha256ByRelPath,
            out string error)
        {
            error = "";
            if (IsProtectedPath(destDir))
            {
                error = "Destination path is read-only protected by Garuda safety guard.";
                return false;
            }
            if (!Directory.Exists(stageDir) || expectedSha256ByRelPath == null || expectedSha256ByRelPath.Count == 0)
            {
                error = "Stage directory or manifest is empty.";
                return false;
            }

            // Pass 1: Verify every single staged artifact BEFORE mutating destination.
            foreach (var kv in expectedSha256ByRelPath)
            {
                string staged = Path.Combine(stageDir, kv.Key);
                if (!File.Exists(staged))
                {
                    error = "Incomplete stage: missing " + kv.Key;
                    return false;
                }
                var fi = new FileInfo(staged);
                if (fi.Length <= 0)
                {
                    error = "Corrupt zero-byte file in stage: " + kv.Key;
                    return false;
                }
                string ext = Path.GetExtension(staged).ToLowerInvariant();
                if ((ext == ".exe" || ext == ".dll") && !HasValidPeHeader(staged))
                {
                    error = "Invalid PE header in stage: " + kv.Key;
                    return false;
                }
                if (!string.IsNullOrEmpty(kv.Value))
                {
                    string got = ComputeSha256(staged);
                    if (!string.Equals(got, kv.Value.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        error = "SHA-256 mismatch for " + kv.Key;
                        return false;
                    }
                }
            }

            // Pass 2: Promote verified files atomically.
            Directory.CreateDirectory(destDir);
            foreach (var kv in expectedSha256ByRelPath)
            {
                string src = Path.Combine(stageDir, kv.Key);
                string dst = Path.Combine(destDir, kv.Key);
                if (IsProtectedPath(dst))
                {
                    error = "Refused write to protected path: " + dst;
                    return false;
                }
                string parent = Path.GetDirectoryName(dst);
                if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
                File.Copy(src, dst, true);
            }
            return true;
        }

        private static IntegrityItem InspectBinary(string label, string path)
        {
            var it = new IntegrityItem { Label = label, FilePath = path ?? "" };
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return it;
            it.Exists = true;
            try
            {
                it.SizeBytes = new FileInfo(path).Length;
                it.PeValid = HasValidPeHeader(path);
                it.Sha256 = ComputeSha256(path);
            }
            catch { }
            return it;
        }

        public static ReleaseIntegritySnapshot Inspect(LauncherConfig cfg, List<RuntimePackageStatus> runtimes)
        {
            var snap = new ReleaseIntegritySnapshot();
            string runner = cfg != null ? cfg.RunnerPath : "";
            string launcherExe = Path.Combine(Paths.RepoRoot, "Garuda-Launcher.exe");
            string d3d12Core = Path.Combine(Paths.GetD3D12Dir(runner), "D3D12Core.dll");

            snap.Items.Add(InspectBinary("garuda.exe", runner));
            snap.Items.Add(InspectBinary("Garuda-Launcher.exe", launcherExe));
            snap.Items.Add(InspectBinary("D3D12Core.dll", d3d12Core));

            var shAudit = ShaderReplaceAuditor.Inspect(runner);
            snap.ValidShaderDxilCount = shAudit.ValidCount;
            snap.ForeignShaderCount = shAudit.ForeignFiles.Count;

            if (runtimes != null)
            {
                snap.TotalRuntimes = runtimes.Count;
                for (int i = 0; i < runtimes.Count; i++)
                {
                    if (runtimes[i].State == RuntimeState.Verified) snap.VerifiedRuntimes++;
                }
            }
            return snap;
        }

        /// Exports sanitized diagnostics bundle to `logs\garuda-diag-<timestamp>.zip`
        /// (strictly excluding save files, storage, and personal credentials).
        public static string ExportDiagnosticsZip(LauncherConfig cfg, SystemStatus sys, List<RuntimePackageStatus> runtimes)
        {
            Directory.CreateDirectory(Paths.LogsDir);
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string stage = Path.Combine(Paths.LogsDir, ".diag-stage-" + stamp);
            string zipPath = Path.Combine(Paths.LogsDir, "garuda-diag-" + stamp + ".zip");
            try
            {
                Directory.CreateDirectory(stage);
                // 1. Safe summary text
                var mem = DiagnosticsProbe.QueryMemoryHealth();
                var vram = DiagnosticsProbe.QueryLiveVram();
                var cache = PipelineCacheInspector.Inspect(cfg);
                var integ = Inspect(cfg, runtimes);
                var sb = new StringBuilder();
                sb.AppendLine("GARUDA Diagnostics Snapshot (" + stamp + ")");
                sb.AppendLine("CPU Topology: " + (sys != null ? sys.CpuSummary : ""));
                sb.AppendLine("HAGS: " + (sys != null && sys.HagsEnabled ? "Enabled" : "Disabled"));
                sb.AppendLine("Power Plan: " + (sys != null ? sys.PowerPlanText : ""));
                sb.AppendLine("NV Shader Heap: " + (sys != null ? sys.NvHeapText : ""));
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "RAM: {0} MiB avail / {1} MiB total ({2}% load), Commit avail: {3} MiB",
                    mem.AvailPhysMb, mem.TotalPhysMb, mem.MemoryLoadPct, mem.AvailCommitMb));
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "VRAM Local: {0} / {1} MiB (Dedicated {2} MiB), Non-Local: {3} / {4} MiB",
                    vram.LocalUsageMb, vram.LocalBudgetMb, vram.DedicatedTotalMb, vram.NonLocalUsageMb, vram.NonLocalBudgetMb));
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "Pipeline Cache: complete={0}, recipes={1}, drawn={2}, masked={3}, keyMatch={4}",
                    cache.FullPrecompileComplete, cache.CompiledRecipeCount, cache.DrawnCount, cache.MaskedCount, cache.BinaryKeyMatches));
                sb.AppendLine("Runtimes Verified: " + integ.VerifiedRuntimes + "/" + integ.TotalRuntimes);
                for (int i = 0; i < integ.Items.Count; i++)
                {
                    var it = integ.Items[i];
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "SHA256 [{0}]: {1} (exists={2}, pe={3}, bytes={4})",
                        it.Label, it.Sha256, it.Exists, it.PeValid, it.SizeBytes));
                }
                File.WriteAllText(Path.Combine(stage, "system-summary.txt"), sb.ToString(), Paths.Utf8NoBom);

                // 2. Copy non-sensitive config & manifest files
                if (File.Exists(Paths.SettingsFile)) File.Copy(Paths.SettingsFile, Path.Combine(stage, "garuda-settings.txt"), true);
                if (File.Exists(Paths.TitleSettingsFile)) File.Copy(Paths.TitleSettingsFile, Path.Combine(stage, "settings.ini"), true);
                if (!string.IsNullOrEmpty(cache.ManifestPath) && File.Exists(cache.ManifestPath))
                    File.Copy(cache.ManifestPath, Path.Combine(stage, "precompile-manifest.json"), true);

                // 3. Copy latest launcher/game log if present in logs\
                string[] logs = Directory.GetFiles(Paths.LogsDir, "garuda-*.log");
                if (logs.Length > 0)
                {
                    Array.Sort(logs, StringComparer.OrdinalIgnoreCase);
                    string newest = logs[logs.Length - 1];
                    File.Copy(newest, Path.Combine(stage, Path.GetFileName(newest)), true);
                }

                if (File.Exists(zipPath)) File.Delete(zipPath);
                ZipFile.CreateFromDirectory(stage, zipPath, CompressionLevel.Optimal, false);
                return zipPath;
            }
            finally
            {
                try { if (Directory.Exists(stage)) Directory.Delete(stage, true); } catch { }
            }
        }
    }
}
