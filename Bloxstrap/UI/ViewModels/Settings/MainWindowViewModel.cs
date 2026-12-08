using System.Windows;
using System.Windows.Input;
using Bloxstrap.UI.Elements.About;
using Bloxstrap.Fullstrap;
using Bloxstrap.Models.SettingTasks;
using CommunityToolkit.Mvvm.Input;

namespace Bloxstrap.UI.ViewModels.Settings
{
    public class MainWindowViewModel : NotifyPropertyChangedViewModel
    {
        public ICommand OpenAboutCommand => new RelayCommand(OpenAbout);
        
        public ICommand SaveSettingsCommand => new RelayCommand(SaveSettings);
        
        public ICommand SaveAndLaunchCommand => new AsyncRelayCommand(SaveAndLaunch);

        public ICommand CloseWindowCommand => new RelayCommand(CloseWindow);

        public EventHandler? RequestSaveNoticeEvent;
        
        public EventHandler? RequestCloseWindowEvent;

        public bool LaunchRequested { get; private set; }

        public string? LaunchArguments { get; private set; }

        public bool SkipUnsavedCheck { get; private set; }

        private Task _downloads = Task.CompletedTask;

        public bool TestModeEnabled
        {
            get => App.LaunchSettings.TestModeFlag.Active;
            set
            {
                if (value)
                {
                    var result = Frontend.ShowMessageBox(Strings.Menu_TestMode_Prompt, MessageBoxImage.Information, MessageBoxButton.YesNo);

                    if (result != MessageBoxResult.Yes)
                        return;
                }

                App.LaunchSettings.TestModeFlag.Active = value;
            }
        }

        private void OpenAbout() => new MainWindow().ShowDialog();

        private void CloseWindow() => RequestCloseWindowEvent?.Invoke(this, EventArgs.Empty);

        private async Task SaveAndLaunch()
        {
            if (!Save())
                return;

            await _downloads;

            LaunchRequested = true;
            CloseWindow();
        }

        public async Task LaunchGame(long placeId, string name)
        {
            // 1. offer to save the changes, 2. ask to confirm the launch
            var save = await SettingsSaver.AskToSave(Strings.Fullstrap_Home_UnsavedBeforeLaunch);

            if (save == MessageBoxResult.Cancel)
                return;

            var confirm = Frontend.ShowMessageBox(String.Format(Strings.Fullstrap_Home_ConfirmLaunch, name), MessageBoxImage.Question, MessageBoxButton.YesNo);

            if (confirm != MessageBoxResult.Yes)
                return;

            // changes that were refused to be saved are dropped
            if (SettingsSaver.HasUnsavedChanges)
                SkipUnsavedCheck = true;

            LaunchArguments = $"roblox://experiences/start?placeId={placeId}";
            LaunchRequested = true;
            CloseWindow();
        }

        private void SaveSettings() => Save();

        private bool Save()
        {
            if (!SettingsSaver.Save(out var downloads))
                return false;

            _downloads = downloads;

            RequestSaveNoticeEvent?.Invoke(this, EventArgs.Empty);

            return true;
        }
    }
}
