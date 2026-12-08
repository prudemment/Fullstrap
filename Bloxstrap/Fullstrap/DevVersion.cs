using System.Reflection;

namespace Bloxstrap.Fullstrap
{
    // read from ".m4n/fullstrap versions/version dev.txt" (embedded at build time)
    public static class DevVersion
    {
        public static readonly string Value = Read();

        private static string Read()
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Fullstrap.DevVersion.txt")
                ?? throw new InvalidOperationException("version dev.txt is missing");

            using var reader = new StreamReader(stream);
            return reader.ReadToEnd().Trim().TrimStart('v', 'V');
        }
    }
}
