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

    public record UpdateCheck(UpdateState State, string Version = "", string Url = "", bool IsZip = false);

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

        public static async Task<List<GithubRelease>> Releases()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            using var response = await App.HttpClient.GetAsync($"https://api.github.com/repos/{App.ProjectRepository}/releases?per_page=50", timeout.Token);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return new();

            response.EnsureSuccessStatusCode();

            return JsonSerializer.Deserialize<List<GithubRelease>>(await response.Content.ReadAsStringAsync()) ?? new();
        }

        public static async Task<GithubRelease?> Latest() => Newest(await Releases());

        public static UpdateCheck Evaluate(GithubRelease release, string current)
        {
            var latest = Parse(release.TagName);
            var installed = Parse(current);

            if (latest is null || installed is null)
                return new(UpdateState.NoRelease);

            string version = release.TagName.Trim().TrimStart('v', 'V');

            if (latest <= installed)
                return new(UpdateState.UpToDate, version);

            var asset = PickAsset(release);

            if (asset is null)
                return new(UpdateState.NotReady, version);

            return new(UpdateState.Available, version, asset.BrowserDownloadUrl, asset.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));
        }

        // Fullstrap.exe if it is there, otherwise any .exe, or a .zip that contains it (the GitHub Actions download is a zip)
        public static GithubReleaseAsset? PickAsset(GithubRelease release)
        {
            var assets = release.Assets?.Where(x => !string.IsNullOrEmpty(x.Name) && !string.IsNullOrEmpty(x.BrowserDownloadUrl)).ToList() ?? new();

            return assets.FirstOrDefault(x => string.Equals(x.Name, AssetName, StringComparison.OrdinalIgnoreCase))
                ?? assets.FirstOrDefault(x => x.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && x.Name.Contains("fullstrap", StringComparison.OrdinalIgnoreCase))
                ?? assets.FirstOrDefault(x => x.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                ?? assets.FirstOrDefault(x => x.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && x.Name.Contains("fullstrap", StringComparison.OrdinalIgnoreCase))
                ?? assets.FirstOrDefault(x => x.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));
        }

        // newest release that can really be installed and is newer than the current version;
        // if the very newest release has no file yet (still being built), an older usable one is used
        public static UpdateCheck EvaluateAll(IEnumerable<GithubRelease> releases, string current)
        {
            var ordered = releases.Where(x => Parse(x.TagName) is not null).OrderByDescending(x => Parse(x.TagName)).ToList();

            if (ordered.Count == 0)
                return new(UpdateState.NoRelease);

            var newest = Evaluate(ordered[0], current);

            if (newest.State != UpdateState.NotReady)
                return newest;

            foreach (var release in ordered.Skip(1))
            {
                var check = Evaluate(release, current);

                if (check.State == UpdateState.Available)
                    return check;

                if (check.State == UpdateState.UpToDate)
                    break;
            }

            return newest;
        }

        public static async Task<UpdateCheck> Check()
        {
            try
            {
                return EvaluateAll(await Releases(), App.Version);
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

                if (update.IsZip)
                {
                    ExtractExecutable(partial);
                }
                else if (!IsExecutable(partial, response.Content.Headers.ContentLength))
                {
                    throw new InvalidDataException(Strings.Fullstrap_Update_BadDownload);
                }

                File.Move(partial, target, true);

                return target;
            }
            finally
            {
                if (File.Exists(partial))
                    File.Delete(partial);
            }
        }

        // replaces the downloaded zip by the Fullstrap.exe it contains
        private static void ExtractExecutable(string zipPath)
        {
            string extracted = zipPath + ".exe";

            try
            {
                using (var zip = new ICSharpCode.SharpZipLib.Zip.ZipFile(zipPath))
                {
                    ICSharpCode.SharpZipLib.Zip.ZipEntry? entry = null;

                    foreach (ICSharpCode.SharpZipLib.Zip.ZipEntry candidate in zip)
                    {
                        if (!candidate.IsFile || !candidate.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                            continue;

                        if (entry is null || string.Equals(Path.GetFileName(candidate.Name), AssetName, StringComparison.OrdinalIgnoreCase))
                            entry = candidate;
                    }

                    if (entry is null)
                        throw new InvalidDataException(Strings.Fullstrap_Update_BadDownload);

                    using var input = zip.GetInputStream(entry);
                    using var output = File.Create(extracted);
                    input.CopyTo(output);
                }

                if (!IsExecutable(extracted, null))
                    throw new InvalidDataException(Strings.Fullstrap_Update_BadDownload);

                File.Move(extracted, zipPath, true);
            }
            finally
            {
                if (File.Exists(extracted))
                    File.Delete(extracted);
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
