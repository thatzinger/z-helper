using System.Management;

namespace GHelper.Helpers
{
    // Plugging in the XG Mobile starts ASUS's own service, which looks for Armoury Crate and, without it, puts back
    // the installer and asks to run it. Going by its log and program text it does nothing else: the card, its fan
    // and its lights do not need it.
    public static class ArmouryPrompt
    {
        public const string Key = "no_armoury_prompt";

        private const string DockService = "ASUSXGMobileService"; // notices the dock
        private const string Installer = "AsusROGLSLService";     // shows the question

        public static bool IsBlocked => AppConfig.Is(Key);

        // The ones that are installed and could still run
        public static List<string> Active()
        {
            var active = new List<string>();
            try
            {
                using var searcher = new ManagementObjectSearcher($"SELECT Name, State, StartMode FROM Win32_Service WHERE Name='{DockService}' OR Name='{Installer}'");
                foreach (ManagementObject service in searcher.Get())
                    if ((string)service["StartMode"] != "Disabled" || (string)service["State"] != "Stopped") active.Add((string)service["Name"]);
            }
            catch (Exception ex)
            {
                Logger.WriteLine("Armoury Crate prompt: " + ex.Message);
            }
            return active;
        }

        // Also at every start, as a driver update can switch them on again
        public static void Apply()
        {
            if (!IsBlocked || !ProcessHelper.IsUserAdministrator()) return;
            foreach (string service in Active()) ProcessHelper.StopDisableService(service);
        }

        // The installer stays off: the dock's service puts it back when it wants it
        public static void Allow()
        {
            if (ProcessHelper.IsUserAdministrator() && !AsusService.IsKeptOff) ProcessHelper.StartEnableService(DockService);
        }
    }
}
