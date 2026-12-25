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

        // face name (up, dn, ft, bk, lf, rt) -> .tex file (DDS) in base64
        public Dictionary<string, string> Faces { get; set; } = new();
    }

    public static class Skyboxes
    {
        public static readonly string[] Faces = { "up", "dn", "ft", "bk", "lf", "rt" };

        private static string Folder => Path.Combine(Paths.Base, "Skyboxes");
        private static string ListFile => Path.Combine(Folder, "Skyboxes.json");
        private static string AppliedFile => Path.Combine(Folder, "applied.json");

        private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };

        public static string FacePath(string id, string face) => Path.Combine(Folder, id, face + ".tex");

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

        // Roblox skies are DDS files (DXT1, 1024x1024, with mipmaps) named .tex
        // a .tex / .dds file is kept as it is, any other image is converted
        public static void SaveFace(string id, string face, string sourceFile)
        {
            Directory.CreateDirectory(Path.Combine(Folder, id));
            File.WriteAllBytes(FacePath(id, face), ToTex(File.ReadAllBytes(sourceFile)));
        }

        private const int SkySize = 1024;

        public static bool IsDds(byte[] data) => data.Length > 128 && data[0] == 'D' && data[1] == 'D' && data[2] == 'S' && data[3] == ' ';

        public static byte[] ToTex(byte[] data)
        {
            if (IsDds(data))
                return data;

            var decoder = BitmapDecoder.Create(new MemoryStream(data), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            BitmapSource source = decoder.Frames[0];

            // same size as the textures of Roblox (1024x1024 in the current versions), BGRA
            source = new TransformedBitmap(source, new System.Windows.Media.ScaleTransform(SkySize / (double)source.PixelWidth, SkySize / (double)source.PixelHeight));
            source = new FormatConvertedBitmap(source, System.Windows.Media.PixelFormats.Bgra32, null, 0);

            var pixels = new byte[SkySize * SkySize * 4];
            source.CopyPixels(pixels, SkySize * 4, 0);

            return EncodeDxt1(pixels, SkySize);
        }

        // DDS file, DXT1 compression, with mipmaps
        public static byte[] EncodeDxt1(byte[] bgra, int size)
        {
            var levels = new List<byte[]>();
            var level = bgra;
            int current = size;

            while (true)
            {
                levels.Add(CompressDxt1(level, current));

                if (current == 1)
                    break;

                level = Downsample(level, current);
                current /= 2;
            }

            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);

            writer.Write(0x20534444u);                       // "DDS "
            writer.Write(124u);                              // header size
            writer.Write(0x000A1007u);                       // caps, height, width, pixel format, mipmap count, linear size
            writer.Write((uint)size);                        // height
            writer.Write((uint)size);                        // width
            writer.Write((uint)levels[0].Length);            // size of the first level
            writer.Write(0u);                                // depth
            writer.Write((uint)levels.Count);                // mipmaps

            for (int i = 0; i < 11; i++)
                writer.Write(0u);

            writer.Write(32u);                               // pixel format size
            writer.Write(4u);                                // FOURCC
            writer.Write(0x31545844u);                       // "DXT1"
            writer.Write(0u); writer.Write(0u); writer.Write(0u); writer.Write(0u); writer.Write(0u);

            writer.Write(0x401008u);                         // caps: texture, mipmap, complex
            writer.Write(0u); writer.Write(0u); writer.Write(0u); writer.Write(0u);

            foreach (var data in levels)
                writer.Write(data);

            writer.Flush();
            return stream.ToArray();
        }

        private static byte[] Downsample(byte[] src, int size)
        {
            int half = size / 2;
            var dst = new byte[half * half * 4];

            for (int y = 0; y < half; y++)
            {
                for (int x = 0; x < half; x++)
                {
                    for (int c = 0; c < 4; c++)
                    {
                        int sum = 0;

                        for (int dy = 0; dy < 2; dy++)
                            for (int dx = 0; dx < 2; dx++)
                                sum += src[(((y * 2 + dy) * size) + x * 2 + dx) * 4 + c];

                        dst[(y * half + x) * 4 + c] = (byte)(sum / 4);
                    }
                }
            }

            return dst;
        }

        private static ushort To565(int r, int g, int b) => (ushort)(((r >> 3) << 11) | ((g >> 2) << 5) | (b >> 3));

        private static void From565(ushort c, out int r, out int g, out int b)
        {
            r = ((c >> 11) & 31) * 255 / 31;
            g = ((c >> 5) & 63) * 255 / 63;
            b = (c & 31) * 255 / 31;
        }

        private static byte[] CompressDxt1(byte[] bgra, int size)
        {
            int blocksWide = Math.Max(1, (size + 3) / 4);
            var output = new byte[blocksWide * blocksWide * 8];
            int position = 0;

            var block = new int[16, 3];

            for (int by = 0; by < blocksWide; by++)
            {
                for (int bx = 0; bx < blocksWide; bx++)
                {
                    int minR = 255, minG = 255, minB = 255, maxR = 0, maxG = 0, maxB = 0;

                    for (int i = 0; i < 16; i++)
                    {
                        int x = Math.Min(bx * 4 + (i % 4), size - 1);
                        int y = Math.Min(by * 4 + (i / 4), size - 1);
                        int o = (y * size + x) * 4;

                        block[i, 0] = bgra[o + 2];
                        block[i, 1] = bgra[o + 1];
                        block[i, 2] = bgra[o];

                        minR = Math.Min(minR, block[i, 0]); maxR = Math.Max(maxR, block[i, 0]);
                        minG = Math.Min(minG, block[i, 1]); maxG = Math.Max(maxG, block[i, 1]);
                        minB = Math.Min(minB, block[i, 2]); maxB = Math.Max(maxB, block[i, 2]);
                    }

                    ushort c0 = To565(maxR, maxG, maxB);
                    ushort c1 = To565(minR, minG, minB);

                    // 4 colors mode needs c0 > c1
                    if (c0 < c1)
                        (c0, c1) = (c1, c0);

                    uint indices = 0;

                    if (c0 != c1)
                    {
                        From565(c0, out int r0, out int g0, out int b0);
                        From565(c1, out int r1, out int g1, out int b1);

                        var palette = new[,]
                        {
                            { r0, g0, b0 },
                            { r1, g1, b1 },
                            { (2 * r0 + r1) / 3, (2 * g0 + g1) / 3, (2 * b0 + b1) / 3 },
                            { (r0 + 2 * r1) / 3, (g0 + 2 * g1) / 3, (b0 + 2 * b1) / 3 }
                        };

                        for (int i = 0; i < 16; i++)
                        {
                            int best = 0, bestDistance = int.MaxValue;

                            for (int p = 0; p < 4; p++)
                            {
                                int dr = block[i, 0] - palette[p, 0], dg = block[i, 1] - palette[p, 1], db = block[i, 2] - palette[p, 2];
                                int distance = dr * dr + dg * dg + db * db;

                                if (distance < bestDistance)
                                {
                                    bestDistance = distance;
                                    best = p;
                                }
                            }

                            indices |= (uint)best << (2 * i);
                        }
                    }

                    output[position++] = (byte)(c0 & 0xFF);
                    output[position++] = (byte)(c0 >> 8);
                    output[position++] = (byte)(c1 & 0xFF);
                    output[position++] = (byte)(c1 >> 8);
                    output[position++] = (byte)(indices & 0xFF);
                    output[position++] = (byte)((indices >> 8) & 0xFF);
                    output[position++] = (byte)((indices >> 16) & 0xFF);
                    output[position++] = (byte)((indices >> 24) & 0xFF);
                }
            }

            return output;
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
        public static void Apply(long placeId, string versionDirectory)
        {
            const string LOG_IDENT = "Skyboxes::Apply";

            try
            {
                var all = Load();
                var chosen = Choose(all, placeId);

                App.Logger.WriteLine(LOG_IDENT, $"{all.Count} skybox(es) saved, game {placeId}, chosen: {chosen?.Name ?? "none"}");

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

                var written = new List<string>();

                // the sky files of the Roblox version are searched by name, because their folder has changed between versions
                var targets = FindSkyFiles(versionDirectory);

                if (targets.Count == 0)
                {
                    App.Logger.WriteLine(LOG_IDENT, "No sky texture found in the Roblox folder, using the default locations");

                    // what Roblox has in its sky folders, to understand why the names don't match
                    foreach (string dir in Directory.EnumerateDirectories(versionDirectory, "*sky*", SearchOption.AllDirectories).Take(10))
                    {
                        var names = Directory.EnumerateFiles(dir).Take(30).Select(Path.GetFileName);
                        App.Logger.WriteLine(LOG_IDENT, $"{Path.GetRelativePath(versionDirectory, dir)}: {string.Join(", ", names)}");
                    }

                    foreach (string folder in new[] { @"PlatformContent\pc\textures\sky", @"content\sky", @"content\textures\sky" })
                        foreach (string face in Faces)
                            targets.Add((Path.Combine(folder, $"sky512_{face}.tex"), face));
                }

                foreach (var (relative, face) in targets)
                {
                    string target = Path.Combine(Paths.Modifications, relative);
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    File.Copy(FacePath(chosen.Id, face), target, true);
                    written.Add(target);
                    App.Logger.WriteLine(LOG_IDENT, $"Skybox face {face} -> {relative}");
                }

                Directory.CreateDirectory(Folder);
                File.WriteAllText(AppliedFile, JsonSerializer.Serialize(written));
            }
            catch (Exception ex)
            {
                App.Logger.WriteException(LOG_IDENT, ex);
            }
        }

        // sky files of the Roblox version: names like sky512_bk.tex, in whichever folder they are
        private static List<(string Relative, string Face)> FindSkyFiles(string versionDirectory)
        {
            var result = new List<(string, string)>();

            if (!Directory.Exists(versionDirectory))
                return result;

            var regex = new Regex(@"^sky\w*?_(bk|dn|ft|lf|rt|up)\.(tex|dds)$", RegexOptions.IgnoreCase);

            foreach (string file in Directory.EnumerateFiles(versionDirectory, "sky*", SearchOption.AllDirectories))
            {
                var match = regex.Match(Path.GetFileName(file));

                if (!match.Success)
                    continue;

                result.Add((Path.GetRelativePath(versionDirectory, file), match.Groups[1].Value.ToLowerInvariant()));

                // header of the original file, to know its format if it ever changes again
                try
                {
                    using var stream = File.OpenRead(file);
                    var header = new byte[8];
                    int read = stream.Read(header, 0, 8);
                    App.Logger.WriteLine("Skyboxes::Find", $"{Path.GetRelativePath(versionDirectory, file)} ({stream.Length} bytes, starts with {BitConverter.ToString(header, 0, read)})");
                }
                catch { }
            }

            return result;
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
                        File.WriteAllBytes(FacePath(entry.Id, face), ToTex(Convert.FromBase64String(data)));
                }

                added.Add(entry);
            }

            existing.AddRange(added);
            return added;
        }
    }
}
