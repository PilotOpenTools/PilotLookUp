using System;
using System.IO;
using System.Xml.Linq;

namespace PilotLookUp.Model.Services
{
    internal static class DisplaySettings
    {
        private static readonly string SettingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PilotLookUp", "settings.xml");

        public static bool ShowServerName
        {
            get
            {
                try
                {
                    if (!File.Exists(SettingsPath)) return true;
                    return (bool?)XDocument.Load(SettingsPath).Root?.Element("ShowServerName") ?? true;
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                    ex is System.Xml.XmlException || ex is FormatException)
                {
                    return true;
                }
            }
        }

        public static void Save(bool showServerName)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
            var document = new XDocument(new XElement("PilotLookUp",
                new XElement("ShowServerName", showServerName)));
            document.Save(SettingsPath);
        }
    }
}
