using Bloxstrap.AppData;
using Bloxstrap.Fullstrap;
using Bloxstrap.Integrations;
using Bloxstrap.Models;

namespace Bloxstrap
{
    public class Watcher : IDisposable
    {
        private readonly InterProcessLock _lock = new("Watcher");

        private readonly WatcherData? _watcherData;
        
        private readonly NotifyIconWrapper? _notifyIcon;

        public readonly ActivityWatcher? ActivityWatcher;

        public readonly DiscordRichPresence? RichPresence;

        private readonly GameOverlay? _overlay;
        private GameNotice? _notice;

        public Watcher()
        {
            const string LOG_IDENT = "Watcher";

            if (!_lock.IsAcquired)
            {
                App.Logger.WriteLine(LOG_IDENT, "Watcher instance already exists");
                return;
            }

            string? watcherDataArg = App.LaunchSettings.WatcherFlag.Data;

            if (String.IsNullOrEmpty(watcherDataArg))
            {
#if DEBUG
                string path = new RobloxPlayerData().ExecutablePath;
                if (!File.Exists(path))
                    throw new ApplicationException("Roblox player is not been installed");

                using var gameClientProcess = Process.Start(path);

                _watcherData = new() { ProcessId = gameClientProcess.Id };
#else
                throw new Exception("Watcher data not specified");
#endif
            }
            else
            {
                _watcherData = JsonSerializer.Deserialize<WatcherData>(Encoding.UTF8.GetString(Convert.FromBase64String(watcherDataArg)));
            }

            if (_watcherData is null)
                throw new Exception("Watcher data is invalid");

            if (App.Settings.Prop.EnableActivityTracking)
            {
                ActivityWatcher = new(_watcherData.LogFile);

                ActivityWatcher.OnGameLeave += delegate
                {
                    if (ActivityWatcher.History.Count > 0)
                        RecordSession(ActivityWatcher.History[0], DateTime.Now);
                };

                if (App.Settings.Prop.UseDisableAppPatch)
                {
                    ActivityWatcher.OnAppClose += delegate
                    {
                        App.Logger.WriteLine(LOG_IDENT, "Received desktop app exit, closing Roblox");
                        using var process = Process.GetProcessById(_watcherData.ProcessId);
                        process.CloseMainWindow();
                    };
                }

                if (App.Settings.Prop.UseDiscordRichPresence)
                    RichPresence = new(ActivityWatcher);
            }

            _notifyIcon = new(this);

            if (ActivityWatcher is not null && App.Settings.Prop.ShowServerDetails)
            {
                try
                {
                    _notice = new GameNotice(_watcherData.ProcessId);
                }
                catch (Exception ex)
                {
                    App.Logger.WriteException(LOG_IDENT, ex);
                }
            }

            if (App.Settings.Prop.ShowPingOverlay)
            {
                try
                {
                    _overlay = new GameOverlay(
                        _watcherData.ProcessId,
                        App.Settings.Prop.ShowPingOverlay,
                        () => ActivityWatcher is { InGame: true } watcher && watcher.Data.MachineAddressValid ? watcher.Data.MachineAddress : null,
                        ActivityWatcher is not null);
                    _overlay.Show();
                }
                catch (Exception ex)
                {
                    App.Logger.WriteException(LOG_IDENT, ex);
                }
            }
        }

        // notification drawn inside the Roblox window
        public void ShowGameNotice(string title, string text, int seconds) => _notice?.Notify(title, text, seconds);

        private static void RecordSession(ActivityData activity, DateTime left)
        {
            try
            {
                var session = new PlaySession
                {
                    UniverseId = activity.UniverseId,
                    PlaceId = activity.PlaceId,
                    Joined = activity.TimeJoined,
                    Left = activity.TimeLeft ?? left
                };

                PlayHistory.Record(session, true, true);
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("Watcher::RecordSession", ex);
            }
        }

        public void KillRobloxProcess() => CloseProcess(_watcherData!.ProcessId, true);

        public void CloseProcess(int pid, bool force = false)
        {
            const string LOG_IDENT = "Watcher::CloseProcess";

            try
            {
                using var process = Process.GetProcessById(pid);

                App.Logger.WriteLine(LOG_IDENT, $"Killing process '{process.ProcessName}' (pid={pid}, force={force})");

                if (process.HasExited)
                {
                    App.Logger.WriteLine(LOG_IDENT, $"PID {pid} has already exited");
                    return;
                }

                if (force)
                    process.Kill();
                else
                    process.CloseMainWindow();
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, $"PID {pid} could not be closed");
                App.Logger.WriteException(LOG_IDENT, ex);
            }
        }

        public async Task Run()
        {
            if (!_lock.IsAcquired || _watcherData is null)
                return;

            ActivityWatcher?.Start();

            while (Utilities.GetProcessesSafe().Any(x => x.Id == _watcherData.ProcessId))
                await Task.Delay(1000);

            // closing the window mid-game does not always log a disconnect
            if (ActivityWatcher is not null && ActivityWatcher.InGame)
                RecordSession(ActivityWatcher.Data, DateTime.Now);

            if (_watcherData.AutoclosePids is not null)
            {
                foreach (int pid in _watcherData.AutoclosePids)
                    CloseProcess(pid);
            }

            if (App.LaunchSettings.TestModeFlag.Active)
                Process.Start(Paths.Process, "-settings -testmode");
        }

        public void Dispose()
        {
            App.Logger.WriteLine("Watcher::Dispose", "Disposing Watcher");

            _overlay?.Dispatcher.Invoke(_overlay.Close);
            _notifyIcon?.Dispose();
            _notice?.Dispatcher.Invoke(() => _notice.Close());
            RichPresence?.Dispose();

            GC.SuppressFinalize(this);
        }
    }
}
