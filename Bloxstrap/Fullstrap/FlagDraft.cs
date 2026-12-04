namespace Bloxstrap.Fullstrap
{
    public static class FlagDraft
    {
        public static string? Text { get; set; }

        public static bool Pending => Text is not null;

        public static bool TryCommit(out string error)
        {
            error = "";

            if (Text is null)
                return true;

            if (!FlagJson.TryParse(Text, out var flags, out error))
                return false;

            foreach (string key in App.FastFlags.Prop.Keys.Where(x => !flags.ContainsKey(x)).ToList())
                App.FastFlags.SetValue(key, null);

            foreach (var pair in flags)
            {
                if (App.FastFlags.GetValue(pair.Key) != pair.Value)
                    App.FastFlags.SetValue(pair.Key, pair.Value);
            }

            Text = null;
            return true;
        }

        public static string Current() =>
            Text ?? JsonSerializer.Serialize(
                App.FastFlags.Prop.OrderBy(x => x.Key).ToDictionary(x => x.Key, x => x.Value.ToString()),
                new JsonSerializerOptions { WriteIndented = true });
    }
}
