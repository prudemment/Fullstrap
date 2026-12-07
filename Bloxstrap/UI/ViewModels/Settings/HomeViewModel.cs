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
        private readonly Action<long> _play;
        private string _iconUrl;

        public RecentGameCard(long universeId, string name, string description, string iconUrl, long placeId, Action<long> play)
        {
            UniverseId = universeId;
            Name = name;
            Description = description;
            _iconUrl = iconUrl;
            _placeId = placeId;
            _play = play;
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

        public ICommand PlayCommand { get; }

        private void Play()
        {
            if (_placeId > 0)
                _play(_placeId);
        }
    }

    public class HomeViewModel : NotifyPropertyChangedViewModel
    {
        public static readonly TimeSpan RecentWindow = TimeSpan.FromHours(48);

        public ObservableCollection<RecentGameCard> Recommended { get; } = new();

        public ObservableCollection<RecentGameCard> Games { get; } = new();

        public Visibility RecommendedVisibility => Recommended.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        public Visibility GamesVisibility => Games.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        public Visibility EmptyVisibility => Games.Count > 0 ? Visibility.Collapsed : Visibility.Visible;

        public Action<long>? PlayRequested { get; set; }

        public ICommand OpenPlaytimeCommand => new RelayCommand(() => new PlaytimeWindow().ShowDialog());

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
                    Recommended.Add(CreateCard(game.Value, game.Key));

                foreach (var game in recent)
                    Games.Add(CreateCard(game.UniverseId, game.PlaceId));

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

        private RecentGameCard CreateCard(long universeId, long placeId)
        {
            var info = GameInfoCache.Get(universeId);

            return new RecentGameCard(
                universeId,
                info?.Name is { Length: > 0 } name ? name : String.Format(Strings.Fullstrap_History_Game, universeId),
                info?.Description ?? "",
                GameInfoCache.GetIcon(universeId) ?? "",
                placeId > 0 ? placeId : info?.RootPlaceId ?? 0,
                id => PlayRequested?.Invoke(id));
        }
    }
}
