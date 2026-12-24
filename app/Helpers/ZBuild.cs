using System.Diagnostics;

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
