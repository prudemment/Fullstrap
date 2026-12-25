using System.Text.RegularExpressions;
using System.Windows.Media.Imaging;

namespace Bloxstrap.Fullstrap
{
    public class SkyboxEntry
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Name { get; set; } = "";
        public bool Enabled { get; set; } = true;

        // "only in these games" (place IDs); when not empty it wins over the exceptions
        public List<long> OnlyGames { get; set; } = new();

        // "everywhere except these games" (place IDs)
        public List<long> ExceptGames { get; set; } = new();
    }

    // .fsky file content
    public class SkyboxExportFile
    {
        public string Format { get; set; } = "fsky";
        public int Version { get; set; } = 1;
        public List<SkyboxExportItem> Skyboxes { get; set; } = new();
    }

    public class SkyboxExportItem
    {
        public string Name { get; set; } = "";
        public bool Enabled { get; set; } = true;
        public List<long> OnlyGames { get; set; } = new();
        public List<long> ExceptGames { get; set; } = new();

        // face name (up, dn, ft, bk, lf, rt) -> PNG in base64
        public Dictionary<string, string> Faces { get; set; } = new();
    }

    public static class Skyboxes
    {
        public static readonly string[] Faces = { "up", "dn", "ft", "bk", "lf", "rt" };

        private static string Folder => Path.Combine(Paths.Base, "Skyboxes");
        private static string ListFile => Path.Combine(Folder, "Skyboxes.json");
        private static string AppliedFile => Path.Combine(Folder, "applied.json");

        private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };

        public static string FacePath(string id, string face) => Path.Combine(Folder, id, face + ".png");

        public static List<SkyboxEntry> Load()
        {
            try
            {
                if (File.Exists(ListFile))
                    return JsonSerializer.Deserialize<List<SkyboxEntry>>(File.ReadAllText(ListFile), Options) ?? new();
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("Skyboxes::Load", ex);
            }

            return new();
        }

        public static void Save(List<SkyboxEntry> list)
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(ListFile, JsonSerializer.Serialize(list, Options));
        }

        public static bool IsComplete(SkyboxEntry entry) => Faces.All(face => File.Exists(FacePath(entry.Id, face)));

        public static void Delete(SkyboxEntry entry)
        {
            try
            {
                string dir = Path.Combine(Folder, entry.Id);

                if (Directory.Exists(dir))
                    Directory.Delete(dir, true);
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("Skyboxes::Delete", ex);
            }
        }

        // any image becomes a PNG
        public static void SaveFace(string id, string face, string sourceImage)
        {
            Directory.CreateDirectory(Path.Combine(Folder, id));

            var decoder = BitmapDecoder.Create(new Uri(sourceImage), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(decoder.Frames[0]));

            using var stream = File.Create(FacePath(id, face));
            encoder.Save(stream);
        }

        public static bool ShouldApply(SkyboxEntry entry, long placeId)
        {
            if (!entry.Enabled)
                return false;

            if (entry.OnlyGames.Count > 0)
                return entry.OnlyGames.Contains(placeId);

            return !entry.ExceptGames.Contains(placeId);
        }

        // the first enabled skybox of the list that fits the game wins
        public static SkyboxEntry? Choose(List<SkyboxEntry> list, long placeId, Func<SkyboxEntry, bool>? isComplete = null)
        {
            isComplete ??= IsComplete;
            return list.FirstOrDefault(x => ShouldApply(x, placeId) && isComplete(x));
        }

        // game ID (place ID) in the launch arguments of Roblox
        public static long CurrentPlaceId() => ParsePlaceId(App.LaunchSettings.RobloxLaunchArgs);

        public static long ParsePlaceId(string args)
        {
            if (String.IsNullOrEmpty(args))
                return 0;

            string text = args;

            for (int i = 0; i < 2; i++)
            {
                try { text = Uri.UnescapeDataString(text); }
                catch { break; }
            }

            var match = Regex.Match(text, @"placeId=(\d+)", RegexOptions.IgnoreCase);

            return match.Success && long.TryParse(match.Groups[1].Value, out long id) ? id : 0;
        }

        // called before the mod files are copied into the Roblox folder
        public static void Apply(long placeId)
        {
            const string LOG_IDENT = "Skyboxes::Apply";

            try
            {
                string skyFolder = Path.Combine(Paths.Modifications, "content", "sky");
                var chosen = Choose(Load(), placeId);

                // remove what we wrote last time
                if (File.Exists(AppliedFile))
                {
                    var previous = JsonSerializer.Deserialize<List<string>>(File.ReadAllText(AppliedFile)) ?? new();

                    foreach (string file in previous)
                    {
                        if (File.Exists(file))
                            File.Delete(file);
                    }

                    File.Delete(AppliedFile);
                }

                if (chosen is null)
                    return;

                App.Logger.WriteLine(LOG_IDENT, $"Using skybox '{chosen.Name}' for game {placeId}");

                Directory.CreateDirectory(skyFolder);

                var written = new List<string>();

                foreach (string face in Faces)
                {
                    string target = Path.Combine(skyFolder, $"sky512_{face}.tex");
                    File.Copy(FacePath(chosen.Id, face), target, true);
                    written.Add(target);
                }

                Directory.CreateDirectory(Folder);
                File.WriteAllText(AppliedFile, JsonSerializer.Serialize(written));
            }
            catch (Exception ex)
            {
                App.Logger.WriteException(LOG_IDENT, ex);
            }
        }

        public static void Export(IEnumerable<SkyboxEntry> entries, string path)
        {
            var file = new SkyboxExportFile();

            foreach (var entry in entries)
            {
                var item = new SkyboxExportItem { Name = entry.Name, Enabled = entry.Enabled, OnlyGames = entry.OnlyGames.ToList(), ExceptGames = entry.ExceptGames.ToList() };

                foreach (string face in Faces)
                {
                    string source = FacePath(entry.Id, face);

                    if (File.Exists(source))
                        item.Faces[face] = Convert.ToBase64String(File.ReadAllBytes(source));
                }

                file.Skyboxes.Add(item);
            }

            File.WriteAllText(path, JsonSerializer.Serialize(file, Options));
        }

        // imported skyboxes always get a new ID; returns the skyboxes that were added
        public static List<SkyboxEntry> Import(string path, List<SkyboxEntry> existing)
        {
            var file = JsonSerializer.Deserialize<SkyboxExportFile>(File.ReadAllText(path), Options);

            if (file is null || file.Skyboxes.Count == 0)
                throw new InvalidDataException("No skybox in this file");

            var added = new List<SkyboxEntry>();

            foreach (var item in file.Skyboxes)
            {
                var entry = new SkyboxEntry { Name = item.Name, Enabled = item.Enabled, OnlyGames = item.OnlyGames.ToList(), ExceptGames = item.ExceptGames.ToList() };

                Directory.CreateDirectory(Path.Combine(Folder, entry.Id));

                foreach (string face in Faces)
                {
                    if (item.Faces.TryGetValue(face, out string? data))
                        File.WriteAllBytes(FacePath(entry.Id, face), Convert.FromBase64String(data));
                }

                added.Add(entry);
            }

            existing.AddRange(added);
            return added;
        }
    }
}
