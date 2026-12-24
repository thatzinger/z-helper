using GHelper.USB;
using System.Runtime.InteropServices;
using System.Text;

namespace GHelper.Gpu.NVidia
{
    public record EgpuState(string Name, int? Temperature, float? Power, int? Use, int? Clock, int? MemoryClock, int? VramUsed, int? VramTotal);

    // Read-only view of the card inside a connected XG Mobile.
    // The card can vanish at any moment, so NVML is opened and closed for every reading, never kept open,
    // and the caller never waits for it.
    public static class EgpuMonitor
    {
        const string NvmlDll = "nvml.dll";

        [DllImport(NvmlDll)] static extern int nvmlInit_v2();
        [DllImport(NvmlDll)] static extern int nvmlShutdown();
        [DllImport(NvmlDll)] static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);
        [DllImport(NvmlDll)] static extern int nvmlDeviceGetName(IntPtr device, byte[] name, uint length);
        [DllImport(NvmlDll)] static extern int nvmlDeviceGetTemperature(IntPtr device, uint sensorType, out uint temp);
        [DllImport(NvmlDll)] static extern int nvmlDeviceGetPowerUsage(IntPtr device, out uint milliWatts);
        [DllImport(NvmlDll)] static extern int nvmlDeviceGetUtilizationRates(IntPtr device, out Utilization use);
        [DllImport(NvmlDll)] static extern int nvmlDeviceGetClockInfo(IntPtr device, uint type, out uint clock);

        [DllImport(NvmlDll)] static extern int nvmlDeviceGetMemoryInfo_v2(IntPtr device, ref MemoryInfo memory);

        [StructLayout(LayoutKind.Sequential)]
        struct MemoryInfo { public uint Version; public ulong Total, Reserved, Free, Used; }

        [StructLayout(LayoutKind.Sequential)]
        struct Utilization { public uint Gpu; public uint Memory; }

        const int RetryMs = 15_000;   // pause after a failed reading
        const int StuckMs = 6_000;    // a reading older than this is treated as a lost card

        private static int _busy;
        private static long _started;
        private static long _retryAt;

        public static EgpuState? State { get; private set; }

        // Call from a background thread. Returns false when there is nothing new to show.
        public static bool Refresh()
        {
            if (Interlocked.CompareExchange(ref _busy, 1, 0) != 0)
            {
                if (State is null || Environment.TickCount64 - Interlocked.Read(ref _started) < StuckMs) return false;
                Logger.WriteLine("eGPU: reading is stuck, hiding the section");
                State = null;
                return true;
            }

            Interlocked.Exchange(ref _started, Environment.TickCount64);
            try
            {
                EgpuState? before = State;
                State = Read();
                if (before is null != State is null)
                    Logger.WriteLine(State is null ? "eGPU: gone" : $"eGPU: {State.Name}");
                return true;
            }
            finally
            {
                Interlocked.Exchange(ref _busy, 0);
            }
        }

        private static EgpuState? Read()
        {
            if (!XGM.IsConnected())
            {
                _retryAt = 0;
                return null;
            }

            if (Environment.TickCount64 < _retryAt) return null;

            EgpuState? state = null;
            bool open = false;
            try
            {
                open = nvmlInit_v2() == 0;
                // This laptop has no other NVIDIA card, so the first one is the XG Mobile's
                if (open && nvmlDeviceGetHandleByIndex_v2(0, out IntPtr device) == 0)
                {
                    byte[] buffer = new byte[96];
                    if (nvmlDeviceGetName(device, buffer, (uint)buffer.Length) == 0)
                    {
                        int end = Array.IndexOf(buffer, (byte)0);
                        string name = Encoding.ASCII.GetString(buffer, 0, end < 0 ? buffer.Length : end);
                        var memory = new MemoryInfo { Version = (uint)Marshal.SizeOf<MemoryInfo>() | 2 << 24 };
                        bool hasMemory = nvmlDeviceGetMemoryInfo_v2(device, ref memory) == 0;
                        state = new EgpuState(
                            name.Replace("NVIDIA ", "").Replace("GeForce ", "").Replace(" Laptop GPU", ""),
                            nvmlDeviceGetTemperature(device, 0, out uint temp) == 0 ? (int)temp : null,
                            nvmlDeviceGetPowerUsage(device, out uint mW) == 0 ? mW / 1000f : null,
                            nvmlDeviceGetUtilizationRates(device, out Utilization use) == 0 ? (int)use.Gpu : null,
                            nvmlDeviceGetClockInfo(device, 0, out uint clock) == 0 ? (int)clock : null,
                            nvmlDeviceGetClockInfo(device, 2, out uint memClock) == 0 ? (int)memClock : null,
                            hasMemory ? (int)(memory.Used >> 20) : null,
                            hasMemory ? (int)(memory.Total >> 20) : null);
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.WriteLine("eGPU: " + ex.Message);
            }
            finally
            {
                if (open) try { nvmlShutdown(); } catch { }
            }

            if (state is null) _retryAt = Environment.TickCount64 + RetryMs;
            return state;
        }
    }
}
