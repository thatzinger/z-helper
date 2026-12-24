using GHelper.Helpers;
using GHelper.Input;

namespace GHelper
{
    // "Stay in desktop mode" option for tablets with a detachable keyboard
    public partial class Extra
    {
        private CheckBox checkKeepDesktop = null!;

        // Called from InitializeComponent, so it scales with the rest of the window
        private void InitKeepDesktop()
        {
            checkKeepDesktop = new CheckBox
            {
                AutoSize = true,
                Dock = DockStyle.Top,
                Name = "checkKeepDesktop",
                Padding = new Padding(3),
                Size = new Size(917, 42),
                TabIndex = 10,
                Text = "Stay in desktop mode when keyboard is detached",
                UseVisualStyleBackColor = true,
                Visible = AppConfig.HasTabletMode(),
                Checked = AppConfig.Is(InputDispatcher.KeepDesktopKey),
            };

            // Windows only lets an administrator change the tablet / desktop state
            if (!ProcessHelper.IsUserAdministrator()) checkKeepDesktop.Text += " (needs administrator)";

            checkKeepDesktop.CheckedChanged += (s, e) =>
            {
                AppConfig.Set(InputDispatcher.KeepDesktopKey, checkKeepDesktop.Checked ? 1 : 0);
                Task.Run(InputDispatcher.TabletMode);
            };
            panelSettings.Controls.Add(checkKeepDesktop);
        }
    }
}
