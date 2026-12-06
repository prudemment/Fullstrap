namespace Bloxstrap.Fullstrap
{
    public static class PotatoTextures
    {
        private const string Particles = @"content\textures\particles";
        private const string Textures = @"content\textures";
        private const string Sky = @"content\sky";
        private const string Materials = @"PlatformContent\pc\textures";
        private const string Terrain = @"PlatformContent\pc\terrain";

        private static readonly byte[] TransparentPng = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==");

        public static byte[] Transparent() => Dds(new byte[16]);

        public static byte[] Flat() => Dds(new byte[] { 255, 255, 0, 0, 0, 0, 0, 0, 0x18, 0xC6, 0x18, 0xC6, 0, 0, 0, 0 });

        public static IReadOnlyList<string> Apply(string versionDirectory, ICollection<string> userMods)
        {
            var replaced = new List<string>();

            Replace(versionDirectory, Particles, "*.dds", Transparent(), userMods, replaced);
            Replace(versionDirectory, Particles, "*.png", TransparentPng, userMods, replaced);
            Replace(versionDirectory, Textures, "*.dds", Flat(), userMods, replaced, "particles");
            Replace(versionDirectory, Sky, "*.dds", Flat(), userMods, replaced);
            Replace(versionDirectory, Materials, "*.dds", Flat(), userMods, replaced);
            Replace(versionDirectory, Terrain, "*.dds", Flat(), userMods, replaced);

            return replaced;
        }

        private static void Replace(string versionDirectory, string folder, string pattern, byte[] content, ICollection<string> userMods, List<string> replaced, string? skipFolder = null)
        {
            string directory = Path.Combine(versionDirectory, folder.Replace('\\', Path.DirectorySeparatorChar));

            if (!Directory.Exists(directory))
                return;

            foreach (string file in Directory.GetFiles(directory, pattern, SearchOption.AllDirectories))
            {
                string relative = Path.GetRelativePath(versionDirectory, file).Replace('/', '\\');

                if (skipFolder is not null && relative.Contains(@"\" + skipFolder + @"\", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (replaced.Contains(relative))
                    continue;

                if (userMods.Contains(relative, StringComparer.OrdinalIgnoreCase))
                    continue;

                try
                {
                    if (new FileInfo(file).Length != content.Length || !File.ReadAllBytes(file).SequenceEqual(content))
                    {
                        File.SetAttributes(file, File.GetAttributes(file) & ~FileAttributes.ReadOnly);
                        File.WriteAllBytes(file, content);
                    }

                    replaced.Add(relative);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    App.Logger.WriteException("PotatoTextures::Replace", ex);
                }
            }
        }

        private static byte[] Dds(byte[] block)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);

            writer.Write(Encoding.ASCII.GetBytes("DDS "));
            writer.Write(124);
            writer.Write(0x00081007);
            writer.Write(4);
            writer.Write(4);
            writer.Write(block.Length);
            writer.Write(new byte[8 + 44]);
            writer.Write(32);
            writer.Write(0x4);
            writer.Write(Encoding.ASCII.GetBytes("DXT5"));
            writer.Write(new byte[20]);
            writer.Write(0x1000);
            writer.Write(new byte[16]);
            writer.Write(block);
            writer.Flush();

            return stream.ToArray();
        }
    }
}
