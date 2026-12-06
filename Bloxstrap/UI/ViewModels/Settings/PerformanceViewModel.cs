using Bloxstrap.Fullstrap;

namespace Bloxstrap.UI.ViewModels.Settings
{
    public class PerformanceViewModel : NotifyPropertyChangedViewModel
    {
        public bool PotatoMode
        {
            get => App.Settings.Prop.PotatoMode;
            set
            {
                if (value == App.Settings.Prop.PotatoMode)
                    return;

                if (value)
                {
                    PotatoPreset.Enable(App.FastFlags, App.Settings.Prop.PotatoBackup);
                    App.Settings.Prop.UseFastFlagManager = true;
                }
                else
                {
                    PotatoPreset.Disable(App.FastFlags, App.Settings.Prop.PotatoBackup);
                }

                App.Settings.Prop.PotatoMode = value;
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

        public bool UnlockFps
        {
            get => App.Settings.Prop.UnlockFps;
            set => App.Settings.Prop.UnlockFps = value;
        }

        public bool ShowPingOverlay
        {
            get => App.Settings.Prop.ShowPingOverlay && App.Settings.Prop.EnableActivityTracking;
            set
            {
                App.Settings.Prop.ShowPingOverlay = value;

                if (value)
                    App.Settings.Prop.EnableActivityTracking = true;
            }
        }

    }
}
