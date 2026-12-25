using System.Windows;
using System.Windows.Controls;

using Bloxstrap.Fullstrap;
using Bloxstrap.UI.Elements.Controls;

namespace Bloxstrap.UI.Elements.Dialogs
{
    public partial class SkyboxEditDialog
    {
        private readonly SkyboxEntry _entry;
        private readonly bool _isNew;

        // face -> image picked in this window (not copied until Save)
        private readonly Dictionary<string, string> _picked = new();
        private readonly Dictionary<string, TextBlock> _faceLabels = new();

        private readonly GameListEditor _only;
        private readonly GameListEditor _except;

        public bool Saved { get; private set; }

        public SkyboxEntry Entry => _entry;

        public SkyboxEditDialog(SkyboxEntry? entry, int numberForName)
        {
            _isNew = entry is null;
            _entry = entry is null
                ? new SkyboxEntry { Name = String.Format(Strings.Fullstrap_Skybox_Dialog_DefaultName, numberForName) }
                : new SkyboxEntry { Id = entry.Id, Name = entry.Name, Enabled = entry.Enabled, OnlyGames = entry.OnlyGames.ToList(), ExceptGames = entry.ExceptGames.ToList() };

            InitializeComponent();

            NameBox.Text = _entry.Name;

            foreach (string face in Skyboxes.Faces)
                FacesPanel.Children.Add(BuildFaceRow(face));

            _only = new GameListEditor(Strings.Fullstrap_Skybox_Games_OnlyTitle, Strings.Fullstrap_Skybox_Games_OnlyHint, _entry.OnlyGames);
            _except = new GameListEditor(Strings.Fullstrap_Skybox_Games_ExceptTitle, Strings.Fullstrap_Skybox_Games_ExceptHint, _entry.ExceptGames);
            _only.Changed += (_, _) => UpdateLists();
            _except.Changed += (_, _) => UpdateLists();

            OnlyHost.Children.Add(_only);
            ExceptHost.Children.Add(_except);

            UpdateLists();
        }

        // one list filled disables the other
        private void UpdateLists()
        {
            _only.IsEnabled = _except.Ids.Count == 0;
            _only.Opacity = _only.IsEnabled ? 1 : 0.45;
            _only.SetHint(_only.IsEnabled ? Strings.Fullstrap_Skybox_Games_OnlyHint : Strings.Fullstrap_Skybox_Games_OnlyDisabledHint);

            _except.IsEnabled = _only.Ids.Count == 0;
            _except.Opacity = _except.IsEnabled ? 1 : 0.45;
        }

        private static string FaceTitle(string face) => face switch
        {
            "up" => Strings.Fullstrap_Skybox_Face_up,
            "dn" => Strings.Fullstrap_Skybox_Face_dn,
            "ft" => Strings.Fullstrap_Skybox_Face_ft,
            "bk" => Strings.Fullstrap_Skybox_Face_bk,
            "lf" => Strings.Fullstrap_Skybox_Face_lf,
            _ => Strings.Fullstrap_Skybox_Face_rt
        };

        private string FaceStatus(string face)
        {
            if (_picked.TryGetValue(face, out string? path))
                return Path.GetFileName(path);

            return File.Exists(Skyboxes.FacePath(_entry.Id, face)) ? "✔" : Strings.Fullstrap_Skybox_Dialog_NoImage;
        }

        private Grid BuildFaceRow(string face)
        {
            var grid = new Grid { Margin = new Thickness(0, 4, 0, 0) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var title = new TextBlock { Text = FaceTitle(face), VerticalAlignment = VerticalAlignment.Center };
            var status = new TextBlock { Text = FaceStatus(face), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 8, 0) };
            status.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorSecondaryBrush");
            _faceLabels[face] = status;

            var browse = new Wpf.Ui.Controls.Button { Content = Strings.Fullstrap_Skybox_Dialog_Browse, Icon = Wpf.Ui.Common.SymbolRegular.Image24 };
            browse.Click += (_, _) =>
            {
                var dialog = new Microsoft.Win32.OpenFileDialog { Filter = Strings.Fullstrap_Skybox_ImageFilter };

                if (dialog.ShowDialog() == true)
                    Pick(face, dialog.FileName);
            };

            Grid.SetColumn(status, 1);
            Grid.SetColumn(browse, 2);
            grid.Children.Add(title);
            grid.Children.Add(status);
            grid.Children.Add(browse);
            return grid;
        }

        // same image on the 6 faces
        private void AllFaces_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog { Filter = Strings.Fullstrap_Skybox_ImageFilter };

            if (dialog.ShowDialog() != true)
                return;

            foreach (string face in Skyboxes.Faces)
                Pick(face, dialog.FileName);
        }

        private void Pick(string face, string path)
        {
            _picked[face] = path;
            _faceLabels[face].Text = FaceStatus(face);
        }

        // takes the images of a folder by the end of their names (up, dn, ft, bk, lf, rt)
        private void FromFolder_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog { Filter = Strings.Fullstrap_Skybox_ImageFilter, Multiselect = true };

            if (dialog.ShowDialog() != true)
                return;

            var names = new Dictionary<string, string[]>
            {
                ["up"] = new[] { "up", "top" },
                ["dn"] = new[] { "dn", "down", "bottom", "bt" },
                ["ft"] = new[] { "ft", "front" },
                ["bk"] = new[] { "bk", "back" },
                ["lf"] = new[] { "lf", "left" },
                ["rt"] = new[] { "rt", "right" }
            };

            foreach (string file in dialog.FileNames)
            {
                string name = Path.GetFileNameWithoutExtension(file).ToLowerInvariant();

                foreach (var (face, words) in names)
                {
                    if (words.Any(w => name.EndsWith(w)))
                    {
                        Pick(face, file);
                        break;
                    }
                }
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => Close();

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            bool complete = Skyboxes.Faces.All(face => _picked.ContainsKey(face) || File.Exists(Skyboxes.FacePath(_entry.Id, face)));

            if (!complete)
            {
                Frontend.ShowMessageBox(Strings.Fullstrap_Skybox_Dialog_MissingFaces, MessageBoxImage.Information);
                return;
            }

            try
            {
                foreach (var (face, path) in _picked)
                    Skyboxes.SaveFace(_entry.Id, face, path);
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("SkyboxEditDialog::Save", ex);
                Frontend.ShowMessageBox(ex.Message, MessageBoxImage.Error);
                return;
            }

            string name = NameBox.Text.Trim();
            _entry.Name = name.Length > 0 ? name : String.Format(Strings.Fullstrap_Skybox_Dialog_DefaultName, 1);

            Saved = true;
            Close();
        }
    }
}
