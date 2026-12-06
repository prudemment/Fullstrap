namespace Bloxstrap.Fullstrap
{
    public static class FullReset
    {
        private static readonly string[] ModFiles =
        {
            CursorMod.Arrow,
            CursorMod.ArrowFar,
            CursorMod.TextBeam,
            CursorMod.ShiftLock,
            @"content\fonts\CustomFont.ttf",
            @"content\fonts\TwemojiMozilla.ttf",
            @"ExtraContent\places\Mobile.rbxl",
            @"content\sounds\action_footsteps_plastic.mp3",
            @"content\sounds\action_jump.mp3",
            @"content\sounds\action_get_up.mp3",
            @"content\sounds\action_falling.mp3",
            @"content\sounds\action_jump_land.mp3",
            @"content\sounds\action_swim.mp3",
            @"content\sounds\impact_water.mp3",
        };

        public static void Run()
        {
            App.Settings.Prop.PotatoMode = false;
            PotatoPreset.Apply();

            App.Settings.Prop.UnlockFps = false;
            FpsUnlock.Apply();

            App.Settings.Prop.BoostHighPerformanceGpu = false;
            Boost.ApplyGpuPreference("");

            foreach (string file in ModFiles)
                CursorMod.Remove(file);

            App.FastFlags.Prop = new();
            App.FastFlags.Save();

            App.Settings.Prop = new();
            App.Settings.Save();
        }
    }
}
