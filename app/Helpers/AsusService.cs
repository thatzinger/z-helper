using System.Diagnostics;
using System.Management;

namespace GHelper.Helpers
{
    public static class AsusService
    {

        static List<string> services = new() {
                "ArmouryCrateControlInterface",
                "ArmouryCrateProArtService",
                "AsHidService",
                "ASUSOptimization",
                "AsusAppService",
                "ASUSLinkNear",
                "ASUSLinkRemote",
                "ASUSSoftwareManager",
                "ASUSLiveUpdateAgent",
                "ASUSSwitch",
                "ASUSSystemAnalysis",
                "ASUSSystemDiagnosis",
                "ASUSXGMobileService",
                "AsusCertService",
                "AsusScreenXpertHostService",
                "AsusROGLSLService"
        };

        //"AsusPTPService",

        private static bool IsRunning(string name)
        {
            var procs = Process.GetProcessesByName(name);
            try { return procs.Length > 0; }
            finally { foreach (var p in procs) p.Dispose(); }
        }

        public static bool IsAsusOptimizationRunning() => IsRunning("AsusOptimization");

        public static bool IsArmouryRunning()
        {
            var acService = IsRunning("ArmouryCrate.Service");
            var lightingService = IsRunning("LightingService");
            Logger.WriteLine($"AC Service: {acService}, Lighting Service: {lightingService}");
            return acService || lightingService;
        }

        public static void RunArmouryUninstaller()
        {
            Process.Start(new ProcessStartInfo("https://dlcdnets.asus.com/pub/ASUS/mb/14Utilities/Armoury_Crate_Uninstall_Tool.zip") { UseShellExecute = true });
        }

        public static bool IsOSDRunning() => IsRunning("AsusOSD");


        // 1: the services are kept from starting with Windows, and stopped again if an ASUS update revives them
        private const string KeepOffKey = "services_disabled";
        private const string Installer = "AsusROGLSLService"; // asks to install Armoury Crate, so never switched on from here

        public static bool IsKeptOff => AppConfig.Is(KeepOffKey);

        private static List<(string name, bool running, bool disabled)> GetServices()
        {
            var found = new List<(string, bool, bool)>();
            try
            {
                string filter = string.Join(" OR ", services.Select(name => $"Name='{name}'"));
                using var searcher = new ManagementObjectSearcher($"SELECT Name, State, StartMode FROM Win32_Service WHERE {filter}");
                foreach (ManagementObject mo in searcher.Get())
                    found.Add(((string)mo["Name"], (string)mo["State"] != "Stopped", (string)mo["StartMode"] == "Disabled"));
            }
            catch (Exception ex)
            {
                Logger.WriteLine(ex.Message);
            }
            return found;
        }

        private static void Run(string command, IEnumerable<string> names)
        {
            string list = string.Join(",", names.Select(name => $"'{name}'"));
            if (list == "") return;
            string script = command.Replace("NAMES", list);
            Logger.WriteLine(script);
            ProcessHelper.RunCMD("powershell", script);
        }

        // Which of the services "on" may touch: not the installer, nor the dock's service while its pop-up is blocked
        public static IEnumerable<string> MayStart(IEnumerable<string> names) =>
            names.Where(name => name != Installer && !(name == "ASUSXGMobileService" && ArmouryPrompt.IsBlocked));

        public static int GetRunningCount() => GetServices().Count(s => s.running);

        // True when none of them would start with Windows
        public static bool IsStartupOff()
        {
            var found = GetServices();
            return found.Count > 0 && found.All(s => s.disabled);
        }

        public static void StopAsusServices()
        {
            Run("Stop-Service -Name NAMES -Force", GetServices().Where(s => s.running).Select(s => s.name));
        }

        public static void SetStartup(bool withWindows)
        {
            AppConfig.Set(KeepOffKey, withWindows ? 0 : 1);
            var names = GetServices().Where(s => s.disabled == withWindows).Select(s => s.name);
            if (withWindows) Run("Get-Service -Name NAMES | Set-Service -StartupType Automatic", MayStart(names));
            else Run("Get-Service -Name NAMES | Set-Service -StartupType Disabled", names);
        }

        public static void StartAsusServices()
        {
            SetStartup(true); // Windows refuses to start a disabled service
            Run("Start-Service -Name NAMES", MayStart(GetServices().Where(s => !s.running).Select(s => s.name)));
        }

        public static void StopOnStartup()
        {
            if (AppConfig.Is("services_skip")) return;
            if (!IsKeptOff || !ProcessHelper.IsUserAdministrator()) return;

            Task.Run(() =>
            {
                if (GetServices().All(s => s.disabled && !s.running)) return;
                Logger.WriteLine("ASUS services revived, switching them off again");
                StopAsusServices();
                SetStartup(false);
                Program.inputDispatcher?.Init();
            });
        }

    }

}
