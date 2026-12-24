namespace GHelper
{
    // The lower part of the main window in few lines: earphones, charge limit, startup and charge, version and buttons
    public partial class SettingsForm
    {
        private const float CompactIcon = 0.75F;

        private readonly HashSet<Control> notices = new();

        // Called from InitializeComponent, so it scales with the rest of the window
        private void InitFooter()
        {
            // earphones, mice and keyboards: one low row
            panelPeripherals.Padding = new Padding(20, 4, 20, 0);
            tableLayoutPeripherals.Size = new Size(787, 68);
            foreach (var button in new[] { buttonPeripheral1, buttonPeripheral2, buttonPeripheral3 })
            {
                button.Font = new Font("Segoe UI", 7.5F);
                button.Size = new Size(254, 60);
            }

            // charge limit: name, slider and 100% on one line
            panelBattery.Controls.Clear();
            panelBattery.AutoSize = false;
            panelBattery.Padding = Padding.Empty;
            panelBattery.Size = new Size(827, 52);
            pictureBattery.Location = new Point(28, 11);
            labelBatteryTitle.Location = new Point(63, 9);
            labelBatteryTitle.Size = new Size(240, 34);
            sliderBattery.Location = new Point(303, 7);
            sliderBattery.Size = new Size(417, 40);
            buttonBatteryFull.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            buttonBatteryFull.Location = new Point(728, 9);
            panelBattery.Controls.AddRange([pictureBattery, labelBatteryTitle, sliderBattery, buttonBatteryFull]);

            // startup on the left, power and charge on the right
            panelStartup.Size = new Size(827, 42);
            labelCharge.AutoSize = true;
            labelBattery.Dock = DockStyle.Fill;
            labelBattery.Font = labelCharge.Font;
            labelBattery.ForeColor = labelCharge.ForeColor;
            labelBattery.TextAlign = ContentAlignment.MiddleRight;
            panelStartup.Controls.Add(labelBattery);
            panelStartup.Controls.SetChildIndex(labelBattery, 0); // takes the room the other two leave

            // the version stands beside the buttons; the row it had shows only while there is a warning
            panelVersion.Controls.Remove(labelVersion);
            panelVersion.Visible = false;
            labelVersion.Dock = DockStyle.Fill;
            labelVersion.Font = new Font("Segoe UI", 8F, FontStyle.Underline);
            tableButtons.Controls.Add(labelVersion, 0, 0);
            panelFooter.Padding = new Padding(20, 2, 20, 8);
        }

        private void ShowNotice(Control notice, bool show)
        {
            notice.Visible = show;
            if (show) notices.Add(notice); else notices.Remove(notice);
            panelVersion.Visible = notices.Count > 0;
        }
    }
}
