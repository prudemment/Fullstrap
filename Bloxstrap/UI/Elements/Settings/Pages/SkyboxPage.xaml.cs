using System.Windows;
using System.Windows.Controls;

using Wpf.Ui.Common;
using Wpf.Ui.Controls;

using Bloxstrap.Fullstrap;
using Bloxstrap.UI.Elements.Dialogs;

namespace Bloxstrap.UI.Elements.Settings.Pages
{
    /// <summary>
    /// Interaction logic for SkyboxPage.xaml
    /// </summary>
    public partial class SkyboxPage
    {
        private readonly List<SkyboxEntry> _skyboxes = Skyboxes.Load();
        private readonly HashSet<string> _selected = new();
        private bool _exportMode;

        // the top bar of the window shows the import / export buttons
        public event EventHandler? ExportModeChanged;

        public bool ExportMode => _exportMode;

        public bool AllSelected => _skyboxes.Count > 0 && _skyboxes.All(x => _selected.Contains(x.Id));

        public SkyboxPage()
        {
            InitializeComponent();
            Rebuild();
        }

        private Window? Owner => Window.GetWindow(this);

        private void Persist() => Skyboxes.Save(_skyboxes);

        private void Rebuild()
        {
            ListPanel.Children.Clear();
            EmptyText.Visibility = _skyboxes.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            foreach (var entry in _skyboxes)
                ListPanel.Children.Add(BuildRow(entry));
        }

        private static string Scope(SkyboxEntry entry)
        {
            if (entry.OnlyGames.Count > 0)
                return String.Format(Strings.Fullstrap_Skybox_Scope_Only, entry.OnlyGames.Count);

            if (entry.ExceptGames.Count > 0)
                return String.Format(Strings.Fullstrap_Skybox_Scope_Except, entry.ExceptGames.Count);

            return Strings.Fullstrap_Skybox_Scope_All;
        }

        private UIElement BuildRow(SkyboxEntry entry)
        {
            var card = new Card { Margin = new Thickness(0, 8, 0, 0) };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            int column = 0;

            if (_exportMode)
            {
                var check = new CheckBox { IsChecked = _selected.Contains(entry.Id), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
                check.Checked += (_, _) => { _selected.Add(entry.Id); ExportModeChanged?.Invoke(this, EventArgs.Empty); };
                check.Unchecked += (_, _) => { _selected.Remove(entry.Id); ExportModeChanged?.Invoke(this, EventArgs.Empty); };
                grid.Children.Add(check);
            }

            column = 1;

            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            texts.Children.Add(new TextBlock { Text = entry.Name, FontSize = 14 });

            var scope = new TextBlock { Text = Scope(entry), FontSize = 12 };
            scope.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorSecondaryBrush");
            texts.Children.Add(scope);

            if (!Skyboxes.IsComplete(entry))
            {
                var warning = new TextBlock { Text = Strings.Fullstrap_Skybox_Incomplete, FontSize = 12, Foreground = System.Windows.Media.Brushes.OrangeRed };
                texts.Children.Add(warning);
            }

            Grid.SetColumn(texts, column);
            grid.Children.Add(texts);

            var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            var export = new Wpf.Ui.Controls.Button { Icon = SymbolRegular.ArrowUpload24, Appearance = ControlAppearance.Transparent, ToolTip = Strings.Fullstrap_Skybox_ExportOne };
            export.Click += (_, _) => ExportFile(new[] { entry });

            var settings = new Wpf.Ui.Controls.Button { Icon = SymbolRegular.Settings24, Appearance = ControlAppearance.Transparent, ToolTip = Strings.Fullstrap_Skybox_Settings, Margin = new Thickness(4, 0, 4, 0) };
            settings.Click += (_, _) => Edit(entry);

            var delete = new Wpf.Ui.Controls.Button { Icon = SymbolRegular.Delete24, Appearance = ControlAppearance.Transparent, ToolTip = Strings.Fullstrap_Skybox_Delete, Margin = new Thickness(0, 0, 8, 0) };
            delete.Click += (_, _) => Remove(entry);

            var toggle = new ToggleSwitch { IsChecked = entry.Enabled, VerticalAlignment = VerticalAlignment.Center };
            toggle.Checked += (_, _) => { entry.Enabled = true; Persist(); };
            toggle.Unchecked += (_, _) => { entry.Enabled = false; Persist(); };

            actions.Children.Add(export);
            actions.Children.Add(settings);
            actions.Children.Add(delete);
            actions.Children.Add(toggle);

            Grid.SetColumn(actions, 2);
            grid.Children.Add(actions);

            card.Content = grid;
            return card;
        }

        private void Edit(SkyboxEntry? entry)
        {
            var dialog = new SkyboxEditDialog(entry, _skyboxes.Count + 1) { Owner = Owner };
            dialog.ShowDialog();

            if (!dialog.Saved)
                return;

            if (entry is null)
                _skyboxes.Add(dialog.Entry);
            else
            {
                int index = _skyboxes.IndexOf(entry);
                _skyboxes[index] = dialog.Entry;
            }

            Persist();
            Rebuild();
        }

        private void Remove(SkyboxEntry entry)
        {
            if (Frontend.ShowMessageBox(String.Format(Strings.Fullstrap_Skybox_DeleteConfirm, entry.Name), MessageBoxImage.Question, MessageBoxButton.YesNo) != MessageBoxResult.Yes)
                return;

            _skyboxes.Remove(entry);
            _selected.Remove(entry.Id);
            Skyboxes.Delete(entry);
            Persist();
            Rebuild();
        }

        private void New_Click(object sender, RoutedEventArgs e) => Edit(null);

        private void ExportFile(IEnumerable<SkyboxEntry> entries)
        {
            var list = entries.ToList();
            var dialog = new Microsoft.Win32.SaveFileDialog { Filter = Strings.Fullstrap_Skybox_FileFilter, FileName = list.Count == 1 ? list[0].Name : "skyboxes" };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                Skyboxes.Export(list, dialog.FileName);
                Frontend.ShowMessageBox(Strings.Fullstrap_Skybox_Export_Done, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("SkyboxPage::Export", ex);
                Frontend.ShowMessageBox(ex.Message, MessageBoxImage.Error);
            }
        }

        // buttons of the top bar

        public void ImportFile()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog { Filter = Strings.Fullstrap_Skybox_FileFilter };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                var added = Skyboxes.Import(dialog.FileName, _skyboxes);
                Persist();
                Rebuild();
                Frontend.ShowMessageBox(String.Format(Strings.Fullstrap_Skybox_Import_Done, added.Count), MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("SkyboxPage::Import", ex);
                Frontend.ShowMessageBox(String.Format(Strings.Fullstrap_Skybox_Import_Failed, ex.Message), MessageBoxImage.Error);
            }
        }

        public void BeginExport()
        {
            _exportMode = true;
            _selected.Clear();
            Rebuild();
            ExportModeChanged?.Invoke(this, EventArgs.Empty);
        }

        public void CancelExport()
        {
            _exportMode = false;
            _selected.Clear();
            Rebuild();
            ExportModeChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SelectAll(bool selected)
        {
            _selected.Clear();

            if (selected)
            {
                foreach (var entry in _skyboxes)
                    _selected.Add(entry.Id);
            }

            Rebuild();
            ExportModeChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ConfirmExport()
        {
            var chosen = _skyboxes.Where(x => _selected.Contains(x.Id)).ToList();

            if (chosen.Count == 0)
            {
                Frontend.ShowMessageBox(Strings.Fullstrap_Skybox_Export_NoneSelected, MessageBoxImage.Information);
                return;
            }

            ExportFile(chosen);
            CancelExport();
        }
    }
}
