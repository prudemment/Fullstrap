using System.Xml.Linq;

namespace Bloxstrap.Fullstrap
{
    public static class RobloxGameSettings
    {
        public static string FilePath => Path.Combine(Paths.LocalAppData, "Roblox", "GlobalBasicSettings_13.xml");

        public static string? Read(string path, string name)
        {
            if (!File.Exists(path))
                return null;

            return Find(XDocument.Load(path), name)?.Value;
        }

        public static void WriteFramerateCap(string path, int value)
        {
            var document = XDocument.Load(path);

            if (!File.Exists(path + ".fullstrap.bak"))
                File.Copy(path, path + ".fullstrap.bak");

            Set(document, "int", "FramerateCap", value.ToString(CultureInfo.InvariantCulture));

            document.Save(path);
        }

        public static void WriteExisting(string path, string name, string value)
        {
            var document = XDocument.Load(path);
            var element = Find(document, name);

            if (element is null)
                return;

            if (!File.Exists(path + ".fullstrap.bak"))
                File.Copy(path, path + ".fullstrap.bak");

            element.Value = value;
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
