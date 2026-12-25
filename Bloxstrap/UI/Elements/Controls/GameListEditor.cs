using System.Windows;
using System.Windows.Controls;

using Wpf.Ui.Common;
using Wpf.Ui.Controls;

using Bloxstrap.Fullstrap;

namespace Bloxstrap.UI.Elements.Controls
{
    // list of game IDs (place IDs) with names, suggestions of most played games and an input to add more
    public class GameListEditor : StackPanel
    {
        private readonly StackPanel _suggestions = new();
        private readonly StackPanel _rows = new();
        private readonly System.Windows.Controls.TextBox _input = new() { Width = 180, VerticalContentAlignment = VerticalAlignment.Center };
        private readonly TextBlock _hint = new() { TextWrapping = TextWrapping.Wrap, FontSize = 12, Margin = new Thickness(0, 2, 0, 8) };

        public List<long> Ids { get; }

        public event EventHandler? Changed;

        public GameListEditor(string title, string hint, List<long> ids)
        {
            Ids = ids;

            var titleBlock = new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeights.Medium };
            titleBlock.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorPrimaryBrush");
            _hint.Text = hint;
            _hint.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorSecondaryBrush");

            var addButton = new Wpf.Ui.Controls.Button { Content = Strings.Fullstrap_Skybox_Games_Add, Icon = SymbolRegular.Add24, Margin = new Thickness(8, 0, 0, 0) };
            addButton.Click += (_, _) => AddFromInput();
            _input.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) AddFromInput(); };
            _input.ToolTip = Strings.Fullstrap_Skybox_Games_IdPlaceholder;

            var inputRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
            inputRow.Children.Add(_input);
            inputRow.Children.Add(addButton);

            Children.Add(titleBlock);
            Children.Add(_hint);
            Children.Add(_suggestions);
            Children.Add(_rows);
            Children.Add(inputRow);

            Refresh();
            _ = LoadSuggestions();
        }

        public void SetHint(string hint) => _hint.Text = hint;

        private void AddFromInput()
        {
            if (long.TryParse(_input.Text.Trim(), out long id) && id > 0)
                AddId(id);

            _input.Clear();
        }

        private void AddId(long id)
        {
            if (Ids.Contains(id))
                return;

            Ids.Add(id);
            Refresh();
            Changed?.Invoke(this, EventArgs.Empty);
        }

        private static string NameOf(long placeId, Dictionary<long, long> universes)
        {
            if (universes.TryGetValue(placeId, out long universe) && GameInfoCache.Get(universe) is { } info && info.Name.Length > 0)
                return info.Name;

            return "";
        }

        public void Refresh()
        {
            _rows.Children.Clear();

            foreach (long id in Ids.ToList())
                _rows.Children.Add(BuildRow(id, null));

            _ = ResolveNames();
        }

        private Grid BuildRow(long id, Dictionary<long, long>? universes)
        {
            string name = universes is null ? Strings.Fullstrap_Skybox_Games_Loading : NameOf(id, universes);

            if (name.Length == 0)
                name = Strings.Fullstrap_Skybox_Games_Unknown;

            var grid = new Grid { Margin = new Thickness(0, 4, 0, 0) };
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var texts = new StackPanel();
            var nameBlock = new TextBlock { Text = name, FontSize = 13, TextTrimming = TextTrimming.CharacterEllipsis };
            nameBlock.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorPrimaryBrush");
            var idBlock = new TextBlock { Text = id.ToString(), FontSize = 11 };
            idBlock.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorSecondaryBrush");
            texts.Children.Add(nameBlock);
            texts.Children.Add(idBlock);

            var remove = new Wpf.Ui.Controls.Button { Icon = SymbolRegular.Dismiss16, Appearance = ControlAppearance.Transparent, ToolTip = Strings.Fullstrap_Skybox_Games_Remove, VerticalAlignment = VerticalAlignment.Center };
            remove.Click += (_, _) =>
            {
                Ids.Remove(id);
                Refresh();
                Changed?.Invoke(this, EventArgs.Empty);
            };

            Grid.SetColumn(remove, 1);
            grid.Children.Add(texts);
            grid.Children.Add(remove);
            return grid;
        }

        // names of the games of the list, shown above their ID
        private async Task ResolveNames()
        {
            try
            {
                var ids = Ids.ToList();

                if (ids.Count == 0)
                    return;

                var universes = await GameInfoCache.ResolveUniverses(ids);
                await GameInfoCache.FetchDetails(universes.Values);

                _rows.Children.Clear();

                foreach (long id in Ids.ToList())
                    _rows.Children.Add(BuildRow(id, universes));
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("GameListEditor::ResolveNames", ex);
            }
        }

        // the 3 games played the longest, as buttons to add them in one click
        private async Task LoadSuggestions()
        {
            try
            {
                var data = PlayHistory.Load();
                var top = PlayStats.Totals(data, DateTime.Now, null).OrderByDescending(x => x.Value).Take(3).Select(x => x.Key).ToList();

                if (top.Count == 0)
                    return;

                await GameInfoCache.FetchDetails(top);

                _suggestions.Children.Clear();

                var label = new TextBlock { Text = Strings.Fullstrap_Skybox_Games_MostPlayed, FontSize = 12 };
                label.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorSecondaryBrush");
                _suggestions.Children.Add(label);

                foreach (long universe in top)
                {
                    long placeId = data.Sessions.Where(x => x.UniverseId == universe && x.PlaceId > 0).OrderByDescending(x => x.Left).Select(x => x.PlaceId).FirstOrDefault();

                    if (placeId == 0)
                        continue;

                    string name = GameInfoCache.Get(universe)?.Name ?? placeId.ToString();

                    var button = new Wpf.Ui.Controls.Button { Content = name, Icon = SymbolRegular.Add24, Margin = new Thickness(0, 4, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
                    button.Click += (_, _) => AddId(placeId);
                    _suggestions.Children.Add(button);
                }

                _suggestions.Margin = new Thickness(0, 0, 0, 8);
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("GameListEditor::Suggestions", ex);
            }
        }
    }
}
