using GHelper.UI;

namespace GHelper
{
    // "Monitor" button next to Overlay, and the window it opens
    public partial class SettingsForm
    {
        private RButton buttonMonitor = null!;
        private SystemMonitor? monitor;

        // Called from InitializeComponent, so it scales with the rest of the window
        private void InitMonitorButton()
        {
            buttonMonitor = new RButton
            {
                BackColor = SystemColors.ControlLight,
                BorderColor = Color.Transparent,
                BorderRadius = 2,
                Borderless = true,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 7.125F, FontStyle.Bold),
                ForeColor = SystemColors.ControlDark,
                Location = new Point(397, 0),
                Margin = new Padding(0),
                Name = "buttonMonitor",
                Secondary = true,
                Size = new Size(123, 40),
                TabIndex = 6,
                Text = "Monitor",
                UseVisualStyleBackColor = false,
            };
            buttonMonitor.FlatAppearance.BorderSize = 0;
            panelKeyboardTitle.Controls.Add(buttonMonitor);
        }

        private void MonitorToggle()
        {
            if (monitor is not null)
            {
                monitor.Close();
                return;
            }
            monitor = new SystemMonitor { TopMost = AppConfig.Is("topmost") };
            monitor.FormClosed += (s, a) => monitor = null;

            // beside this window: on the left if there is room, else on the right, always inside the screen
            Rectangle screen = Screen.FromControl(this).WorkingArea;
            int left = Left - monitor.Width - 8;
            if (left < screen.Left) left = Math.Min(Right + 8, screen.Right - monitor.Width);
            monitor.Location = new Point(Math.Max(left, screen.Left), Math.Max(Math.Min(Top, screen.Bottom - 1360 * DeviceDpi / 192), screen.Top));
            monitor.Show(this);
        }
    }
}
