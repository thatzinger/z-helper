namespace GHelper.USB
{
    // Keeps track of a device that needs to be left alone for a while each time it arrives
    public class SettleGate(int milliseconds, Func<long>? clock = null)
    {
        private readonly Func<long> now = clock ?? (() => Environment.TickCount64);
        private readonly object sync = new();
        private long since;

        public bool Present { get; private set; }
        public int Arrivals { get; private set; }

        // True when the device has just arrived
        public bool Update(bool connected)
        {
            lock (sync)
            {
                bool arrived = connected && !Present;
                if (arrived)
                {
                    since = now();
                    Arrivals++;
                }
                Present = connected;
                return arrived;
            }
        }

        public bool Ready
        {
            get { lock (sync) return Present && now() - since >= milliseconds; }
        }
    }
}
