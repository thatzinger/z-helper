using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using GHelper.Helpers;

namespace GHelper
{
    // Second row under "Asus Services Running": whether they start with Windows, and a way to the full list
    public partial class Extra
    {
        private Panel panelServicesStartup = null!;
        private CheckBox checkServicesOff = null!;
        private LinkLabel linkServices = null!;
        private bool loadingServices;

        // Called from InitializeComponent, so it scales with the rest of the window
        private void InitServicesStartup()
        {
            checkServicesOff = new CheckBox
            {
                AutoSize = true,
                Location = new Point(24, 4),
                Name = "checkServicesOff",
                Text = "Keep ASUS services from starting with Windows (sets them to Disabled in Windows Services)",
                UseVisualStyleBackColor = true,
                Enabled = false,
            };
            checkServicesOff.CheckedChanged += (s, e) =>
            {
                if (loadingServices) return;
                if (!ProcessHelper.IsUserAdministrator())
                {
                    InitServices();
                    ProcessHelper.RunAsAdmin("services");
                    return;
                }
                bool off = checkServicesOff.Checked;
                buttonServices.Enabled = checkServicesOff.Enabled = false;
                Task.Run(() =>
                {
                    AsusService.SetStartup(!off);
                    if (!IsDisposed && IsHandleCreated) BeginInvoke(InitServices);
                });
            };

            linkServices = new LinkLabel
            {
                AutoSize = true,
                LinkColor = colorStandard,
                ActiveLinkColor = colorStandard,
                Location = new Point(713, 8),
                Name = "linkServices",
                Text = "Open Windows Services",
            };
            linkServices.LinkClicked += (s, e) => Task.Run(OpenWindowsServices);

            panelServicesStartup = new Panel { Dock = DockStyle.Top, Name = "panelServicesStartup", Size = new Size(949, 54) };
            panelServicesStartup.Controls.Add(checkServicesOff);
            panelServicesStartup.Controls.Add(linkServices);
            Controls.Add(panelServicesStartup);
            Controls.SetChildIndex(panelServicesStartup, 0); // the first one is lowest
        }

        private delegate bool EnumChild(IntPtr window, IntPtr parameter);
        [DllImport("user32.dll")] private static extern bool EnumChildWindows(IntPtr parent, EnumChild callback, IntPtr parameter);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr window, StringBuilder name, int length);
        [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

        // Windows has no way to open the list at a certain name, so type it into the list, as a person would
        private static void OpenWindowsServices()
        {
            try
            {
                using var console = Process.Start(new ProcessStartInfo("mmc.exe", "services.msc") { UseShellExecute = true });
                for (int i = 0; i < 40 && console is not null && !console.HasExited; i++)
                {
                    Thread.Sleep(250);
                    console.Refresh();
                    if (console.MainWindowHandle == IntPtr.Zero) continue;

                    IntPtr list = IntPtr.Zero;
                    EnumChildWindows(console.MainWindowHandle, (window, _) =>
                    {
                        var name = new StringBuilder(64);
                        GetClassName(window, name, name.Capacity);
                        if (name.ToString() == "SysListView32") list = window;
                        return list == IntPtr.Zero;
                    }, IntPtr.Zero);
                    if (list == IntPtr.Zero) continue;

                    Thread.Sleep(1000); // the names arrive a moment after the list
                    foreach (char letter in "asus") PostMessage(list, 0x0102, letter, IntPtr.Zero);
                    return;
                }
            }
            catch (Exception ex)
            {
                Logger.WriteLine("Windows Services: " + ex.Message);
            }
        }
    }
}
