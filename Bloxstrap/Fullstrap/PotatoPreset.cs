namespace Bloxstrap.Fullstrap
{
    public static class PotatoPreset
    {
        private static readonly string[] QualityNames = { "GraphicsQualityLevel", "SavedQualityLevel" };

        private static readonly string[] LegacyFlags =
        {
            "DFFlagTextureQualityOverrideEnabled", "DFIntTextureQualityOverride", "FIntDebugForceMSAASamples",
            "DFIntDebugFRMQualityLevelOverride", "FIntFRMMaxGrassDistance", "FIntFRMMinGrassDistance",
            "FIntGrassMovementReducedMotionFactor", "DFIntCSGLevelOfDetailSwitchingDistance",
            "DFIntCSGLevelOfDetailSwitchingDistanceL12", "DFIntCSGLevelOfDetailSwitchingDistanceL23",
            "DFIntCSGLevelOfDetailSwitchingDistanceL34", "DFFlagDebugPauseVoxelizer", "FFlagDebugSkyGray",
            "DFFlagDisableDPIScale",
        };

        public static void RemoveLegacyFlags()
        {
            var backup = App.Settings.Prop.PotatoBackup;

            if (!LegacyFlags.Any(backup.ContainsKey))
                return;

            foreach (string flag in LegacyFlags)
            {
                if (!backup.TryGetValue(flag, out string? previous))
                    continue;

                App.FastFlags.SetValue(flag, previous);
                backup.Remove(flag);
            }

            App.FastFlags.Save();
            App.Settings.Save();
        }

        public static void ApplyQuality(string path, bool enable, Dictionary<string, string?> backup)
        {
            if (!File.Exists(path))
                return;

            foreach (string name in QualityNames)
            {
                string key = "Quality:" + name;

                if (enable)
                {
                    string? current = RobloxGameSettings.Read(path, name);

                    if (current is null || current == "1")
                        continue;

                    if (!backup.ContainsKey(key))
                        backup[key] = current;

                    RobloxGameSettings.WriteExisting(path, name, "1");
                }
                else if (backup.TryGetValue(key, out string? previous))
                {
                    if (previous is not null && RobloxGameSettings.Read(path, name) == "1")
                        RobloxGameSettings.WriteExisting(path, name, previous);

                    backup.Remove(key);
                }
            }
        }

        public static void Apply()
        {
            try
            {
                RemoveLegacyFlags();
                ApplyQuality(RobloxGameSettings.FilePath, App.Settings.Prop.PotatoMode, App.Settings.Prop.PotatoBackup);
                App.Settings.Save();
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("PotatoPreset::Apply", ex);
            }
        }
    }
}
