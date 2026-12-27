// Reference : thanks to https://github.com/RomanYazvinsky/ for initial discovery of XGM payloads

using GHelper.Helpers;
using HidSharp;
using System.Text;

namespace GHelper.USB
{
    public static class XGM
    {
        const byte XGM_REPORT_ID = 0x5e;
        const int ASUS_ID = 0x0b05;
        static readonly int[] deviceIds = { 0x1970, 0x1a9a, 0x1C28, 0x1C29, 0x1BC1 };

        public static HidDevice? GetDevice()
        {
            try
            {
                /*
                var devices = DeviceList.Local.GetHidDevices(ASUS_ID).Where(device =>
                    deviceIds.Contains(device.ProductID) &&
                    device.CanOpen &&
                    device.GetMaxFeatureReportLength() >= 300);

                foreach (var device in devices)
                {
                    var report = device.GetReportDescriptor().TryGetReport(ReportType.Feature, XGM_REPORT_ID, out _);
                    Logger.WriteLine($"Found XGM Device: PID={device.ProductID}, MaxFeatureReportLength={device.GetMaxFeatureReportLength()}, Report={report}");
                }
                */
                return DeviceList.Local.GetHidDevices(ASUS_ID).FirstOrDefault(device =>
                    deviceIds.Contains(device.ProductID) &&
                    device.CanOpen &&
                    device.GetMaxFeatureReportLength() >= 300);
            }
            catch (Exception ex)
            {
                Logger.WriteLine($"Error getting XGM device: {ex}");
                return null;
            }
        }

        public static bool IsConnected()
        {
            return GetDevice() is not null;
        }

        private static readonly object _lock = new();

        public static void Write(byte[] data)
        {
            lock (_lock) try
            {
                HidDevice? device = GetDevice();
                if (device is null)
                {
                    Look(false);
                    Logger.WriteLine("XGM SUB device not found");
                    return;
                }
                if (!Look(true)) return; // still settling: everything is sent once it is done

                using (HidStream hidStream = device.Open())
                {
                    byte[] payload = new byte[300];
                    data.CopyTo(payload, 0);
                    hidStream.SetFeature(payload);
                    Logger.WriteLine($"XGM-{device.ProductID}|{device.GetMaxFeatureReportLength()}:{BitConverter.ToString(data)}");
                }
            }
            catch (Exception ex)
            {
                Logger.WriteLine($"Error accessing XGM device: {ex}");
            }

        }

        // Fan speed in RPM and fan noise in dBA, as the dock reports them. This is a question with an answer, it changes nothing.
        public static (int rpm, double noise)? GetFanSpeed()
        {
            byte[] question = [XGM_REPORT_ID, 0xc0, 0x01, 0x01];
            lock (_lock) try
            {
                HidDevice? device = GetDevice();
                if (!Look(device is not null) || device is null) return null;

                using HidStream stream = device.Open();
                byte[] packet = new byte[device.GetMaxFeatureReportLength()];
                question.CopyTo(packet, 0);
                stream.SetFeature(packet);

                byte[] answer = new byte[packet.Length];
                answer[0] = XGM_REPORT_ID;
                stream.GetFeature(answer);
                // another program may have asked the dock something in between
                if (!answer.AsSpan(0, 4).SequenceEqual(question)) return null;
                return (answer[12] | answer[13] << 8, (answer[20] | answer[21] << 8) / 10.0);
            }
            catch (Exception) // the dock can vanish at any moment
            {
                return null;
            }
        }

        // The graphics card is still joining when the dock shows up, so nothing at all is sent for a while.
        // Every command passes through Look, whichever part of the app it comes from.
        public const int SettleSeconds = 20;
        private static readonly SettleGate gate = new(SettleSeconds * 1000);

        private static bool Look(bool connected)
        {
            if (gate.Update(connected))
            {
                Logger.WriteLine($"XG Mobile connected, leaving it alone for {SettleSeconds} seconds");
                int mine = gate.Arrivals;
                Task.Run(() => Settle(mine));
            }
            return gate.Ready;
        }

        private static void Settle(int mine)
        {
            while (mine == gate.Arrivals && !gate.Ready)
            {
                Thread.Sleep(500);
                gate.Update(IsConnected());
                if (!gate.Present)
                {
                    Logger.WriteLine("XG Mobile dropped out before it had settled");
                    return;
                }
            }
            if (mine != gate.Arrivals) return; // it dropped out and came back, which has its own wait

            Logger.WriteLine("XG Mobile settled, sending its light and fan settings");
            Greet();
            if (IsLightOn && LightOwnMode is null) Aura.ApplyAura();
            else ApplyOwnLight();
            if (AppConfig.IsApplyFans() && AppConfig.Is("xgm_fan")) SetFan(AppConfig.GetFanConfig(AsusFan.XGM));
            else Reset();
        }

        private static void Greet()
        {
            Write(Encoding.ASCII.GetBytes("^ASUS Tech.Inc."));
            Write([XGM_REPORT_ID, 0xE4, 0x02]);
            Light(IsLightOn);
        }

        public static void Init() => DeviceChanged();

        public static void DeviceChanged()
        {
            Task.Run(() =>
            {
                if (!Look(IsConnected())) return;
                Greet();
                ApplyOwnLight();
            });
        }

        public static bool IsLightOn => AppConfig.Is("xmg_light");

        // null: the dock follows the keyboard
        public static AuraMode? LightOwnMode => AppConfig.Get("xgm_light_mode", -1) switch
        {
            < 0 => null,
            (int)AuraMode.AuraRainbow => AuraMode.AuraStrobe, // saved before it was known that the dock strobes on 3
            int mode => (AuraMode)mode,
        };

        // Effects of the 2025 dock (tried on a GC34): 0 static, 1 breathe, 2 colour cycle, 3 strobe.
        // It has no known rainbow, and the keyboard's number for strobe leaves it dark.
        private static AuraMode DockMode(AuraMode mode) => mode switch
        {
            AuraMode.AuraBreathe => mode,
            AuraMode.AuraColorCycle or AuraMode.AuraRainbow => AuraMode.AuraColorCycle,
            AuraMode.AuraStrobe => (AuraMode)3,
            _ => AuraMode.AuraStatic,
        };

        public static Color LightColor => Color.FromArgb(AppConfig.Get("xgm_light_color", Color.White.ToArgb()));

        private static void ApplyOwnLight()
        {
            if (IsLightOn && LightOwnMode is AuraMode mode) LightMode(mode, LightColor, LightColor, 0xeb);
        }

        public static void Light(bool status)
        {
            Write([XGM_REPORT_ID, 0xc5, status ? (byte)0x50 : (byte)0]);
            Write([XGM_REPORT_ID, 0xbd, 0x00, status ? (byte)0x01 : (byte)0x00]);
        }

        public static void LightBrightness(int brightness)
        {
            Task.Run(() =>
            {
                if (IsConnected())
                {
                    Write([XGM_REPORT_ID, 0xba, 0xc5, 0xc4, (byte)brightness]);
                }
            });
        }

        public static void LightMode(AuraMode mode, Color color, Color color2, int speed)
        {
            Task.Run(() =>
            {
                if (IsConnected())
                {
                    var msg = Aura.AuraMessage(DockMode(mode), color, color2, speed);
                    msg[0] = XGM_REPORT_ID;
                    Write(msg);
                    Write([XGM_REPORT_ID, 0xb4]);
                    Write([XGM_REPORT_ID, 0xb5]);
                }
            });
        }

        public static void InitLight()
        {
            Task.Run(() =>
            {
                if (!IsConnected()) return;
                Light(IsLightOn);
                if (IsLightOn && LightOwnMode is null) Aura.ApplyAura();
                else ApplyOwnLight();
            });
        }

        public static void NotifyShutdown()
        {
            if (IsConnected()) Write([XGM_REPORT_ID, 0xE4, 0x01]);
        }

        public static void Reset()
        {
            Task.Run(() =>
            {
                if (IsConnected()) Write([XGM_REPORT_ID, 0xd1, 0x02]);
            });
        }

        public static void SetFan(byte[] curve)
        {
            Task.Run(() =>
            {
                if (AsusACPI.IsInvalidCurve(curve)) return;
                if (IsConnected()) Write([XGM_REPORT_ID, 0xd1, 0x01, .. curve]);
            });
        }
    }
}
