using GHelper.USB;
using NvAPIWrapper.Native;

namespace GHelper.Gpu.NVidia
{
    // Core voltage of the XG Mobile card. NVML does not offer it, so NvAPI is opened for one reading and closed again.
    // Only the Monitor window asks for it, so nothing is read while that window is closed.
    public static class EgpuVoltage
    {
        // One NvAPI conversation with the card at a time (shared with the clock window)
        public static readonly SemaphoreSlim Card = new(1, 1);

        const int RetryMs = 15_000;  // pause after a failed reading
        const int FreshMs = 5_000;   // an older value is not shown

        private static long _retryAt, _readAt;
        private static int _milliVolts;

        public static int? MilliVolts =>
            Volatile.Read(ref _milliVolts) is > 0 and int mV && Environment.TickCount64 - Interlocked.Read(ref _readAt) < FreshMs ? mV : null;

        // Call from a background thread
        public static void Refresh()
        {
            if (EgpuMonitor.State is null || Environment.TickCount64 < Interlocked.Read(ref _retryAt)) return;
            if (!Card.Wait(0)) return;

            bool open = false;
            int mV = 0;
            try
            {
                if (!XGM.IsConnected()) return;
                GeneralApi.Initialize();
                open = true;
                // This laptop has no other NVIDIA card, so the first one is the XG Mobile's
                var cards = GPUApi.EnumPhysicalGPUs();
                if (cards.Length > 0) mV = (int)(GPUApi.GetCurrentVoltage(cards[0]).ValueInMicroVolt / 1000);
            }
            catch (Exception ex)
            {
                Logger.WriteLine("eGPU voltage: " + NvError.Text(ex));
            }
            finally
            {
                if (open) try { GeneralApi.Unload(); } catch { }
                Volatile.Write(ref _milliVolts, mV);
                Interlocked.Exchange(ref _readAt, Environment.TickCount64);
                if (mV <= 0) Interlocked.Exchange(ref _retryAt, Environment.TickCount64 + RetryMs);
                Card.Release();
            }
        }
    }
}
