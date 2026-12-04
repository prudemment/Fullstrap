namespace Bloxstrap.Fullstrap
{
    public class PlaySession
    {
        public long UniverseId { get; set; }
        public long PlaceId { get; set; }
        public DateTime Joined { get; set; }
        public DateTime Left { get; set; }
    }

    public class PlayData
    {
        public List<PlaySession> Sessions { get; set; } = new();

        /// <summary>Seconds played, keyed by universe id</summary>
        public Dictionary<long, long> TotalSeconds { get; set; } = new();
    }

    public static class PlayHistory
    {
        public const int MaxSessions = 200;

        private static readonly object Sync = new();

        public static string FilePath => Path.Combine(Paths.Base, "PlayHistory.json");

        public static PlayData Load() => LoadFrom(FilePath);

        public static PlayData LoadFrom(string path)
        {
            if (!File.Exists(path))
                return new PlayData();

            try
            {
                return JsonSerializer.Deserialize<PlayData>(File.ReadAllText(path)) ?? new PlayData();
            }
            catch (JsonException ex)
            {
                // keep a copy of the unreadable file instead of silently overwriting it
                App.Logger.WriteException("PlayHistory::Load", ex);
                File.Copy(path, path + ".bak", true);
                return new PlayData();
            }
        }

        public static void Record(PlaySession session, bool keepHistory, bool keepPlaytime)
        {
            lock (Sync)
                RecordTo(FilePath, session, keepHistory, keepPlaytime);
        }

        public static void RecordTo(string path, PlaySession session, bool keepHistory, bool keepPlaytime)
        {
            if (!keepHistory && !keepPlaytime)
                return;

            if (session.UniverseId <= 0 || session.Joined == default || session.Left <= session.Joined)
                return;

            var data = LoadFrom(path);

            if (keepHistory)
            {
                data.Sessions.Insert(0, session);

                if (data.Sessions.Count > MaxSessions)
                    data.Sessions.RemoveRange(MaxSessions, data.Sessions.Count - MaxSessions);
            }

            if (keepPlaytime)
            {
                data.TotalSeconds.TryGetValue(session.UniverseId, out long total);
                data.TotalSeconds[session.UniverseId] = total + (long)(session.Left - session.Joined).TotalSeconds;
            }

            Write(path, data);
        }

        public static void Clear()
        {
            lock (Sync)
                Write(FilePath, new PlayData());
        }

        private static void Write(string path, PlayData data)
        {
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, path, true);
        }

        public static string FormatDuration(long seconds)
        {
            var span = TimeSpan.FromSeconds(seconds);

            if (span.TotalHours >= 1)
                return $"{(int)span.TotalHours} h {span.Minutes:00} min";

            if (span.TotalMinutes >= 1)
                return $"{span.Minutes} min";

            return $"{span.Seconds} s";
        }
    }
}
