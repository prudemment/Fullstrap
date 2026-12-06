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

        public IReadOnlyList<string> StartupChoices { get; } = new List<string> { "Fullstrap" };

        public string StartupBootstrapper
        {
            get => App.Settings.Prop.StartupBootstrapper;
            set => App.Settings.Prop.StartupBootstrapper = value;
        }

        private string _updateStatus = $"Version actuelle : {App.Version}";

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
                UpdateStatus = "Recherche d'une mise à jour...";

                var update = await Updater.Check();

                UpdateStatus = update.State switch
                {
                    UpdateState.Available => $"Version {update.Version} disponible",
                    UpdateState.UpToDate => $"Tu as la dernière version ({App.Version})",
                    UpdateState.NotReady => $"La version {update.Version} n'est pas encore prête",
                    UpdateState.NoRelease => $"Aucune version publiée (version actuelle : {App.Version})",
                    _ => "Impossible de vérifier les mises à jour"
                };

                if (update.State != UpdateState.Available)
                    return;

                if (Updater.OtherInstancesRunning())
                {
                    Frontend.ShowMessageBox("Ferme Roblox et les autres fenêtres de Fullstrap avant de mettre à jour.", MessageBoxImage.Warning);
                    return;
                }

                var result = Frontend.ShowMessageBox($"Installer la version {update.Version} ? Fullstrap va redémarrer et les modifications non enregistrées seront perdues.", MessageBoxImage.Question, MessageBoxButton.YesNo);

                if (result != MessageBoxResult.Yes)
                    return;

                UpdateStatus = $"Téléchargement de la version {update.Version}...";

                Updater.Start(await Updater.Download(update), new[] { "-settings" });
                App.Terminate();
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("BloxstrapViewModel::Update", ex);
                UpdateStatus = "La mise à jour a échoué";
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
                Frontend.ShowMessageBox("Ferme Roblox avant de réinitialiser.", MessageBoxImage.Warning);
                return;
            }

            var result = Frontend.ShowMessageBox("Remettre tous les paramètres de Fullstrap à zéro, y compris les fast flags, les curseurs et la police ? L'historique est conservé.", MessageBoxImage.Warning, MessageBoxButton.YesNo);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                FlagDraft.Text = null;
                App.PendingSettingTasks.Clear();
                FullReset.Run();
                Frontend.ShowMessageBox("Paramètres réinitialisés. Fullstrap va se fermer.", MessageBoxImage.Information);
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
