using System.Windows;
using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using Bloxstrap.Fullstrap;

namespace Bloxstrap.UI.ViewModels.Settings
{
    public record Choice(string Label, string Value);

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

        public IReadOnlyList<Choice> Resolutions { get; } = new List<Choice>
        {
            new("Ne pas changer", ""),
            new("1280 x 720", "1280x720"),
            new("1024 x 768", "1024x768"),
            new("800 x 600", "800x600"),
        };

        public string PotatoResolution
        {
            get => App.Settings.Prop.PotatoResolution;
            set => App.Settings.Prop.PotatoResolution = value;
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

        public bool ShowFpsOverlay
        {
            get => App.Settings.Prop.ShowFpsOverlay;
            set => App.Settings.Prop.ShowFpsOverlay = value;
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

        public ICommand GrantFpsPermissionCommand => new RelayCommand(GrantFpsPermission);

        private void GrantFpsPermission()
        {
            if (FpsPermission.Grant())
                Frontend.ShowMessageBox("Autorisation accordée. Déconnecte-toi de Windows (ou redémarre le PC) pour qu'elle prenne effet.", MessageBoxImage.Information);
            else
                Frontend.ShowMessageBox("L'autorisation n'a pas été accordée.", MessageBoxImage.Warning);
        }
    }
}
