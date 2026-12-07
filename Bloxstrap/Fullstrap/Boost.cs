using Microsoft.Win32;

namespace Bloxstrap.Fullstrap
{
    public static class Boost
    {
        private const string GpuKey = @"Software\Microsoft\DirectX\UserGpuPreferences";
        private const string HighPerformance = "GpuPreference=2;";

        public static void ReleaseGpuPreference()
        {
            const string LOG_IDENT = "Boost::ReleaseGpuPreference";

            var applied = App.Settings.Prop.GpuPreferenceApplied;

            if (applied.Count == 0)
                return;

            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(GpuKey);

                foreach (string path in applied)
                {
                    if (key.GetValue(path) as string == HighPerformance)
                        key.DeleteValue(path, false);
                }

                applied.Clear();
                App.Settings.Save();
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
                App.Logger.WriteException(LOG_IDENT, ex);
            }
        }
    }
}
