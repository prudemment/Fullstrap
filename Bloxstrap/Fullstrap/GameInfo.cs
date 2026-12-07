namespace Bloxstrap.Fullstrap
{
    public class GameInfo
    {
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public long RootPlaceId { get; set; }
        public string IconUrl { get; set; } = "";
    }

    public class GameIconEntry
    {
        [JsonPropertyName("targetId")]
        public long TargetId { get; set; }

        [JsonPropertyName("imageUrl")]
        public string? ImageUrl { get; set; }
    }

    public static class GameInfoCache
    {
        private static readonly Dictionary<long, GameInfo> Cache = new();

        public static GameInfo? Get(long universeId) => Cache.TryGetValue(universeId, out var info) ? info : null;

        public static async Task Fetch(IEnumerable<long> universeIds)
        {
            var missing = universeIds.Where(x => !Cache.ContainsKey(x)).Distinct().ToList();

            for (int i = 0; i < missing.Count; i += 50)
            {
                var batch = missing.Skip(i).Take(50).ToList();
                string ids = string.Join(',', batch);

                try
                {
                    var games = await Http.GetJson<ApiArrayResponse<GameDetailResponse>>($"https://games.roblox.com/v1/games?universeIds={ids}");

                    foreach (var game in games.Data)
                        Cache[game.Id] = new GameInfo { Name = game.Name, Description = game.Description ?? "", RootPlaceId = game.RootPlaceId };
                }
                catch (Exception ex)
                {
                    App.Logger.WriteException("GameInfoCache::Games", ex);
                    continue;
                }

                try
                {
                    var icons = await Http.GetJson<ApiArrayResponse<GameIconEntry>>($"https://thumbnails.roblox.com/v1/games/icons?universeIds={ids}&returnPolicy=PlaceHolder&size=256x256&format=Png&isCircular=false");

                    foreach (var icon in icons.Data)
                    {
                        if (Cache.TryGetValue(icon.TargetId, out var info) && icon.ImageUrl is not null)
                            info.IconUrl = icon.ImageUrl;
                    }
                }
                catch (Exception ex)
                {
                    App.Logger.WriteException("GameInfoCache::Icons", ex);
                }
            }
        }
    }
}
