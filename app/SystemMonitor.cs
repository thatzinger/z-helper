using GHelper.Fan;
using GHelper.Gpu.NVidia;
using GHelper.Helpers;
using GHelper.UI;
using GHelper.USB;
using System.Management;

namespace GHelper
{
    // Live readings of the laptop and of a connected XG Mobile. It only reads, and only while it is open.
    public class SystemMonitor : RForm
    {
        private const int W = 720, RowHeight = 40;

        private record Reading(string Section, string Name, string? Value, int? Percent = null);

        // Thin line that fills up with a percentage
        private class Bar : Control
        {
            private int percent = -1;
            public int Percent { get => percent; set { if (percent == value) return; percent = value; Invalidate(); } }
            public Bar() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true); TabStop = false; }
            protected override void OnPaint(PaintEventArgs e)
            {
                using var back = new SolidBrush(borderMain);
                using var fill = new SolidBrush(percent >= 90 ? colorTurbo : colorStandard);
                e.Graphics.FillRectangle(back, ClientRectangle);
                if (percent > 0) e.Graphics.FillRectangle(fill, 0, 0, Width * Math.Min(percent, 100) / 100, Height);
            }
        }

        private readonly Dictionary<string, Panel> sections = new();
        private readonly Dictionary<string, (Label value, Bar? bar)> rows = new();
        private readonly System.Windows.Forms.Timer timer = new() { Interval = 1000 };
        private static int busy;
        private static string? memorySpeed;

        public SystemMonitor()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(192F, 192F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(W, 200);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Text = "Monitor";

            AddSection("CPU", "Usage%", "Frequency", "Power", "Whole chip power", "Temperature", "Memory speed");
            AddSection("Laptop GPU", "Usage%", "Frequency", "Memory frequency", "Power", "Temperature");
            AddSection("XG Mobile", "Usage%", "Frequency", "Memory frequency", "Power", "Temperature", "Voltage", "Fan", "Fan noise", "Video memory%");
            AddSection("Laptop fans", "Left fan%", "Right fan%");
            AddSection("Memory", "RAM%", "Storage%");
            sections["XG Mobile"].Visible = false;
            FitHeight();
            ResumeLayout(false);

            InitTheme(true);
            timer.Tick += (s, e) => ReadNow();
            Shown += (s, e) => { ReadNow(); timer.Start(); };
            FormClosed += (s, e) => timer.Dispose();
        }

        // A name ending in % gets a bar
        private void AddSection(string name, params string[] names)
        {
            var panel = new Panel { Name = name, AccessibleName = name, AccessibleRole = AccessibleRole.Grouping, Dock = DockStyle.Top, Size = new Size(W, 52 + names.Length * RowHeight + 8) };
            panel.Controls.Add(new Label { Text = name, Name = "title", AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Location = new Point(20, 12) });

            int top = 52;
            foreach (string full in names)
            {
                string row = full.TrimEnd('%');
                var value = new Label { Text = "–", AccessibleName = row, Location = new Point(300, top), Size = new Size(W - 320, 32), TextAlign = ContentAlignment.TopRight };
                Bar? bar = full.EndsWith('%') ? new Bar { Location = new Point(24, top + 33), Size = new Size(W - 48, 4) } : null;
                panel.Controls.Add(new Label { Text = row, AutoSize = true, Location = new Point(20, top) });
                panel.Controls.Add(value);
                if (bar is not null) panel.Controls.Add(bar);
                rows[name + "/" + row] = (value, bar);
                top += RowHeight;
            }

            sections[name] = panel;
            Controls.Add(panel);
            panel.BringToFront(); // docked top: the last one in front ends up lowest
        }

        private bool cardShown;

        private void FitHeight() =>
            ClientSize = new Size(ClientSize.Width, sections.Where(s => s.Key != "XG Mobile" || cardShown).Sum(s => s.Value.Height));

        // Readings run in the background, one at a time, so a lost card can never freeze the window
        private void ReadNow()
        {
            if (Interlocked.CompareExchange(ref busy, 1, 0) != 0) return;
            Task.Run(() =>
            {
                try
                {
                    List<Reading> now = Read();
                    if (IsHandleCreated && !IsDisposed) BeginInvoke(() => Display(now));
                }
                catch (InvalidOperationException) { } // window closed meanwhile
                catch (Exception ex) { Logger.WriteLine("Monitor: " + ex.Message); }
                finally { Interlocked.Exchange(ref busy, 0); }
            });
            Task.Run(() => { EgpuMonitor.Refresh(); EgpuVoltage.Refresh(); });
        }

        private void Display(List<Reading> now)
        {
            if (IsDisposed) return;
            foreach (Reading r in now)
            {
                var (value, bar) = rows[r.Section + "/" + r.Name];
                string text = r.Value ?? "–";
                if (value.Text != text) value.Text = text;
                if (bar is not null) bar.Percent = r.Percent ?? 0;
            }

            EgpuState? card = EgpuMonitor.State;
            if (card is not null) sections["XG Mobile"].Controls["title"]!.Text = "XG Mobile: " + card.Name;
            if (cardShown != card is not null)
            {
                sections["XG Mobile"].Visible = cardShown = card is not null;
                FitHeight();
            }
        }

        private static string? Unit(double? value, string unit, string format = "0") => value is double v ? v.ToString(format) + unit : null;
        private static T? Try<T>(Func<T?> read) { try { return read(); } catch { return default; } }

        private static List<Reading> Read()
        {
            var list = new List<Reading>();
            void Add(string section, string name, string? value, int? percent = null) => list.Add(new Reading(section, name, value, percent));

            var power = Try(() => ((float? cpu, float? gpu, float? chip)?)HardwareControl.GetApuPower());
            int? cpu = HardwareControl.GetCPUUsage();
            Add("CPU", "Usage", Unit(cpu, "%"), cpu);
            Add("CPU", "Frequency", Unit(HardwareControl.GetCPUClock(), " MHz"));
            Add("CPU", "Power", Unit(power?.cpu, " W", "0.0"));
            Add("CPU", "Whole chip power", Unit(power?.chip, " W", "0.0"));
            float? cpuTemp = Program.acpi is null ? null : HardwareControl.GetCPUTemp();
            Add("CPU", "Temperature", cpuTemp > 0 ? TempHelper.FormatTemp((double)cpuTemp) : null);
            Add("CPU", "Memory speed", memorySpeed ??= Try(MemorySpeed) ?? "–");

            var gpu = Try(() => ((int? use, int? clock, int? memory, int? temp)?)HardwareControl.AmdApu().GetiGpuReadings());
            Add("Laptop GPU", "Usage", Unit(gpu?.use, "%"), gpu?.use);
            Add("Laptop GPU", "Frequency", Unit(gpu?.clock, " MHz"));
            Add("Laptop GPU", "Memory frequency", Unit(gpu?.memory, " MHz"));
            Add("Laptop GPU", "Power", Unit(power?.gpu, " W", "0.0"));
            Add("Laptop GPU", "Temperature", gpu?.temp is int t ? TempHelper.FormatTemp(t) : null);

            if (EgpuMonitor.State is EgpuState card)
            {
                Add("XG Mobile", "Usage", Unit(card.Use, "%"), card.Use);
                Add("XG Mobile", "Frequency", Unit(card.Clock, " MHz"));
                Add("XG Mobile", "Memory frequency", Unit(card.MemoryClock, " MHz"));
                Add("XG Mobile", "Power", Unit(card.Power, " W", "0.0"));
                Add("XG Mobile", "Temperature", card.Temperature is int c ? TempHelper.FormatTemp(c) : null);
                Add("XG Mobile", "Voltage", Unit(EgpuVoltage.MilliVolts, " mV"));
                var fan = XGM.GetFanSpeed();
                Add("XG Mobile", "Fan", fan?.rpm == 0 ? "Off" : Unit(fan?.rpm, " RPM"));
                Add("XG Mobile", "Fan noise", fan?.noise > 0 ? Unit(fan?.noise, " dBA", "0.0") : null);
                Add("XG Mobile", "Video memory", card.VramTotal > 0 ? $"{card.VramUsed / 1024.0:0.0} / {card.VramTotal / 1024.0:0.0} GB" : null, card.VramTotal > 0 ? card.VramUsed * 100 / card.VramTotal : null);
            }

            foreach (var (which, name) in new[] { (AsusFan.CPU, "Left fan"), (AsusFan.GPU, "Right fan") })
            {
                int speed = Program.acpi?.GetFan(which) ?? -1;
                Add("Laptop fans", name, speed >= 0 ? speed * 100 + " RPM" : null, speed >= 0 ? speed * 100 / Math.Max(FanSensorControl.GetFanMax(which), 1) : null);
            }

            if (HardwareControl.GetRAMInfo() is { percent: > 0 } ram)
                Add("Memory", "RAM", $"{ram.usedMb / 1024.0:0.0} / {GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1073741824.0:0.0} GB", ram.percent);

            long total = 0, free = 0;
            foreach (DriveInfo d in DriveInfo.GetDrives())
                if ((d.DriveType is DriveType.Fixed or DriveType.Removable) && d.IsReady) { total += d.TotalSize; free += d.TotalFreeSpace; }
            const double GB = 1024.0 * 1024 * 1024;
            if (total > 0) Add("Memory", "Storage", $"{(total - free) / GB:0} / {total / GB:0} GB", (int)((total - free) * 100 / total));
            return list;
        }

        // Fixed while the computer runs, so it is asked for once
        private static string? MemorySpeed()
        {
            using var search = new ManagementObjectSearcher("SELECT ConfiguredClockSpeed FROM Win32_PhysicalMemory");
            foreach (ManagementBaseObject module in search.Get())
                using (module)
                    if (Convert.ToInt32(module["ConfiguredClockSpeed"]) is > 0 and int speed) return speed + " MT/s";
            return null;
        }
    }
}
