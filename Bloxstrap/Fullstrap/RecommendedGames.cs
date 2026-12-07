using System.Reflection;

namespace Bloxstrap.Fullstrap
{
    // reads the list of recommended games from "game recommandations/recommandations.txt" (embedded at build time)
    public static class RecommendedGames
    {
        private const string ResourceName = "Fullstrap.GameRecommandations.txt";

        public static List<long> Load()
        {
            var ids = new List<long>();

            try
            {
                using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName);

                if (stream is null)
                    return ids;

                using var reader = new StreamReader(stream);

                foreach (var raw in reader.ReadToEnd().Split('\n'))
                {
                    string line = raw.Trim();

                    if (line.Length == 0 || line.StartsWith('#'))
                        continue;

                    if (long.TryParse(line, out long id) && id > 0 && !ids.Contains(id))
                        ids.Add(id);
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("RecommendedGames::Load", ex);
            }

            return ids;
        }
    }
}
