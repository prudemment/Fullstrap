using System.Windows;
using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using Bloxstrap.Fullstrap;

namespace Bloxstrap.UI.ViewModels.Settings
{
    public record HistoryRow(string Title, string Detail);

    public class HistoryViewModel : NotifyPropertyChangedViewModel
    {
        private readonly Dictionary<long, string> _names = new();

        public bool KeepHistory
        {
            get => App.Settings.Prop.KeepGameHistory && App.Settings.Prop.EnableActivityTracking;
            set
            {
                App.Settings.Prop.KeepGameHistory = value;
                EnableTracking(value);
            }
        }

        public bool KeepPlaytime
        {
            get => App.Settings.Prop.KeepPlaytime && App.Settings.Prop.EnableActivityTracking;
            set
            {
                App.Settings.Prop.KeepPlaytime = value;
                EnableTracking(value);
            }
        }

        private static void EnableTracking(bool value)
        {
            if (value)
                App.Settings.Prop.EnableActivityTracking = true;
        }

        public List<HistoryRow> Playtime { get; private set; } = new();

        public List<HistoryRow> Sessions { get; private set; } = new();

        public ICommand RefreshCommand => new AsyncRelayCommand(Load);

        public ICommand ClearCommand => new AsyncRelayCommand(Clear);

        public async Task Load()
        {
            try
            {
                var data = PlayHistory.Load();

                Show(data);
                await FetchNames(data.TotalSeconds.Keys.Concat(data.Sessions.Select(x => x.UniverseId)).Distinct().ToList());
                Show(data);
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("HistoryViewModel::Load", ex);
            }
        }

        private async Task Clear()
        {
            var result = Frontend.ShowMessageBox(Strings.Fullstrap_History_ConfirmClear, MessageBoxImage.Question, MessageBoxButton.YesNo);

            if (result != MessageBoxResult.Yes)
                return;

            PlayHistory.Clear();
            await Load();
        }

        private string Name(long id) => _names.TryGetValue(id, out string? name) ? name : String.Format(Strings.Fullstrap_History_Game, id);

        private void Show(PlayData data)
        {
            Playtime = data.TotalSeconds
                .OrderByDescending(x => x.Value)
                .Select(x => new HistoryRow(Name(x.Key), PlayHistory.FormatDuration(x.Value)))
                .ToList();

            Sessions = data.Sessions
                .Select(x => new HistoryRow(Name(x.UniverseId), $"{x.Joined:g}  •  {PlayHistory.FormatDuration((long)(x.Left - x.Joined).TotalSeconds)}"))
                .ToList();

            OnPropertyChanged(nameof(Playtime));
            OnPropertyChanged(nameof(Sessions));
        }

        private async Task FetchNames(List<long> ids)
        {
            var missing = ids.Where(x => !_names.ContainsKey(x)).ToList();

            for (int i = 0; i < missing.Count; i += 50)
            {
                string batch = string.Join(',', missing.Skip(i).Take(50));
                var response = await Http.GetJson<ApiArrayResponse<GameDetailResponse>>($"https://games.roblox.com/v1/games?universeIds={batch}");

                foreach (var game in response.Data)
                    _names[game.Id] = game.Name;
            }
        }
    }
}
