using System.Collections.ObjectModel;

namespace Bloxstrap.Models.Persistable
{
    public class Settings
    {
        // bloxstrap configuration
        public BootstrapperStyle BootstrapperStyle { get; set; } = BootstrapperStyle.FluentDialog;
        public BootstrapperIcon BootstrapperIcon { get; set; } = BootstrapperIcon.IconBloxstrap;
        public string BootstrapperTitle { get; set; } = App.ProjectName;
        public string BootstrapperIconCustomLocation { get; set; } = "";
        public Theme Theme { get; set; } = Theme.Default;
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool DeveloperMode { get; set; } = false;
        public bool CheckForUpdates { get; set; } = false;
        public bool ConfirmLaunches { get; set; } = false;
        public string Locale { get; set; } = "nil";
        public bool UseFastFlagManager { get; set; } = true;
        public bool WPFSoftwareRender { get; set; } = false;
        public bool EnableAnalytics { get; set; } = false;
        public bool BackgroundUpdatesEnabled { get; set; } = false;
        public bool DebugDisableVersionPackageCleanup { get; set; } = false;
        public string? SelectedCustomTheme { get; set; } = null;
        public WebEnvironment WebEnvironment { get; set; } = WebEnvironment.Production;
        public bool ShowNewsfeed { get; set; } = false;

        // integration configuration
        public bool EnableActivityTracking { get; set; } = true;
        public bool UseDiscordRichPresence { get; set; } = false;
        public bool HideRPCButtons { get; set; } = true;
        public bool ShowAccountOnRichPresence { get; set; } = false;
        public bool ShowServerDetails { get; set; } = false;
        public ObservableCollection<CustomIntegration> CustomIntegrations { get; set; } = new();

        // fullstrap
        public bool PotatoMode { get; set; } = false;
        public Dictionary<string, string?> PotatoBackup { get; set; } = new();
        public bool BoostHighPriority { get; set; } = false;
        public bool BoostHighPerformanceGpu { get; set; } = false;
        public List<string> GpuPreferenceApplied { get; set; } = new();
        public bool KeepGameHistory { get; set; } = true;
        public bool KeepPlaytime { get; set; } = true;
        public string StartupBootstrapper { get; set; } = "Fullstrap";
        public string PotatoResolution { get; set; } = "";
        public bool UnlockFps { get; set; } = false;
        public string? PreviousFramerateCap { get; set; } = null;
        public bool ShowFpsOverlay { get; set; } = false;
        public bool ShowPingOverlay { get; set; } = false;

        // mod preset configuration
        public bool UseDisableAppPatch { get; set; } = false;
    }
}
