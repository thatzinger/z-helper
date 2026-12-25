namespace GHelper.Peripherals.Headset.Models
{
    // ROG Cetra Open Wireless (USB dongle).
    // Same packet layout as the other headsets, but different command numbers: for example the usual
    // battery read is "protocol version" here, and the usual lighting write would change Immersion Mode.
    // So commands of the base class are blocked, and only the ones listed below can reach the earphones.
    public class CetraOpen : AsusHeadset
    {
        private const byte GetCommand = 0x12, SetCommand = 0x51;

        private const byte DeviceInfo = 0x00, ConnectionStatus = 0x01, PowerSaving = 0x10, ChargingStatus = 0x11, BatteryLevel = 0x12,
            Prompt = 0x20, EqualizerStatus = 0x24, EqualizerConfig = 0x25, AutoVolumeStatus = 0x26, PhantomBassStatus = 0x27,
            ImmersionStatus = 0x28, EqualizerProfile = 0x2D, AudioProfileConfig = 0x2E, LightingStatus = 0x30, LightingConfig = 0x31, LightingEffect = 0x34;

        // Settings only. Reset, pairing and firmware commands are deliberately not here.
        private static readonly byte[] writable = { PowerSaving, Prompt, EqualizerStatus, EqualizerConfig, AutoVolumeStatus,
            PhantomBassStatus, ImmersionStatus, EqualizerProfile, AudioProfileConfig, LightingStatus, LightingConfig, LightingEffect };

        public static readonly string[] AudioProfiles = { "Communication", "Flat", "FPS", "Immersive", "Movie", "Music", "Customize 1", "Customize 2", "Customize 3" };
        private const int FirstCustomProfile = 6;
        private const int MaxGain = 24;

        // The earphones keep one list of equalizers for all sound profiles. This is the only one meant for editing:
        // changing another, such as Default, would change every sound profile that uses it.
        private const byte CustomEqualizer = 8;

        public int AudioProfile { get; private set; }
        public bool PhantomBass { get; private set; }
        public bool Immersion { get; private set; }
        public bool AutoVolume { get; private set; }
        public string Firmware { get; private set; } = "";

        // ASUS's own sound profiles are left as they are, only the Customize ones can be edited
        public bool CanEditEqualizer => AudioProfile >= FirstCustomProfile;

        private int left = -1, right = -1, box = -1;
        private byte equalizerProfile = 1;
        private byte lowBatteryVoice = 1;

        public CetraOpen() : base(0x0B05, 0x1CAC)
        {
        }

        public override string GetDisplayName() => "ROG Cetra Open";

        public override HeadsetLightingMode[] SupportedLightingModes() =>
            new[] { HeadsetLightingMode.Static, HeadsetLightingMode.Breathing, HeadsetLightingMode.Strobing, HeadsetLightingMode.ColorCycle };

        public override int MaxEqualizerGain() => MaxGain;
        public override (string Name, byte[] Gains)[] EqualizerPresets => Array.Empty<(string, byte[])>();
        public override bool HasSidetone() => false;
        public override bool HasNoiseReduction() => false;
        public override bool HasReset() => false;

        // Anything the base class sends ends here
        protected override byte[]? WriteForResponse(byte[] packet)
        {
            Logger.WriteLine(GetDisplayName() + ": blocked a command meant for other headsets: " + BitConverter.ToString(packet, 0, Math.Min(packet.Length, 6)));
            return null;
        }

        private byte[]? Ask(byte key, params byte[] data) =>
            base.WriteForResponse(new byte[] { reportId, GetCommand, key, 0x00, 0x00 }.Concat(data).ToArray());

        private bool Send(byte key, params byte[] data)
        {
            if (!writable.Contains(key)) return false;
            return base.WriteForResponse(new byte[] { reportId, SetCommand, key, 0x00, 0x00 }.Concat(data).ToArray()) is not null;
        }

        private static byte Flag(bool on) => (byte)(on ? 1 : 0);

        public override void SynchronizeDevice()
        {
            ReadBattery();
            if (!IsDeviceReady) return;
            ReadInfo();
            ReadLighting();
            ReadAudio();
            ReadPower();
        }

        public override void ReadBattery()
        {
            byte[]? connection = Ask(ConnectionStatus);
            byte[]? level = connection is not null && connection[5] != 0 ? Ask(BatteryLevel) : null;

            left = Level(level, 5);
            right = Level(level, 6);
            box = Level(level, 7);

            int[] buds = new[] { left, right }.Where(b => b > 0).ToArray();
            bool ok = buds.Length > 0;
            Battery = ok ? buds.Min() : -1;
            Charging = ok && Ask(ChargingStatus) is byte[] charging && charging[5] != 0;

            SetDeviceReady(ok);
            if (ok) OnBatteryUpdated();
        }

        private static int Level(byte[]? response, int index) =>
            response is not null && response[index] <= 100 ? response[index] : -1;

        public override string BatteryText()
        {
            var parts = new List<string>();
            if (left > 0) parts.Add("L " + left + "%");
            if (right > 0) parts.Add("R " + right + "%");
            if (box > 0) parts.Add("Case " + box + "%");
            return string.Join("   ", parts);
        }

        private void ReadInfo()
        {
            byte[]? info = Ask(DeviceInfo);
            if (info is null) return;
            // 3 bytes each for earbuds, dongle and case, lowest part first and written in hex
            Firmware = $"{info[7]:X}.{info[6]:X}.{info[5]:X2}";
            if (info[15] >= 1 && info[15] <= 4) effect = (HeadsetLightingMode)info[15];
            if (info[17] < AudioProfiles.Length) AudioProfile = info[17];
        }

        private bool ReadPower()
        {
            byte[]? power = Ask(PowerSaving);
            if (power is null) return false;
            SleepTimer = power[5];
            LowBatteryWarning = power[6];
            lowBatteryVoice = power[7];
            return true;
        }

        public override void SetEnergySettings(int lowBatteryWarning, int sleepTimer)
        {
            Send(PowerSaving, (byte)sleepTimer, (byte)lowBatteryWarning, lowBatteryVoice);
            ReadPower();
        }

        // Spoken or beeped warning; the percentage above only controls the blinking light
        public bool LowBatterySound => lowBatteryVoice != 0;

        public void SetLowBatterySound(bool on)
        {
            if (!ReadPower()) return; // the three settings travel together, so the other two must be current
            Send(PowerSaving, (byte)SleepTimer, (byte)LowBatteryWarning, (byte)(on ? 1 : 0));
            ReadPower();
        }

        public override void ReadLighting()
        {
            byte[]? status = Ask(LightingStatus);
            ReadEffect(effect);
            LightingMode = status is not null && status[5] == 0 ? HeadsetLightingMode.Off : effect;
        }

        private void ReadEffect(HeadsetLightingMode mode)
        {
            byte[]? config = Ask(LightingConfig, (byte)mode);
            if (config is null) return;
            Brightness = Math.Min(config[6], (byte)100);
            LightingColor = Color.FromArgb(config[7], config[8], config[9]);
        }

        public override void SetLighting(HeadsetLightingMode mode, int brightness, Color color)
        {
            if (mode == HeadsetLightingMode.Off)
            {
                Send(LightingStatus, 0);
                ReadLighting();
                return;
            }

            if (!SupportedLightingModes().Contains(mode)) return;
            if (LightingMode == HeadsetLightingMode.Off) Send(LightingStatus, 1);

            // Every effect remembers its own colour. Colour cycle has none, so its black is never carried over.
            if (mode != effect && Send(LightingEffect, (byte)mode)) effect = mode;
            bool black = color.R == 0 && color.G == 0 && color.B == 0;
            if (mode == HeadsetLightingMode.ColorCycle) color = Color.Black;
            else if (black)
            {
                ReadEffect(mode);
                color = LightingColor;
            }

            brightness = (int)Math.Round(Math.Clamp(brightness, 0, 100) / 10.0) * 10;
            Send(LightingConfig, (byte)mode, (byte)brightness, color.R, color.G, color.B);
            ReadLighting();
        }

        public override void ReadAudio()
        {
            if (!IsDeviceReady) return;

            byte[]? config = Ask(AudioProfileConfig, (byte)AudioProfile);
            if (config is not null)
            {
                PhantomBass = config[5] == 1;
                EqualizerEnabled = config[6] == 1;
                equalizerProfile = config[7];
                for (int i = 0; i < Math.Min((int)config[8], 10); i++)
                {
                    int band = config[9 + i * 2];
                    if (band < EqualizerGains.Length) EqualizerGains[band] = Math.Min(config[10 + i * 2], (byte)MaxGain);
                }
            }

            if (Ask(AutoVolumeStatus) is byte[] auto) AutoVolume = auto[5] == 1;
            if (Ask(ImmersionStatus) is byte[] immersion) Immersion = immersion[5] == 1;
            if (Ask(Prompt) is byte[] prompt) VoicePrompt = prompt[5];
        }

        public void SetAudioProfile(int profile)
        {
            if (profile < 0 || profile >= AudioProfiles.Length) return;
            if (Send(AudioProfileConfig, (byte)profile)) AudioProfile = profile;
            ReadAudio();
        }

        public void SetPhantomBass(bool on)
        {
            Send(PhantomBassStatus, (byte)AudioProfile, Flag(on));
            ReadAudio();
        }

        public void SetImmersion(bool on)
        {
            Send(ImmersionStatus, Flag(on));
            ReadAudio();
        }

        public void SetAutoVolume(bool on)
        {
            Send(AutoVolumeStatus, Flag(on));
            ReadAudio();
        }

        public override void SetVoicePrompt(int value)
        {
            Send(Prompt, (byte)value);
            ReadAudio();
        }

        public override void SetEqualizer(bool enabled)
        {
            Send(EqualizerStatus, (byte)AudioProfile, Flag(enabled));
            ReadAudio();
        }

        public override void SetEqualizerBand(int band, int gain)
        {
            if (!CanEditEqualizer) return;
            if (!EqualizerEnabled) Send(EqualizerStatus, (byte)AudioProfile, 1);
            if (equalizerProfile != CustomEqualizer && !UseCustomEqualizer()) return;
            WriteBand(band, gain);
            ReadAudio();
        }

        // Switches this sound profile to the Customize equalizer, starting from the curve on screen
        private bool UseCustomEqualizer()
        {
            if (!Send(EqualizerProfile, CustomEqualizer)) return false;
            equalizerProfile = CustomEqualizer;
            for (int band = 0; band < EqualizerGains.Length; band++) WriteBand(band, EqualizerGains[band]);
            return true;
        }

        private void WriteBand(int band, int gain) =>
            Send(EqualizerConfig, (byte)AudioProfile, CustomEqualizer, 1, (byte)band, (byte)Math.Clamp(gain, 0, MaxGain));

        public override void SetEqualizerGains(byte[] gains)
        {
            if (!CanEditEqualizer) return;
            for (int band = 0; band < gains.Length; band++) SetEqualizerBand(band, gains[band]);
        }
    }
}
