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

        public async Task LaunchGame(long placeId)
        {
            if (App.FastFlags.Changed || FlagDraft.Pending || App.PendingSettingTasks.Any())
            {
                var result = Frontend.ShowMessageBox(Strings.Fullstrap_Home_UnsavedBeforeLaunch, MessageBoxImage.Warning, MessageBoxButton.YesNoCancel);

                if (result == MessageBoxResult.Cancel || result == MessageBoxResult.None)
                    return;

                if (result == MessageBoxResult.Yes)
                {
                    if (!Save())
                        return;

                    await _downloads;
                }
                else
                {
                    SkipUnsavedCheck = true;
                }
            }

            LaunchArguments = $"roblox://experiences/start?placeId={placeId}";
            LaunchRequested = true;
            CloseWindow();
        }

        private void SaveSettings() => Save();

        private bool Save()
        {
            const string LOG_IDENT = "MainWindowViewModel::SaveSettings";

            if (!FlagDraft.TryCommit(out string error))
            {
                Frontend.ShowMessageBox(error, MessageBoxImage.Error);
                return false;
            }

            App.Settings.Save();
            App.State.Save();
            App.FastFlags.Save();

            foreach (var pair in App.PendingSettingTasks)
            {
                var task = pair.Value;

                if (task.Changed)
                {
                    App.Logger.WriteLine(LOG_IDENT, $"Executing pending task '{task}'");
                    task.Execute();

                    if (task is EmojiModPresetTask emoji)
                        _downloads = emoji.Download;
                }
            }

            App.PendingSettingTasks.Clear();

            RequestSaveNoticeEvent?.Invoke(this, EventArgs.Empty);

            return true;
        }
    }
}
