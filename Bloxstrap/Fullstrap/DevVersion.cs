using System.Reflection;

namespace Bloxstrap.Fullstrap
{
    // read from "fullstrap versions/version dev.txt" (embedded at build time)
    public static class DevVersion
    {
        public static readonly string Value = Read();

        private static string Read()
        {
            try
            {
                using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Fullstrap.DevVersion.txt");

                if (stream is not null)
                {
                    using var reader = new StreamReader(stream);
                    string text = reader.ReadToEnd().Trim().TrimStart('v', 'V');

                    if (text.Length > 0)
                        return text;
                }
            }
            catch (Exception)
            {
            }

            return "?";
        }
    }
}
