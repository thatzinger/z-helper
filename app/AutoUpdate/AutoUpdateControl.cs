using GHelper.Helpers;
using System.Diagnostics;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

namespace GHelper.AutoUpdate
{
    // Offers new Z-Helper releases from GitHub. Nothing is installed without a yes,
    // and only when the file has the SHA-256 that GitHub lists for it.
    public class AutoUpdateControl
    {
        public record Release(Version Version, string Tag, string Url, string Sha256);

        private const string AssetName = ZBuild.Name + ".zip";
        private static long lastUpdate;

        private readonly SettingsForm settings;
        private Release? available;

        public AutoUpdateControl(SettingsForm settingsForm)
        {
            settings = settingsForm;
            settings.SetVersionLabel($"{ZBuild.Name} {ZBuild.Version}");
        }

        private static bool Enabled => ZBuild.Repository.Length > 0;

        public void CheckForUpdates()
        {
            if (!Enabled || AppConfig.Is("skip_updates")) return;

            // once per 12 hours
            if (Math.Abs(DateTimeOffset.Now.ToUnixTimeSeconds() - lastUpdate) < 43200) return;
            lastUpdate = DateTimeOffset.Now.ToUnixTimeSeconds();
            Task.Run(CheckAsync);
        }

        // Click on the version line
        public void Update()
        {
            if (available is Release release) Offer(release);
            else if (Enabled) OpenReleases();
        }

        private static void OpenReleases()
        {
            try { Process.Start(new ProcessStartInfo($"https://github.com/{ZBuild.Repository}/releases") { UseShellExecute = true })?.Dispose(); }
            catch (Exception ex) { Logger.WriteLine("Failed to open releases page: " + ex.Message); }
        }

        private static HttpClient Client()
        {
            var client = new HttpClient();
            client.DefaultRequestHeaders.Add("User-Agent", ZBuild.Name);
            return client;
        }

        // null when the release has no zip of ours, or GitHub lists no SHA-256 for it
        public static Release? Parse(string json, string asset = AssetName)
        {
            using var document = JsonDocument.Parse(json);
            string tag = document.RootElement.GetProperty("tag_name").GetString()!;
            if (!Version.TryParse(tag.TrimStart('v'), out Version? version)) return null;
            foreach (var item in document.RootElement.GetProperty("assets").EnumerateArray())
            {
                if (item.GetProperty("name").GetString() != asset) continue;
                string? digest = item.TryGetProperty("digest", out var d) ? d.GetString() : null;
                if (digest is null || !digest.StartsWith("sha256:")) return null;
                return new Release(version, tag, item.GetProperty("browser_download_url").GetString()!, digest[7..]);
            }
            return null;
        }

        // .NET counts 1.0.0 as newer than 1.0, so parts that are not given count as 0
        public static bool IsNewer(Version release, Version current)
        {
            static Version Full(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0), Math.Max(v.Revision, 0));
            return Full(release) > Full(current);
        }

        private async Task CheckAsync()
        {
            try
            {
                using var client = Client();
                Release? release = Parse(await client.GetStringAsync($"https://api.github.com/repos/{ZBuild.Repository}/releases/latest"));
                if (release is null || !IsNewer(release.Version, typeof(ZBuild).Assembly.GetName().Version!))
                {
                    Logger.WriteLine($"No newer version than {ZBuild.Version}");
                    return;
                }
                available = release;
                settings.SetVersionLabel($"Get {ZBuild.Name} {release.Tag}", true);
                if (AppConfig.GetString("skip_version") != release.Tag) settings.BeginInvoke(() => Offer(release));
            }
            catch (Exception ex)
            {
                Logger.WriteLine("Failed to check for updates: " + ex.Message);
            }
        }

        private void Offer(Release release)
        {
            if (settings.ShowMessage($"{Properties.Strings.DownloadUpdate}: {ZBuild.Name} {release.Tag}?", "Update", MessageBoxButtons.YesNo) == DialogResult.Yes)
                _ = InstallAsync(release);
            else
                AppConfig.Set("skip_version", release.Tag);
        }

        private static async Task InstallAsync(Release release)
        {
            string folder = Path.GetDirectoryName(Application.ExecutablePath)!;
            string zip = Path.Combine(folder, AssetName);
            try
            {
                using var client = Client();
                byte[] bytes = await client.GetByteArrayAsync(release.Url);
                if (!Convert.ToHexString(SHA256.HashData(bytes)).Equals(release.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("the file does not match its SHA-256");
                File.WriteAllBytes(zip, bytes);
            }
            catch (Exception ex)
            {
                Logger.WriteLine("Update not installed: " + ex.Message);
                OpenReleases();
                return;
            }

            static string Quote(string text) => "'" + text.Replace("'", "''") + "'";
            string script = $"$ErrorActionPreference = 'Stop'; Wait-Process -Id {Environment.ProcessId} -ErrorAction SilentlyContinue; " +
                $"Expand-Archive -LiteralPath {Quote(zip)} -DestinationPath {Quote(folder)} -Force; Remove-Item -LiteralPath {Quote(zip)}; " +
                $"Start-Process -FilePath {Quote(Application.ExecutablePath)}";
            var start = new ProcessStartInfo("powershell") { WorkingDirectory = folder, UseShellExecute = false, CreateNoWindow = true };
            foreach (string argument in new[] { "-NoProfile", "-Command", script }) start.ArgumentList.Add(argument);
            Process.Start(start)?.Dispose();
            Logger.WriteLine("Installing " + release.Tag);
            Application.Exit();
        }
    }
}
