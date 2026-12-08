using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using ICSharpCode.SharpZipLib.Zip;
using Microsoft.Win32;
using Bloxstrap.Fullstrap;

namespace Bloxstrap.UI.ViewModels.Settings
{
    public class BloxstrapViewModel : NotifyPropertyChangedViewModel
    {
        public WebEnvironment[] WebEnvironments => Enum.GetValues<WebEnvironment>();

        public bool UpdateCheckingEnabled
        {
            get => App.Settings.Prop.CheckForUpdates;
            set => App.Settings.Prop.CheckForUpdates = value;
        }

        public bool ConfirmLaunches
        {
            get => App.Settings.Prop.ConfirmLaunches;
            set => App.Settings.Prop.ConfirmLaunches = value;
        }

        public bool BackgroundUpdates
        {
            get => App.Settings.Prop.BackgroundUpdatesEnabled;
            set => App.Settings.Prop.BackgroundUpdatesEnabled = value;
        }

        public bool IsRobloxInstallationMissing => !App.IsPlayerInstalled && !App.IsStudioInstalled;

        public bool ForceRobloxReinstallation
        {
            get => App.State.Prop.ForceReinstall || IsRobloxInstallationMissing;
            set => App.State.Prop.ForceReinstall = value;
        }

        public IReadOnlyList<string> StartupChoices { get; } = new List<string> { "Fullstrap" };

        public string StartupBootstrapper
        {
            get => App.Settings.Prop.StartupBootstrapper;
            set => App.Settings.Prop.StartupBootstrapper = value;
        }

        private string _updateStatus = String.Format(Strings.Fullstrap_Update_Current, App.Version);

        private bool _updating;

        public string UpdateStatus
        {
            get => _updateStatus;
            private set
            {
                _updateStatus = value;
                OnPropertyChanged(nameof(UpdateStatus));
            }
        }

        public ICommand UpdateCommand => new AsyncRelayCommand(Update);

        private async Task Update()
        {
            if (_updating)
                return;

            _updating = true;

            try
            {
                UpdateStatus = Strings.Fullstrap_Update_Checking;

                var update = await Updater.Check();

                UpdateStatus = update.State switch
                {
                    UpdateState.Available => String.Format(Strings.Fullstrap_Update_Available, update.Version),
                    UpdateState.UpToDate => String.Format(Strings.Fullstrap_Update_UpToDate, App.Version),
                    UpdateState.NotReady => String.Format(Strings.Fullstrap_Update_NotReady, update.Version),
                    UpdateState.NoRelease => String.Format(Strings.Fullstrap_Update_NoRelease, App.Version),
                    _ => Strings.Fullstrap_Update_CheckFailed
                };

                if (update.State != UpdateState.Available)
                    return;

                if (Updater.OtherInstancesRunning())
                {
                    Frontend.ShowMessageBox(Strings.Fullstrap_Update_CloseFirst, MessageBoxImage.Warning);
                    return;
                }

                var result = Frontend.ShowMessageBox(String.Format(Strings.Fullstrap_Update_Confirm, update.Version), MessageBoxImage.Question, MessageBoxButton.YesNo);

                if (result != MessageBoxResult.Yes)
                    return;

                if (await SettingsSaver.AskToSave(Strings.Fullstrap_Menu_UnsavedBeforeUpdate) == MessageBoxResult.Cancel)
                    return;

                UpdateStatus = String.Format(Strings.Fullstrap_Update_Downloading, update.Version);

                Updater.Start(await Updater.Download(update), new[] { "-settings" });
                App.Terminate();
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("BloxstrapViewModel::Update", ex);
                UpdateStatus = Strings.Fullstrap_Update_Failed;
            }
            finally
            {
                _updating = false;
            }
        }

        public bool AnalyticsEnabled
        {
            get => App.Settings.Prop.EnableAnalytics;
            set => App.Settings.Prop.EnableAnalytics = value;
        }

        public WebEnvironment WebEnvironment
        {
            get => App.Settings.Prop.WebEnvironment;
            set => App.Settings.Prop.WebEnvironment = value;
        }

        public bool NewsfeedEnabled
        {
            get => App.Settings.Prop.ShowNewsfeed;
            set => App.Settings.Prop.ShowNewsfeed = value;
        }

        public Visibility WebEnvironmentVisibility => App.Settings.Prop.DeveloperMode ? Visibility.Visible : Visibility.Collapsed;

        public bool ShouldExportConfig { get; set; } = true;

        public bool ShouldExportLogs { get; set; } = true;

        public ICommand ResetEverythingCommand => new RelayCommand(ResetEverything);

        private void ResetEverything()
        {
            if (Process.GetProcessesByName(App.RobloxPlayerAppName).Any())
            {
                Frontend.ShowMessageBox(Strings.Fullstrap_Reset_CloseRoblox, MessageBoxImage.Warning);
                return;
            }

            var result = Frontend.ShowMessageBox(Strings.Fullstrap_Reset_Confirm, MessageBoxImage.Warning, MessageBoxButton.YesNo);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                FlagDraft.Text = null;
                App.PendingSettingTasks.Clear();
                FullReset.Run();
                Frontend.ShowMessageBox(Strings.Fullstrap_Reset_Done, MessageBoxImage.Information);
                App.Terminate();
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("BloxstrapViewModel::ResetEverything", ex);
                Frontend.ShowMessageBox(ex.Message, MessageBoxImage.Error);
            }
        }

        public ICommand ExportDataCommand => new RelayCommand(ExportData);

        private void ExportData()
        {
            string timestamp = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'");

            var dialog = new SaveFileDialog 
            { 
                FileName = $"fullstrap-export-{timestamp}.zip",
                Filter = $"{Strings.FileTypes_ZipArchive}|*.zip" 
            };

            if (dialog.ShowDialog() != true)
                return;

            using var memStream = new MemoryStream();
            using var zipStream = new ZipOutputStream(memStream);

            if (ShouldExportConfig)
            {
                var files = new List<string>()
                {
                    App.Settings.FileLocation,
                    App.State.FileLocation,
                    App.FastFlags.FileLocation
                };

                AddFilesToZipStream(zipStream, files, "Config/");
            }

            if (ShouldExportLogs && Directory.Exists(Paths.Logs))
            {
                var files = Directory.GetFiles(Paths.Logs)
                    .Where(x => !x.Equals(App.Logger.FileLocation, StringComparison.OrdinalIgnoreCase));

                AddFilesToZipStream(zipStream, files, "Logs/");
            }

            zipStream.CloseEntry();
            zipStream.Finish();
            memStream.Position = 0;

            using var outputStream = File.OpenWrite(dialog.FileName);
            memStream.CopyTo(outputStream);

            Process.Start("explorer.exe", $"/select,\"{dialog.FileName}\"");
        }

        private void AddFilesToZipStream(ZipOutputStream zipStream, IEnumerable<string> files, string directory)
        {
            const string LOG_IDENT = "BloxstrapViewModel::AddFilesToZipStream";

            foreach (string file in files)
            {
                if (!File.Exists(file))
                    continue;

                try
                {
                    using FileStream fileStream = File.OpenRead(file);

                    var entry = new ZipEntry(directory + Path.GetFileName(file));
                    entry.DateTime = DateTime.Now;

                    zipStream.PutNextEntry(entry);

                    fileStream.CopyTo(zipStream);
                }
                catch (IOException ex)
                {
                    App.Logger.WriteLine(LOG_IDENT, $"Failed to open '{file}'");
                    App.Logger.WriteException(LOG_IDENT, ex);
                }
            }
        }
    }
}
