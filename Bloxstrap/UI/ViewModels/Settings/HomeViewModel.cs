using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using Bloxstrap.Fullstrap;
using Bloxstrap.UI.Elements.Dialogs;

namespace Bloxstrap.UI.ViewModels.Settings
{
    public class RecentGameCard
    {
        private readonly long _placeId;
        private readonly Action<long> _play;

        public RecentGameCard(string name, string description, string iconUrl, long placeId, Action<long> play)
        {
            Name = name;
            Description = description;
            IconUrl = iconUrl;
            _placeId = placeId;
            _play = play;
            PlayCommand = new RelayCommand(Play);
        }

        public string Name { get; }

        public string Description { get; }

        public string IconUrl { get; }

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

        public ObservableCollection<RecentGameCard> Games { get; } = new();

        public Visibility GamesVisibility => Games.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        public Visibility EmptyVisibility => Games.Count > 0 ? Visibility.Collapsed : Visibility.Visible;

        public Action<long>? PlayRequested { get; set; }

        public ICommand OpenPlaytimeCommand => new RelayCommand(() => new PlaytimeWindow().ShowDialog());

        public async Task Load()
        {
            try
            {
                var recent = PlayStats.Recent(PlayHistory.Load(), DateTime.Now, RecentWindow);

                await GameInfoCache.Fetch(recent.Select(x => x.UniverseId));

                Games.Clear();

                foreach (var game in recent)
                {
                    var info = GameInfoCache.Get(game.UniverseId);

                    Games.Add(new RecentGameCard(
                        info?.Name is { Length: > 0 } name ? name : String.Format(Strings.Fullstrap_History_Game, game.UniverseId),
                        info?.Description ?? "",
                        info?.IconUrl ?? "",
                        game.PlaceId > 0 ? game.PlaceId : info?.RootPlaceId ?? 0,
                        placeId => PlayRequested?.Invoke(placeId)));
                }

                OnPropertyChanged(nameof(GamesVisibility));
                OnPropertyChanged(nameof(EmptyVisibility));
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("HomeViewModel::Load", ex);
            }
        }
    }
}
