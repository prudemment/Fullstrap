using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;

using Bloxstrap.UI.Elements.About;

namespace Bloxstrap.UI.ViewModels.Installer
{
    internal class LaunchMenuViewModel : NotifyPropertyChangedViewModel
    {
        public event EventHandler<NextAction>? CloseWindowRequest;

        public string Version => string.Format(Strings.Menu_About_Version, App.Version);

        private string _updateStatus = "";

        public string UpdateStatus
        {
            get => _updateStatus;
            set
            {
                _updateStatus = value;
                OnPropertyChanged(nameof(UpdateStatus));
            }
        }

        public ICommand LaunchSettingsCommand => new RelayCommand(() => CloseWindowRequest?.Invoke(this, NextAction.LaunchSettings));

        public ICommand LaunchRobloxCommand => new RelayCommand(() => CloseWindowRequest?.Invoke(this, NextAction.LaunchRoblox));

        public ICommand LaunchRobloxStudioCommand => new RelayCommand(() => CloseWindowRequest?.Invoke(this, NextAction.LaunchRobloxStudio));

        public ICommand LaunchAboutCommand => new RelayCommand(() => new MainWindow().ShowDialog());

        public ICommand LaunchHelpCommand => new RelayCommand(() => Utilities.ShellExecute(StaticContent.HelpURL));

        public ICommand LaunchGithubCommand => new RelayCommand(() => Utilities.ShellExecute(StaticContent.RepositoryURL));

        public ICommand LaunchDiscordCommand => new RelayCommand(() => Utilities.ShellExecute(StaticContent.DiscordURL));
    }
}
