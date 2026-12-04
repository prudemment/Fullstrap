using System.Windows;
using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using Bloxstrap.Fullstrap;

namespace Bloxstrap.UI.ViewModels.Settings
{
    // Value is "" for "leave untouched": WPF cannot select an item whose value is null
    public record Choice(string Label, string Value);

    public class PerformanceViewModel : NotifyPropertyChangedViewModel
    {
        public event EventHandler? RequestReload;

        public PerformanceViewModel()
        {
            try
            {
                string? cap = RobloxGameSettings.Read(RobloxGameSettings.FilePath, "FramerateCap");
                FramerateCap = FramerateCaps.Any(x => x.Value == cap) ? cap! : "";
                ShowPerformanceStats = RobloxGameSettings.Read(RobloxGameSettings.FilePath, "PerformanceStatsVisible") == "true";
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("PerformanceViewModel", ex);
            }
        }

        public bool PotatoMode
        {
            get => App.Settings.Prop.PotatoMode;
            set
            {
                if (value == App.Settings.Prop.PotatoMode)
                    return;

                if (value)
                    PotatoPreset.Enable(App.FastFlags, App.Settings.Prop.PotatoBackup);
                else
                    PotatoPreset.Disable(App.FastFlags, App.Settings.Prop.PotatoBackup);

                App.Settings.Prop.PotatoMode = value;
                RequestReload?.Invoke(this, EventArgs.Empty);
            }
        }

        public bool BoostHighPriority
        {
            get => App.Settings.Prop.BoostHighPriority;
            set => App.Settings.Prop.BoostHighPriority = value;
        }

        public bool BoostHighPerformanceGpu
        {
            get => App.Settings.Prop.BoostHighPerformanceGpu;
            set => App.Settings.Prop.BoostHighPerformanceGpu = value;
        }

        // ---- Roblox's own settings file ----

        public IReadOnlyList<Choice> FramerateCaps { get; } = new List<Choice>
        {
            new("Ne pas modifier", ""),
            new("30 FPS", "30"),
            new("60 FPS", "60"),
            new("120 FPS", "120"),
            new("144 FPS", "144"),
            new("165 FPS", "165"),
            new("240 FPS", "240"),
        };

        public string FramerateCap { get; set; } = "";

        public bool ShowPerformanceStats { get; set; }

        public ICommand ApplyRobloxSettingsCommand => new RelayCommand(ApplyRobloxSettings);

        private void ApplyRobloxSettings()
        {
            if (Process.GetProcessesByName(App.RobloxPlayerAppName).Any())
            {
                Frontend.ShowMessageBox("Ferme Roblox avant d'appliquer, sinon il écrasera ces réglages en se fermant.", MessageBoxImage.Warning);
                return;
            }

            try
            {
                int? cap = string.IsNullOrEmpty(FramerateCap) ? null : int.Parse(FramerateCap, CultureInfo.InvariantCulture);
                RobloxGameSettings.Write(RobloxGameSettings.FilePath, cap, ShowPerformanceStats);
                Frontend.ShowMessageBox("Réglages Roblox appliqués.", MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("PerformanceViewModel::ApplyRobloxSettings", ex);
                Frontend.ShowMessageBox(ex.Message, MessageBoxImage.Error);
            }
        }

        // ---- allowlisted fast flags ----

        private static IReadOnlyList<Choice> Choices(params (string Label, string Value)[] items) =>
            new[] { new Choice("Par défaut", "") }.Concat(items.Select(x => new Choice(x.Label, x.Value))).ToList();

        private static IReadOnlyList<Choice> Numbers(params int[] values) =>
            Choices(values.Select(x => (x.ToString(), x.ToString())).ToArray());

        private static string Get(string flag) => App.FastFlags.GetValue(flag) ?? "";

        private static void Set(string flag, string? value) => App.FastFlags.SetValue(flag, string.IsNullOrEmpty(value) ? null : value);

        public IReadOnlyList<Choice> QualityLevels { get; } = Numbers(Enumerable.Range(1, 21).ToArray());

        public IReadOnlyList<Choice> TextureLevels { get; } = Numbers(0, 1, 2, 3);

        public IReadOnlyList<Choice> MsaaLevels { get; } = Numbers(1, 2, 4);

        public IReadOnlyList<Choice> GrassDistances { get; } = Numbers(0, 50, 100, 200, 290, 500, 1000);

        public IReadOnlyList<Choice> LodDistances { get; } = Numbers(0, 100, 250, 500, 750, 1000);

        public IReadOnlyList<Choice> GrassMotion { get; } = Numbers(0, 1, 5);

        public IReadOnlyList<Choice> GraphicsApis { get; } = Choices(("Direct3D 11", "D3D11"), ("Vulkan", "Vulkan"), ("OpenGL", "OpenGL"));

        public string? QualityLevel
        {
            get => Get("DFIntDebugFRMQualityLevelOverride");
            set => Set("DFIntDebugFRMQualityLevelOverride", value);
        }

        public string? TextureLevel
        {
            get => Get("DFIntTextureQualityOverride");
            set
            {
                Set("DFFlagTextureQualityOverrideEnabled", string.IsNullOrEmpty(value) ? null : "True");
                Set("DFIntTextureQualityOverride", value);
            }
        }

        public string? Msaa
        {
            get => Get("FIntDebugForceMSAASamples");
            set => Set("FIntDebugForceMSAASamples", value);
        }

        public string? GrassMax
        {
            get => Get("FIntFRMMaxGrassDistance");
            set => Set("FIntFRMMaxGrassDistance", value);
        }

        public string? GrassMin
        {
            get => Get("FIntFRMMinGrassDistance");
            set => Set("FIntFRMMinGrassDistance", value);
        }

        public string? GrassMotionFactor
        {
            get => Get("FIntGrassMovementReducedMotionFactor");
            set => Set("FIntGrassMovementReducedMotionFactor", value);
        }

        public string? Lod
        {
            get => Get("DFIntCSGLevelOfDetailSwitchingDistance");
            set => Set("DFIntCSGLevelOfDetailSwitchingDistance", value);
        }

        public string? Lod12
        {
            get => Get("DFIntCSGLevelOfDetailSwitchingDistanceL12");
            set => Set("DFIntCSGLevelOfDetailSwitchingDistanceL12", value);
        }

        public string? Lod23
        {
            get => Get("DFIntCSGLevelOfDetailSwitchingDistanceL23");
            set => Set("DFIntCSGLevelOfDetailSwitchingDistanceL23", value);
        }

        public string? Lod34
        {
            get => Get("DFIntCSGLevelOfDetailSwitchingDistanceL34");
            set => Set("DFIntCSGLevelOfDetailSwitchingDistanceL34", value);
        }

        public string GraphicsApi
        {
            get => new[] { "D3D11", "Vulkan", "OpenGL" }.FirstOrDefault(x => Get("FFlagDebugGraphicsPrefer" + x) == "True") ?? "";
            set
            {
                foreach (string api in new[] { "D3D11", "Vulkan", "OpenGL" })
                    Set("FFlagDebugGraphicsPrefer" + api, api == value ? "True" : null);
            }
        }

        public bool GraySky
        {
            get => Get("FFlagDebugSkyGray") == "True";
            set => Set("FFlagDebugSkyGray", value ? "True" : null);
        }

        public bool PauseVoxelizer
        {
            get => Get("DFFlagDebugPauseVoxelizer") == "True";
            set => Set("DFFlagDebugPauseVoxelizer", value ? "True" : null);
        }

        public bool DisableDpiScaling
        {
            get => Get("DFFlagDisableDPIScale") == "True";
            set => Set("DFFlagDisableDPIScale", value ? "True" : null);
        }
    }
}
