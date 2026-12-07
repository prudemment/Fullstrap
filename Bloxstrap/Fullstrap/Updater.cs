using Bloxstrap.Models.APIs.GitHub;

namespace Bloxstrap.Fullstrap
{
    public enum UpdateState
    {
        Failed,
        NoRelease,
        NotReady,
        UpToDate,
        Available
    }

    public record UpdateCheck(UpdateState State, string Version = "", string Url = "");

    public static class Updater
    {
        public const string AssetName = "Fullstrap.exe";

        public static Version? Parse(string? tag)
        {
            string text = (tag ?? "").Trim().TrimStart('v', 'V').Split('+')[0];
            var parts = text.Split('-', 2);

            if (!System.Version.TryParse(parts[0], out var version))
                return null;

            return new Version(version.Major, version.Minor, Math.Max(version.Build, 0), Math.Max(version.Revision, 0) * 2 + (parts.Length > 1 ? 0 : 1));
        }

        public static GithubRelease? Newest(IEnumerable<GithubRelease> releases) =>
            releases.Where(x => Parse(x.TagName) is not null).OrderByDescending(x => Parse(x.TagName)).FirstOrDefault();

        public static async Task<GithubRelease?> Latest()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            using var response = await App.HttpClient.GetAsync($"https://api.github.com/repos/{App.ProjectRepository}/releases?per_page=50", timeout.Token);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();

            return Newest(JsonSerializer.Deserialize<List<GithubRelease>>(await response.Content.ReadAsStringAsync())!);
        }

        public static UpdateCheck Evaluate(GithubRelease release, string current)
        {
            var latest = Parse(release.TagName);
            var installed = Parse(current);

            if (latest is null || installed is null)
                return new(UpdateState.NoRelease);

            string version = release.TagName.Trim().TrimStart('v', 'V');

            if (latest <= installed)
                return new(UpdateState.UpToDate, version);

            var asset = release.Assets?.FirstOrDefault(x => string.Equals(x.Name, AssetName, StringComparison.OrdinalIgnoreCase));

            if (asset is null)
                return new(UpdateState.NotReady, version);

            return new(UpdateState.Available, version, asset.BrowserDownloadUrl);
        }

        public static async Task<UpdateCheck> Check()
        {
            try
            {
                var release = await Latest();

                return release is null ? new(UpdateState.NoRelease) : Evaluate(release, App.Version);
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("Updater::Check", ex);
                return new(UpdateState.Failed);
            }
        }

        public static async Task<string> Download(UpdateCheck update)
        {
            string directory = Path.Combine(Paths.TempUpdates, Parse(update.Version)!.ToString());
            string target = Path.Combine(directory, AssetName);
            string partial = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".part");

            Directory.CreateDirectory(directory);

            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(10));
                using var response = await App.HttpClient.GetAsync(update.Url, HttpCompletionOption.ResponseHeadersRead, timeout.Token);

                response.EnsureSuccessStatusCode();

                await using (var file = new FileStream(partial, FileMode.CreateNew, FileAccess.Write))
                    await response.Content.CopyToAsync(file, timeout.Token);

                if (!IsExecutable(partial, response.Content.Headers.ContentLength))
                    throw new InvalidDataException(Strings.Fullstrap_Update_BadDownload);

                File.Move(partial, target, true);

                return target;
            }
            finally
            {
                if (File.Exists(partial))
                    File.Delete(partial);
            }
        }

        public static bool IsExecutable(string path, long? expectedLength)
        {
            using var file = File.OpenRead(path);

            if (expectedLength is not null && file.Length != expectedLength)
                return false;

            return file.ReadByte() == 'M' && file.ReadByte() == 'Z';
        }

        public static bool OtherInstancesRunning() => Process.GetProcessesByName(App.ProjectName).Length > 1;

        public static void Start(string path, IEnumerable<string> arguments)
        {
            var startInfo = new ProcessStartInfo { FileName = path };

            startInfo.ArgumentList.Add("-upgrade");

            foreach (string argument in arguments.Where(x => x != "-upgrade"))
                startInfo.ArgumentList.Add(argument);

            new InterProcessLock("AutoUpdater");

            Process.Start(startInfo);
        }
    }
}
