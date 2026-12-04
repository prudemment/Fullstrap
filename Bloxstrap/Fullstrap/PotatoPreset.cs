namespace Bloxstrap.Fullstrap
{
    public static class PotatoPreset
    {
        public static readonly IReadOnlyDictionary<string, string> Flags = new Dictionary<string, string>
        {
            { "DFFlagTextureQualityOverrideEnabled", "True" },
            { "DFIntTextureQualityOverride", "0" },
            { "FIntDebugForceMSAASamples", "1" },
            { "DFIntDebugFRMQualityLevelOverride", "1" },
            { "FIntFRMMaxGrassDistance", "0" },
            { "FIntFRMMinGrassDistance", "0" },
            { "FIntGrassMovementReducedMotionFactor", "0" },
            { "DFIntCSGLevelOfDetailSwitchingDistance", "0" },
            { "DFIntCSGLevelOfDetailSwitchingDistanceL12", "0" },
            { "DFIntCSGLevelOfDetailSwitchingDistanceL23", "0" },
            { "DFIntCSGLevelOfDetailSwitchingDistanceL34", "0" },
            { "DFFlagDebugPauseVoxelizer", "True" },
            { "FFlagDebugSkyGray", "True" },
            { "DFFlagDisableDPIScale", "False" },
        };

        public static void Enable(FastFlagManager flags, Dictionary<string, string?> backup)
        {
            backup.Clear();

            foreach (var pair in Flags)
            {
                backup[pair.Key] = flags.GetValue(pair.Key);
                flags.SetValue(pair.Key, pair.Value);
            }
        }

        public static void Disable(FastFlagManager flags, Dictionary<string, string?> backup)
        {
            foreach (var pair in Flags)
            {
                backup.TryGetValue(pair.Key, out string? previous);
                flags.SetValue(pair.Key, previous);
            }

            backup.Clear();
        }
    }
}
