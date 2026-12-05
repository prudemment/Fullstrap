namespace Bloxstrap.Fullstrap
{
    public static class PotatoTextures
    {
        private const string Particles = @"content\textures\particles";
        private const string Materials = @"PlatformContent\pc\textures";

        public static byte[] Transparent() => Dds(new byte[16]);

        public static byte[] Flat() => Dds(new byte[] { 255, 255, 0, 0, 0, 0, 0, 0, 0x18, 0xC6, 0x18, 0xC6, 0, 0, 0, 0 });

        public static IReadOnlyList<string> Apply(string versionDirectory, ICollection<string> userMods)
        {
            var replaced = new List<string>();

            Replace(versionDirectory, Particles, "*.dds", Transparent(), userMods, replaced);
            Replace(versionDirectory, Materials, "*diffuse*.dds", Flat(), userMods, replaced);

            return replaced;
        }

        private static void Replace(string versionDirectory, string folder, string pattern, byte[] content, ICollection<string> userMods, List<string> replaced)
        {
            string directory = Path.Combine(versionDirectory, folder.Replace('\\', Path.DirectorySeparatorChar));

            if (!Directory.Exists(directory))
                return;

            foreach (string file in Directory.GetFiles(directory, pattern, SearchOption.AllDirectories))
            {
                string relative = Path.GetRelativePath(versionDirectory, file).Replace('/', '\\');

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
