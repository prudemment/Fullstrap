using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using Bloxstrap.Fullstrap;
using Bloxstrap.UI.Elements.Dialogs;

namespace Bloxstrap.UI.ViewModels.Settings
{
    public class RecentGameCard : NotifyPropertyChangedViewModel
    {
        private readonly long _placeId;
        private readonly Action<long, string> _play;
        private string _playingText = "";
        private string _favoritesText = "";
        private string _iconUrl;

        public RecentGameCard(long universeId, string name, string description, string iconUrl, long placeId, string lastPlayedText, Action<long, string> play)
        {
            UniverseId = universeId;
            Name = name;
            Description = description;
            _iconUrl = iconUrl;
            _placeId = placeId;
            _play = play;
            LastPlayedText = lastPlayedText;
            PlayCommand = new RelayCommand(Play);
        }

        public long UniverseId { get; }

        public string Name { get; }

        public string Description { get; }

        // filled in later when the thumbnail arrives
        public string IconUrl
        {
            get => _iconUrl;
            set
            {
                _iconUrl = value;
                OnPropertyChanged(nameof(IconUrl));
            }
        }

        // "5 min ago", only for recently played games
        public string LastPlayedText { get; }

        public Visibility LastPlayedVisibility => LastPlayedText.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

        // shown in the floating card
        public string PlayingText
        {
            get => _playingText;
            set
            {
                _playingText = value;
                OnPropertyChanged(nameof(PlayingText));
            }
        }

        public string FavoritesText
        {
            get => _favoritesText;
            set
            {
                _favoritesText = value;
                OnPropertyChanged(nameof(FavoritesText));
            }
        }

        public ICommand PlayCommand { get; }

        private void Play()
        {
            if (_placeId > 0)
                _play(_placeId, Name);
        }
    }

    public class HomeViewModel : NotifyPropertyChangedViewModel
    {
        public static readonly TimeSpan RecentWindow = TimeSpan.FromHours(48);

        public ObservableCollection<RecentGameCard> Recommended { get; } = new();

        public ObservableCollection<RecentGameCard> Games { get; } = new();

        private enum View { Home, AllRecommended, AllRecent, Playtime }

        private View _view = View.Home;

        public Bloxstrap.UI.ViewModels.Dialogs.PlaytimeViewModel Playtime { get; } = new();

        public Visibility HomeVisibility => _view == View.Home ? Visibility.Visible : Visibility.Collapsed;

        public Visibility AllRecommendedVisibility => _view == View.AllRecommended ? Visibility.Visible : Visibility.Collapsed;

        public Visibility AllRecentVisibility => _view == View.AllRecent ? Visibility.Visible : Visibility.Collapsed;

        public Visibility PlaytimeVisibility => _view == View.Playtime ? Visibility.Visible : Visibility.Collapsed;

        public ICommand OpenRecommendedCommand => new RelayCommand(() => ShowView(View.AllRecommended));

        public ICommand OpenRecentCommand => new RelayCommand(() => ShowView(View.AllRecent));

        public ICommand BackCommand => new RelayCommand(() => ShowView(View.Home));

        // lets the top bar know when a sub page is open, to show its back button
        public event EventHandler? ViewChanged;

        public bool CanGoBack => _view != View.Home;

        public void GoBack() => ShowView(View.Home);

        private void ShowView(View view)
        {
            _view = view;
            OnPropertyChanged(nameof(HomeVisibility));
            OnPropertyChanged(nameof(AllRecommendedVisibility));
            OnPropertyChanged(nameof(AllRecentVisibility));
            OnPropertyChanged(nameof(PlaytimeVisibility));
            ViewChanged?.Invoke(this, EventArgs.Empty);
        }

        private async void OpenPlaytime()
        {
            ShowView(View.Playtime);
            await Playtime.Load();
        }

        public Visibility RecommendedVisibility => Recommended.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        public Visibility GamesVisibility => Games.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        public Visibility EmptyVisibility => Games.Count > 0 ? Visibility.Collapsed : Visibility.Visible;

        public Action<long, string>? PlayRequested { get; set; }

        public ICommand OpenPlaytimeCommand => new RelayCommand(OpenPlaytime);

        public async Task Load()
        {
            try
            {
                var recent = PlayStats.Recent(PlayHistory.Load(), DateTime.Now, RecentWindow);
                var recommended = await GameInfoCache.ResolveUniverses(RecommendedGames.Load());
                var ids = recent.Select(x => x.UniverseId).Concat(recommended.Values).Distinct().ToList();

                // names and thumbnails are requested at the same time; cards appear as soon as the names are here
                var icons = GameInfoCache.FetchIcons(ids);
                await GameInfoCache.FetchDetails(ids);

                Recommended.Clear();
                Games.Clear();

                foreach (var game in recommended)
                    Recommended.Add(CreateCard(game.Value, game.Key, null));

                foreach (var game in recent)
                    Games.Add(CreateCard(game.UniverseId, game.PlaceId, game.LastPlayed));

                OnPropertyChanged(nameof(RecommendedVisibility));
                OnPropertyChanged(nameof(GamesVisibility));
                OnPropertyChanged(nameof(EmptyVisibility));

                await icons;

                foreach (var card in Recommended.Concat(Games))
                {
                    if (GameInfoCache.GetIcon(card.UniverseId) is { } url)
                        card.IconUrl = url;
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("HomeViewModel::Load", ex);
            }
        }

        public static string FormatAgo(TimeSpan elapsed)
        {
            if (elapsed.TotalMinutes < 1)
                return Strings.Fullstrap_Home_AgoJustNow;

            if (elapsed.TotalHours < 1)
                return String.Format(Strings.Fullstrap_Home_AgoMinutes, (int)elapsed.TotalMinutes);

            if (elapsed.TotalDays < 1)
                return String.Format(Strings.Fullstrap_Home_AgoHours, (int)elapsed.TotalHours);

            return String.Format(Strings.Fullstrap_Home_AgoDays, (int)elapsed.TotalDays);
        }

        // refreshes the player and favorite counts of a game, for the floating card
        public static async Task RefreshCounts(RecentGameCard card)
        {
            await GameInfoCache.FetchDetails(new[] { card.UniverseId }, true);

            if (GameInfoCache.Get(card.UniverseId) is { } info)
            {
                card.PlayingText = $"{Strings.Fullstrap_Home_Playing}: {info.Playing:N0}";
                card.FavoritesText = $"{Strings.Fullstrap_Home_Favorites}: {info.Favorites:N0}";
            }
        }

        private RecentGameCard CreateCard(long universeId, long placeId, DateTime? lastPlayed)
        {
            var info = GameInfoCache.Get(universeId);

            var card = new RecentGameCard(
                universeId,
                info?.Name is { Length: > 0 } name ? name : String.Format(Strings.Fullstrap_History_Game, universeId),
                info?.Description ?? "",
                GameInfoCache.GetIcon(universeId) ?? "",
                placeId > 0 ? placeId : info?.RootPlaceId ?? 0,
                lastPlayed is { } played ? FormatAgo(DateTime.Now - played) : "",
                (id, gameName) => PlayRequested?.Invoke(id, gameName));

            if (info is not null)
            {
                card.PlayingText = $"{Strings.Fullstrap_Home_Playing}: {info.Playing:N0}";
                card.FavoritesText = $"{Strings.Fullstrap_Home_Favorites}: {info.Favorites:N0}";
            }

            return card;
        }
    }
}
