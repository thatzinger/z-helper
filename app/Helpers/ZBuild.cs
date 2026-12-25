using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;

namespace GHelper.Helpers
{
    // Z-Helper: a version of G-Helper (https://github.com/seerge/g-helper, GPL-3.0) made for the ROG Flow Z13 (2025).
    // Own name, own settings and own startup task keep it apart from the official G-Helper.
    public static class ZBuild
    {
        public const string Name = "Z-Helper";

        // "owner/name" of the GitHub repository with the releases; empty: no update checks
        public const string Repository = "thatzinger/Z-Helper";

        private const string OfficialProcess = "GHelper";

        // settings and log live next to the program, never in %APPDATA%\GHelper
        public static readonly string DataPath = Path.Combine(Application.StartupPath, "data");

        public static string Version
        {
            get
            {
                Version v = typeof(ZBuild).Assembly.GetName().Version!;
                return v.Build > 0 ? v.ToString(3) : v.ToString(2);
            }
        }

        // Layout, fan names and options are made for the GZ302, so other models are sent to the original
        public static bool IsSupportedModel()
        {
            if (AppConfig.IsZ1325()) return true;
            Logger.WriteLine("Model not supported: " + AppConfig.GetModel());
            MessageBox.Show("Z-Helper is made only for the ROG Flow Z13 (2025), model GZ302.\n\nFor other ASUS laptops please use the original G-Helper:\nhttps://github.com/seerge/g-helper", Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }

        private const string OpenEventName = @"Local\Z-Helper-Open"; // one per signed-in user
        private static EventWaitHandle? openEvent;

        [DllImport("user32.dll")]
        private static extern bool AllowSetForegroundWindow(int processId);

        // Started again, for example from the taskbar: the running copy opens its window and this one is done, without asking for rights.
        // A start as administrator goes on and replaces the running copy, which is how Z-Helper restarts itself with more rights.
        public static bool OpenRunningCopy(string[] args)
        {
            if (args.Length > 0 || ProcessHelper.IsUserAdministrator()) return false;
            try
            {
                if (!EventWaitHandleAcl.TryOpenExisting(OpenEventName, EventWaitHandleRights.Modify, out EventWaitHandle? running)) return false;
                using (running)
                {
                    AllowSetForegroundWindow(-1); // only the program just clicked may pass on the right to come to the front
                    return running.Set();
                }
            }
            catch (Exception ex)
            {
                Logger.WriteLine("Running copy not reached: " + ex.Message);
                return false;
            }
        }

        public static void ListenForOpen(Action open)
        {
            try
            {
                // without this rule a copy with normal rights could not reach one that runs as administrator
                var security = new EventWaitHandleSecurity();
                security.AddAccessRule(new EventWaitHandleAccessRule(WindowsIdentity.GetCurrent().User!, EventWaitHandleRights.FullControl, AccessControlType.Allow));
                openEvent = EventWaitHandleAcl.Create(false, EventResetMode.AutoReset, OpenEventName, out _, security);
                ThreadPool.RegisterWaitForSingleObject(openEvent, (_, _) => open(), null, Timeout.Infinite, false);
            }
            catch (Exception ex)
            {
                Logger.WriteLine("Can't listen for a second start: " + ex.Message);
            }
        }

        // The copy in Program Files keeps its settings in a protected folder, so it always needs administrator rights
        public static bool ReopenAsAdmin(string[] args)
        {
            string programs = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) + "\\";
            if (!Application.StartupPath.StartsWith(programs, StringComparison.OrdinalIgnoreCase) || ProcessHelper.IsUserAdministrator()) return false;

            try
            {
                Process.Start(new ProcessStartInfo(Application.ExecutablePath, args) { UseShellExecute = true, Verb = "runas", WorkingDirectory = Application.StartupPath })?.Dispose();
            }
            catch (System.ComponentModel.Win32Exception) { } // approval declined, so stay closed
            return true;
        }

        // Both would drive the same hardware, so the official one is asked for, never closed silently
        public static void StopIfOfficialIsRunning()
        {
            Process[] official = Process.GetProcessesByName(OfficialProcess);
            bool running = official.Length > 0;
            foreach (Process p in official) p.Dispose();
            if (!running) return;

            Logger.WriteLine("Official G-Helper is running, Z-Helper stops here");
            MessageBox.Show("The official G-Helper is running. Quit it first (tray icon > Quit), then open Z-Helper again.", Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
            Environment.Exit(0);
        }
    }
}
