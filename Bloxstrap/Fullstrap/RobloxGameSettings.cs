using System.Xml.Linq;

namespace Bloxstrap.Fullstrap
{
    /// <summary>
    /// Edits the user settings file that Roblox itself writes (the same values as the in-game menu).
    /// Roblox rewrites this file when it closes, so it must not be running while we edit it.
    /// </summary>
    public static class RobloxGameSettings
    {
        public static string FilePath => Path.Combine(Paths.LocalAppData, "Roblox", "GlobalBasicSettings_13.xml");

        public static string? Read(string path, string name)
        {
            if (!File.Exists(path))
                return null;

            return Find(XDocument.Load(path), name)?.Value;
        }

        public static void Write(string path, int? framerateCap, bool performanceStats)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException("Lance Roblox au moins une fois puis ferme-le, pour qu'il crée son fichier de réglages.", path);

            var document = XDocument.Load(path);

            if (!File.Exists(path + ".fullstrap.bak"))
                File.Copy(path, path + ".fullstrap.bak");

            if (framerateCap is not null)
                Set(document, "int", "FramerateCap", framerateCap.Value.ToString(CultureInfo.InvariantCulture));

            Set(document, "bool", "PerformanceStatsVisible", performanceStats ? "true" : "false");

            document.Save(path);
        }

        private static XElement? Find(XDocument document, string name) =>
            document.Descendants().FirstOrDefault(x => (string?)x.Attribute("name") == name);

        private static void Set(XDocument document, string type, string name, string value)
        {
            var element = Find(document, name);

            if (element is not null)
            {
                element.Value = value;
                return;
            }

            var properties = document.Descendants("Item")
                .FirstOrDefault(x => (string?)x.Attribute("class") == "UserGameSettings")?
                .Element("Properties");

            if (properties is null)
                throw new InvalidDataException("Format du fichier de réglages Roblox non reconnu, rien n'a été modifié.");

            properties.Add(new XElement(type, new XAttribute("name", name), value));
        }
    }
}
