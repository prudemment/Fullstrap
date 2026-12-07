using System.Collections.ObjectModel;
using System.Windows;

using Bloxstrap.Fullstrap;

namespace Bloxstrap.UI.ViewModels.Dialogs
{
    public record PlaytimeRange(string Label, TimeSpan? Span);

    public record PlaytimeColumn(string Name, string Label, double BarHeight);

    public class PlaytimeViewModel : NotifyPropertyChangedViewModel
    {
        public const double ChartHeight = 220;

        private PlaytimeRange _selectedRange;
        private PlayData _data = new();

        public PlaytimeViewModel()
        {
            Ranges = new List<PlaytimeRange>
            {
                new(Strings.Fullstrap_Playtime_Range24h, TimeSpan.FromHours(24)),
                new(Strings.Fullstrap_Playtime_Range48h, TimeSpan.FromHours(48)),
                new(Strings.Fullstrap_Playtime_Range1w, TimeSpan.FromDays(7)),
                new(Strings.Fullstrap_Playtime_Range1m, TimeSpan.FromDays(30)),
                new(Strings.Fullstrap_Playtime_Range6m, TimeSpan.FromDays(182)),
                new(Strings.Fullstrap_Playtime_Range1y, TimeSpan.FromDays(365)),
                new(Strings.Fullstrap_Playtime_RangeAll, null),
            };

            _selectedRange = Ranges[0];
        }

        public IReadOnlyList<PlaytimeRange> Ranges { get; }

        public PlaytimeRange SelectedRange
        {
            get => _selectedRange;
            set
            {
                _selectedRange = value;
                Refresh();
            }
        }

        public ObservableCollection<PlaytimeColumn> Columns { get; } = new();

        public Visibility ChartVisibility => Columns.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        public Visibility EmptyVisibility => Columns.Count > 0 ? Visibility.Collapsed : Visibility.Visible;

        public async Task Load()
        {
            try
            {
                _data = PlayHistory.Load();
                await GameInfoCache.Fetch(_data.TotalSeconds.Keys.Concat(_data.Sessions.Select(x => x.UniverseId)));
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("PlaytimeViewModel::Load", ex);
            }

            Refresh();
        }

        private void Refresh()
        {
            var totals = PlayStats.Totals(_data, DateTime.Now, _selectedRange.Span)
                .OrderByDescending(x => x.Value)
                .ToList();

            Columns.Clear();

            long max = totals.Count > 0 ? totals[0].Value : 1;

            foreach (var item in totals)
            {
                string name = GameInfoCache.Get(item.Key)?.Name is { Length: > 0 } known ? known : String.Format(Strings.Fullstrap_History_Game, item.Key);

                Columns.Add(new PlaytimeColumn(name, PlayHistory.FormatDuration(item.Value), Math.Max(4, ChartHeight * item.Value / max)));
            }

            OnPropertyChanged(nameof(ChartVisibility));
            OnPropertyChanged(nameof(EmptyVisibility));
        }
    }
}
