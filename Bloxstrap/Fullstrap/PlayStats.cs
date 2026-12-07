namespace Bloxstrap.Fullstrap
{
    public record RecentGame(long UniverseId, long PlaceId, DateTime LastPlayed);

    public static class PlayStats
    {
        public static List<RecentGame> Recent(PlayData data, DateTime now, TimeSpan window)
        {
            var since = now - window;

            return data.Sessions
                .Where(x => x.Left >= since && x.UniverseId > 0)
                .GroupBy(x => x.UniverseId)
                .Select(g => g.OrderByDescending(x => x.Left).First())
                .OrderByDescending(x => x.Left)
                .Select(x => new RecentGame(x.UniverseId, x.PlaceId, x.Left))
                .ToList();
        }

        public static Dictionary<long, long> Totals(PlayData data, DateTime now, TimeSpan? range)
        {
            if (range is null)
                return data.TotalSeconds.Where(x => x.Value > 0).ToDictionary(x => x.Key, x => x.Value);

            var since = now - range.Value;
            var totals = new Dictionary<long, long>();

            foreach (var session in data.Sessions)
            {
                var start = session.Joined > since ? session.Joined : since;

                if (session.Left <= start)
                    continue;

                long seconds = (long)(session.Left - start).TotalSeconds;

                if (seconds <= 0)
                    continue;

                totals.TryGetValue(session.UniverseId, out long current);
                totals[session.UniverseId] = current + seconds;
            }

            return totals;
        }
    }
}
