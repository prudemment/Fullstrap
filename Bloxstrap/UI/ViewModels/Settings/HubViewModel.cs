using System.Windows;
using System.Windows.Input;

using Microsoft.Win32;

using CommunityToolkit.Mvvm.Input;

using Bloxstrap.Fullstrap;

namespace Bloxstrap.UI.ViewModels.Settings
{
    public record BootstrapperEntry(string Name, string Description, string Status);

    public class CursorSlot : NotifyPropertyChangedViewModel
    {
        private readonly string _target;

        public string Label { get; }

        public CursorSlot(string label, string target)
        {
            Label = label;
            _target = target;
        }

        public string State => File.Exists(CursorMod.TargetPath(_target)) ? "Personnalisé" : "Par défaut";

        public ICommand ChooseCommand => new RelayCommand(Choose);

        public ICommand ResetCommand => new RelayCommand(Reset);

        private void Choose()
        {
            var dialog = new OpenFileDialog { Filter = "Image PNG|*.png" };

            if (dialog.ShowDialog() == true)
                Run(() => CursorMod.Install(dialog.FileName, _target));
        }

        private void Reset() => Run(() => CursorMod.Remove(_target));

        private void Run(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("CursorSlot::Run", ex);
                Frontend.ShowMessageBox(ex.Message, MessageBoxImage.Error);
            }

            OnPropertyChanged(nameof(State));
        }
    }

    public class HubViewModel : NotifyPropertyChangedViewModel
    {
        public IReadOnlyList<BootstrapperEntry> Bootstrappers { get; } = new List<BootstrapperEntry>
        {
            new("Fullstrap", "Le nécessaire, et beaucoup plus.", "Installé"),
            new("Bladstrap", "Dédié à Blade Ball.", "Bientôt"),
            new("Traderstrap", "Dédié aux traders.", "Bientôt"),
            new("Designstrap", "Dédié aux créateurs.", "Bientôt"),
            new("Korblestrap", "Cosmétiques côté client.", "Bientôt"),
        };

        // only installed bootstrappers can be picked
        public IReadOnlyList<string> StartupChoices { get; } = new List<string> { "Fullstrap" };

        public string StartupBootstrapper
        {
            get => App.Settings.Prop.StartupBootstrapper;
            set => App.Settings.Prop.StartupBootstrapper = value;
        }

        public IReadOnlyList<CursorSlot> Cursors { get; } = new List<CursorSlot>
        {
            new("Flèche", CursorMod.Arrow),
            new("Flèche (objet éloigné)", CursorMod.ArrowFar),
            new("Saisie de texte", CursorMod.TextBeam),
            new("Shift lock", CursorMod.ShiftLock),
        };

        public ICommand AddShortcutsCommand => new RelayCommand(AddShortcuts);

        private void AddShortcuts()
        {
            string desktop = Path.Combine(Paths.Desktop, $"{App.ProjectName}.lnk");
            string startMenu = Path.Combine(Paths.WindowsStartMenu, $"{App.ProjectName}.lnk");

            Shortcut.Create(Paths.Application, "", desktop);
            Shortcut.Create(Paths.Application, "", startMenu);

            if (File.Exists(desktop) && File.Exists(startMenu))
                Frontend.ShowMessageBox("Fullstrap est sur ton bureau et dans le menu Démarrer.", MessageBoxImage.Information);
        }
    }
}
