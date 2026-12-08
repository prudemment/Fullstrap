namespace Bloxstrap.Fullstrap
{
    public class GameInfo
    {
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public long RootPlaceId { get; set; }
        public string IconUrl { get; set; } = "";
        public long Playing { get; set; }
        public long Favorites { get; set; }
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
        private static readonly Dictionary<long, string> Icons = new();

        public static GameInfo? Get(long universeId) => Cache.TryGetValue(universeId, out var info) ? info : null;

        public static string? GetIcon(long universeId) => Icons.TryGetValue(universeId, out var url) ? url : null;

        // names and descriptions; one request per 50 games, all batches in parallel
        public static Task FetchDetails(IEnumerable<long> universeIds, bool force = false)
        {
            var missing = universeIds.Where(x => force || !Cache.ContainsKey(x)).Distinct().ToList();
            return Task.WhenAll(Batches(missing).Select(async ids =>
            {
                try
                {
                    var games = await Http.GetJson<ApiArrayResponse<GameDetailResponse>>($"https://games.roblox.com/v1/games?universeIds={ids}");

                    lock (Cache)
                    {
                        foreach (var game in games.Data)
                            Cache[game.Id] = new GameInfo { Name = game.Name, Description = game.Description ?? "", RootPlaceId = game.RootPlaceId, Playing = game.Playing, Favorites = game.FavoritedCount };
                    }
                }
                catch (Exception ex)
                {
                    App.Logger.WriteException("GameInfoCache::Games", ex);
                }
            }));
        }

        // thumbnails; independent from the details so both requests run at the same time
        public static Task FetchIcons(IEnumerable<long> universeIds)
        {
            var missing = universeIds.Where(x => !Icons.ContainsKey(x)).Distinct().ToList();
            return Task.WhenAll(Batches(missing).Select(async ids =>
            {
                try
                {
                    var icons = await Http.GetJson<ApiArrayResponse<GameIconEntry>>($"https://thumbnails.roblox.com/v1/games/icons?universeIds={ids}&returnPolicy=PlaceHolder&size=256x256&format=Png&isCircular=false");

                    lock (Icons)
                    {
                        foreach (var icon in icons.Data)
                        {
                            if (icon.ImageUrl is { Length: > 0 })
                                Icons[icon.TargetId] = icon.ImageUrl;
                        }
                    }
                }
                catch (Exception ex)
                {
                    App.Logger.WriteException("GameInfoCache::Icons", ex);
                }
            }));
        }

        private static readonly Dictionary<long, long> Universes = new();

        // converts game IDs (place IDs, as seen in the game's URL) to universe IDs
        public static async Task<Dictionary<long, long>> ResolveUniverses(IEnumerable<long> placeIds)
        {
            var list = placeIds.Distinct().ToList();

            await Task.WhenAll(list.Where(x => !Universes.ContainsKey(x)).Select(async placeId =>
            {
                try
                {
                    var response = await Http.GetJson<UniverseIdResponse>($"https://apis.roblox.com/universes/v1/places/{placeId}/universe");

                    if (response.UniverseId > 0)
                    {
                        lock (Universes)
                            Universes[placeId] = response.UniverseId;
                    }
                }
                catch (Exception ex)
                {
                    App.Logger.WriteException("GameInfoCache::Universe", ex);
                }
            }));

            return list.Where(Universes.ContainsKey).ToDictionary(x => x, x => Universes[x]);
        }

        public static Task Fetch(IEnumerable<long> universeIds)
        {
            var list = universeIds.ToList();
            return Task.WhenAll(FetchDetails(list), FetchIcons(list));
        }

        private static IEnumerable<string> Batches(List<long> ids)
        {
            for (int i = 0; i < ids.Count; i += 50)
                yield return string.Join(',', ids.Skip(i).Take(50));
        }
    }
}
