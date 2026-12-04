using Microsoft.Win32;

namespace Bloxstrap.Fullstrap
{
    /// <summary>
    /// Standard Windows settings only. Nothing here reads or writes the memory of the Roblox process.
    /// </summary>
    public static class Boost
    {
        private const string GpuKey = @"Software\Microsoft\DirectX\UserGpuPreferences";
        private const string HighPerformance = "GpuPreference=2;";

        public static void ApplyGpuPreference(string executablePath)
        {
            const string LOG_IDENT = "Boost::ApplyGpuPreference";

            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(GpuKey);
                var applied = App.Settings.Prop.GpuPreferenceApplied;

                if (App.Settings.Prop.BoostHighPerformanceGpu)
                {
                    // never overwrite a choice the user made in Windows
                    if (key.GetValue(executablePath) is null)
                    {
                        key.SetValue(executablePath, HighPerformance);
                        applied.Add(executablePath);
                        App.Settings.Save();
                    }
                }
                else if (applied.Count > 0)
                {
                    foreach (string path in applied)
                    {
                        if (key.GetValue(path) as string == HighPerformance)
                            key.DeleteValue(path, false);
                    }

                    applied.Clear();
                    App.Settings.Save();
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteException(LOG_IDENT, ex);
            }
        }

        public static void ApplyPriority(int processId)
        {
            const string LOG_IDENT = "Boost::ApplyPriority";

            if (!App.Settings.Prop.BoostHighPriority)
                return;

            try
            {
                using var process = Process.GetProcessById(processId);
                process.PriorityClass = ProcessPriorityClass.AboveNormal;
            }
            catch (Exception ex)
            {
                // Roblox or Windows may refuse, the game still runs normally
                App.Logger.WriteException(LOG_IDENT, ex);
            }
        }
    }
}
