namespace Bloxstrap.Fullstrap
{
    public static class FpsUnlock
    {
        public const int Unlimited = 9999;

        public static bool Sync(string path, bool unlock, ref string? previous)
        {
            if (!File.Exists(path))
                return false;

            string unlimited = Unlimited.ToString(CultureInfo.InvariantCulture);
            string? current = RobloxGameSettings.Read(path, "FramerateCap");

            if (unlock)
            {
                if (current == unlimited)
                    return false;

                previous = current ?? "-1";
                RobloxGameSettings.WriteFramerateCap(path, Unlimited);
                return true;
            }

            if (previous is null)
                return false;

            if (current == unlimited)
                RobloxGameSettings.WriteFramerateCap(path, int.TryParse(previous, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : -1);

            previous = null;
            return true;
        }

        public static void Apply()
        {
            try
            {
                string? previous = App.Settings.Prop.PreviousFramerateCap;

                if (Sync(RobloxGameSettings.FilePath, App.Settings.Prop.UnlockFps, ref previous))
                {
                    App.Settings.Prop.PreviousFramerateCap = previous;
                    App.Settings.Save();
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("FpsUnlock::Apply", ex);
            }
        }
    }
}
