namespace Bloxstrap.Fullstrap
{
    public static class CursorMod
    {
        private static readonly byte[] PngHeader = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

        public const string Arrow = @"content\textures\Cursors\KeyboardMouse\ArrowCursor.png";
        public const string ArrowFar = @"content\textures\Cursors\KeyboardMouse\ArrowFarCursor.png";
        public const string TextBeam = @"content\textures\Cursors\KeyboardMouse\IBeamCursor.png";
        public const string ShiftLock = @"content\textures\MouseLockedCursor.png";

        public static string TargetPath(string relative) => Path.Combine(Paths.Modifications, relative);

        public static bool IsPng(string path)
        {
            var header = new byte[PngHeader.Length];

            using var stream = File.OpenRead(path);

            return stream.Read(header, 0, header.Length) == header.Length && header.SequenceEqual(PngHeader);
        }

        public static void Install(string source, string relative)
        {
            if (!IsPng(source))
                throw new InvalidDataException("Ce fichier n'est pas une image PNG.");

            string target = TargetPath(relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);

            if (File.Exists(target))
                File.SetAttributes(target, FileAttributes.Normal);

            File.Copy(source, target, true);
        }

        public static void Remove(string relative)
        {
            string target = TargetPath(relative);

            if (!File.Exists(target))
                return;

            File.SetAttributes(target, FileAttributes.Normal);
            File.Delete(target);
        }
    }
}
