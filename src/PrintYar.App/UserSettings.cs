using System;
using System.IO;
using System.Xml.Serialization;

namespace PrintYar.App
{
    [Serializable]
    public sealed class UserSettings
    {
        public string PrinterName { get; set; }
        public bool Grayscale { get; set; }
        public string ScaleMode { get; set; }
        public decimal CustomScalePercent { get; set; }
        public bool ReverseEvenPages { get; set; }

        public static UserSettings CreateDefaults()
        {
            return new UserSettings
            {
                PrinterName = string.Empty,
                Grayscale = false,
                ScaleMode = "Fit",
                CustomScalePercent = 100m,
                ReverseEvenPages = true
            };
        }

        public static UserSettings Load()
        {
            var path = GetSettingsPath();
            if (!File.Exists(path)) return CreateDefaults();

            try
            {
                var serializer = new XmlSerializer(typeof(UserSettings));
                using (var stream = File.OpenRead(path))
                {
                    var settings = serializer.Deserialize(stream) as UserSettings;
                    if (settings == null) return CreateDefaults();
                    if (settings.CustomScalePercent < 10m || settings.CustomScalePercent > 200m)
                        settings.CustomScalePercent = 100m;
                    if (string.IsNullOrWhiteSpace(settings.ScaleMode)) settings.ScaleMode = "Fit";
                    return settings;
                }
            }
            catch
            {
                return CreateDefaults();
            }
        }

        public void Save()
        {
            var path = GetSettingsPath();
            var directory = Path.GetDirectoryName(path);
            Directory.CreateDirectory(directory);
            var temporary = path + ".tmp";
            var serializer = new XmlSerializer(typeof(UserSettings));
            using (var stream = File.Create(temporary)) serializer.Serialize(stream, this);
            if (File.Exists(path)) File.Delete(path);
            File.Move(temporary, path);
        }

        private static string GetSettingsPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "PrintYar", "settings.xml");
        }
    }
}
