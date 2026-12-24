using Microsoft.Win32;
using System.Management;

namespace GHelper
{
    // The two lines above the performance mode: processor, and built-in graphics with its memory type
    public partial class SettingsForm
    {
        private TableLayoutPanel tableChips = null!;
        private Label labelCpuName = null!, labelCpuNow = null!, labelGpuName = null!, labelGpuNow = null!;

        // Called from InitializeComponent, so it scales with the rest of the window
        private void InitChipNames()
        {
            static Label Text(ContentAlignment align, float size) => new()
            {
                AutoSize = true,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", size),
                Margin = Padding.Empty,
                TextAlign = align,
            };

            tableChips = new TableLayoutPanel
            {
                AccessibleName = "Processor and graphics",
                ColumnCount = 2,
                Dock = DockStyle.Top,
                Name = "tableChips",
                Padding = new Padding(28, 4, 24, 0),
                RowCount = 2,
                Size = new Size(827, 64),
            };
            tableChips.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tableChips.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tableChips.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            tableChips.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            tableChips.Controls.Add(labelCpuName = Text(ContentAlignment.MiddleLeft, 8F), 0, 0);
            tableChips.Controls.Add(labelCpuNow = Text(ContentAlignment.MiddleRight, 9F), 1, 0);
            tableChips.Controls.Add(labelGpuName = Text(ContentAlignment.MiddleLeft, 8F), 0, 1);
            tableChips.Controls.Add(labelGpuNow = Text(ContentAlignment.MiddleRight, 9F), 1, 1);
            Controls.Add(tableChips);
        }

        // Asked once in the background. The room is kept from the start, so the window does not grow after it is placed.
        private async void LoadChipNames()
        {
            string[] names = (await Task.Run(ChipNames)).Split('\n');
            if (IsDisposed) return;
            labelCpuName.Text = names[0];
            if (names.Length > 1) labelGpuName.Text = names[1];
        }

        // CPU and graphics share one chip and one cooling system here, so each chip line carries its own
        // use and temperature, and the two fans stand together beside the mode.
        private void ShowChips(int? cpuUse, string cpuTemp, int? gpuUse, string gpuTemp)
        {
            static string Now(string name, int? use, string temp) => name + ": " + (use is null ? "" : use + "%  ") + temp.TrimStart(':', ' ');

            labelCpuNow.Text = Now("CPU", cpuUse, cpuTemp);
            labelGpuNow.Text = Now("GPU", gpuUse, gpuTemp);
            labelCPUFan.Text = $"Left fan: {HardwareControl.cpuFan}  Right fan: {HardwareControl.gpuFan}";
            // RPM values need more room than percentages; grow to the left, the right edge stays
            int more = labelCPUFan.PreferredWidth - labelCPUFan.Width;
            if (more > 0) labelCPUFan.SetBounds(labelCPUFan.Left - more, labelCPUFan.Top, labelCPUFan.Width + more, labelCPUFan.Height);
            labelMidFan.Text = "";
        }

        public static string ChipNames()
        {
            string? cpu = null, gpu = null;
            try
            {
                using RegistryKey? key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
                cpu = (key?.GetValue("ProcessorNameString") as string)?.Trim();

                // the laptop's own graphics, never the XG Mobile card
                gpu = Query("SELECT Name FROM Win32_VideoController WHERE PNPDeviceID LIKE 'PCI\\\\VEN_1002%'", "Name");
                string memory = Query("SELECT SMBIOSMemoryType FROM Win32_PhysicalMemory", "SMBIOSMemoryType") switch { "35" => " LPDDR5", "34" => " DDR5", "30" => " LPDDR4", "26" => " DDR4", _ => "" };
                if (gpu is not null) gpu += memory;
            }
            catch (Exception ex)
            {
                Logger.WriteLine("Chip names: " + ex.Message);
            }
            return string.Join("\n", new[] { cpu, gpu }.Where(n => !string.IsNullOrEmpty(n)));
        }

        private static string? Query(string query, string field)
        {
            using var search = new ManagementObjectSearcher(query);
            foreach (ManagementBaseObject found in search.Get())
                using (found)
                    return found[field]?.ToString();
            return null;
        }
    }
}
