using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using Bloxstrap.Fullstrap;
using Bloxstrap.UI.ViewModels.Settings;

namespace Bloxstrap.UI.ViewModels.Dialogs
{
    public record PlaytimeRange(string Id, string Label, TimeSpan? Span);

    public record PlaytimeColumn(string Name, string Label, string Percent, double BarHeight, RecentGameCard Card);

    public class PlaytimeViewModel : NotifyPropertyChangedViewModel
    {
        public const double ChartHeight = 240;
        public const double SlotWidth = 92;
        private const double MinBarHeight = 22;

        private PlaytimeRange? _selectedRange;
        private PlayData _data = new();
        private List<PlaytimeColumn> _all = new();
        private int _capacity = 6;
        private int _page;
        private string _totalText = "";

        public PlaytimeViewModel()
        {
            Ranges = new List<PlaytimeRange>
            {
                new("24h", Strings.Fullstrap_Playtime_Range24h, TimeSpan.FromHours(24)),
                new("48h", Strings.Fullstrap_Playtime_Range48h, TimeSpan.FromHours(48)),
                new("1w", Strings.Fullstrap_Playtime_Range1w, TimeSpan.FromDays(7)),
                new("1m", Strings.Fullstrap_Playtime_Range1m, TimeSpan.FromDays(30)),
                new("6m", Strings.Fullstrap_Playtime_Range6m, TimeSpan.FromDays(182)),
                new("1y", Strings.Fullstrap_Playtime_Range1y, TimeSpan.FromDays(365)),
                new("all", Strings.Fullstrap_Playtime_RangeAll, null),
            };

            PreviousPageCommand = new RelayCommand(() => GoToPage(_page - 1));
            NextPageCommand = new RelayCommand(() => GoToPage(_page + 1));
        }

        public IReadOnlyList<PlaytimeRange> Ranges { get; }

        // range of the chart, only for what is on screen
        public PlaytimeRange? SelectedRange
        {
            get => _selectedRange;
            set
            {
                _selectedRange = value;
                OnPropertyChanged(nameof(SelectedRange));
                Refresh();
            }
        }

        // range shown when Playtime is opened, saved with the settings
        public PlaytimeRange DefaultRange
        {
            get => Ranges.Single(x => x.Id == App.Settings.Prop.PlaytimeDefaultRange);
            set
            {
                App.Settings.Prop.PlaytimeDefaultRange = value.Id;
                OnPropertyChanged(nameof(DefaultRange));
            }
        }

        public bool ShowPercentages
        {
            get => App.Settings.Prop.PlaytimeShowPercentages;
            set
            {
                App.Settings.Prop.PlaytimeShowPercentages = value;
                OnPropertyChanged(nameof(ShowPercentages));
                OnPropertyChanged(nameof(PercentVisibility));
            }
        }

        public Visibility PercentVisibility => ShowPercentages ? Visibility.Visible : Visibility.Collapsed;

        public string TotalText
        {
            get => _totalText;
            private set
            {
                _totalText = value;
                OnPropertyChanged(nameof(TotalText));
            }
        }

        // the columns of the page on screen
        public ObservableCollection<PlaytimeColumn> Columns { get; } = new();

        public ICommand PreviousPageCommand { get; }

        public ICommand NextPageCommand { get; }

        public Visibility PreviousVisibility => _page > 0 ? Visibility.Visible : Visibility.Collapsed;

        public Visibility NextVisibility => (_page + 1) * _capacity < _all.Count ? Visibility.Visible : Visibility.Collapsed;

        public Visibility ChartVisibility => _all.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        public Visibility EmptyVisibility => _all.Count > 0 ? Visibility.Collapsed : Visibility.Visible;

        public async Task Load()
        {
            try
            {
                _data = PlayHistory.Load();
                await GameInfoCache.Fetch(_data.TotalSeconds.Keys.Concat(_data.Sessions.Select(x => x.UniverseId)));

                SelectedRange = DefaultRange;
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("PlaytimeViewModel::Load", ex);
            }
        }

        // number of columns that fit completely in the chart
        public void SetCapacity(int capacity)
        {
            capacity = Math.Max(1, capacity);

            if (capacity == _capacity)
                return;

            _capacity = capacity;
            _page = Math.Min(_page, LastPage);
            ShowPage();
        }

        public static string FormatCompact(long seconds)
        {
            var span = TimeSpan.FromSeconds(seconds);

            if (span.TotalHours >= 1)
                return $"{(int)span.TotalHours}h{span.Minutes:00}";

            if (span.TotalMinutes >= 1)
                return $"{span.Minutes}min";

            return $"{span.Seconds}s";
        }

        private int LastPage => Math.Max(0, (_all.Count - 1) / _capacity);

        private void GoToPage(int page)
        {
            _page = Math.Clamp(page, 0, LastPage);
            ShowPage();
        }

        private void Refresh()
        {
            if (_selectedRange is null)
                return;

            var totals = PlayStats.Totals(_data, DateTime.Now, _selectedRange.Span)
                .OrderByDescending(x => x.Value)
                .ToList();

            long sum = totals.Sum(x => x.Value);
            long max = totals.Count > 0 ? totals[0].Value : 1;

            _all = totals.Select(item =>
            {
                string name = GameInfoCache.Get(item.Key)?.Name is { Length: > 0 } known ? known : String.Format(Strings.Fullstrap_History_Game, item.Key);
                double share = sum > 0 ? 100.0 * item.Value / sum : 0;
                string percent = share < 1 ? "<1%" : $"{Math.Round(share):0}%";

                var info = GameInfoCache.Get(item.Key);

                // same card as the home page, only used for the floating hover
                var card = new RecentGameCard(item.Key, name, info?.Description ?? "", GameInfoCache.GetIcon(item.Key) ?? "", 0, "", (_, _) => { });

                if (info is not null)
                {
                    card.PlayingText = $"{Strings.Fullstrap_Home_Playing}: {info.Playing:N0}";
                    card.FavoritesText = $"{Strings.Fullstrap_Home_Favorites}: {info.Favorites:N0}";
                }

                return new PlaytimeColumn(name, FormatCompact(item.Value), percent, Math.Max(MinBarHeight, ChartHeight * item.Value / max), card);
            }).ToList();

            TotalText = $"{Strings.Fullstrap_Playtime_Total} : {FormatCompact(sum)}";

            _page = 0;
            ShowPage();
        }

        private void ShowPage()
        {
            Columns.Clear();

            foreach (var column in _all.Skip(_page * _capacity).Take(_capacity))
                Columns.Add(column);

            OnPropertyChanged(nameof(PreviousVisibility));
            OnPropertyChanged(nameof(NextVisibility));
            OnPropertyChanged(nameof(ChartVisibility));
            OnPropertyChanged(nameof(EmptyVisibility));
        }
    }
}
