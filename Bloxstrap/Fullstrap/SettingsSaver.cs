using System.Windows;

using Bloxstrap.Models.SettingTasks;

namespace Bloxstrap.Fullstrap
{
    // saving of the settings window, shared by the Save button, the close prompt, the play buttons and the updater
    public static class SettingsSaver
    {
        public static bool HasUnsavedChanges =>
            App.Settings.HasUnsavedChanges || App.FastFlags.Changed || FlagDraft.Pending || App.PendingSettingTasks.Any();

        public static bool Save(out Task downloads)
        {
            const string LOG_IDENT = "SettingsSaver::Save";

            downloads = Task.CompletedTask;

            if (!FlagDraft.TryCommit(out string error))
            {
                Frontend.ShowMessageBox(error, MessageBoxImage.Error);
                return false;
            }

            App.Settings.Save();
            App.State.Save();
            App.FastFlags.Save();

            foreach (var pair in App.PendingSettingTasks)
            {
                var task = pair.Value;

                if (task.Changed)
                {
                    App.Logger.WriteLine(LOG_IDENT, $"Executing pending task '{task}'");
                    task.Execute();

                    if (task is EmojiModPresetTask emoji)
                        downloads = emoji.Download;
                }
            }

            App.PendingSettingTasks.Clear();

            return true;
        }

        /// <summary>
        /// If there are unsaved changes, asks to save them first.
        /// Yes = saved, No = nothing to save or the changes are dropped, Cancel = the action must be abandoned.
        /// </summary>
        public static async Task<MessageBoxResult> AskToSave(string message)
        {
            if (!HasUnsavedChanges)
                return MessageBoxResult.No;

            var result = Frontend.ShowMessageBox(message, MessageBoxImage.Warning, MessageBoxButton.YesNoCancel);

            if (result == MessageBoxResult.Yes)
            {
                if (!Save(out var downloads))
                    return MessageBoxResult.Cancel;

                await downloads;
                return MessageBoxResult.Yes;
            }

            return result == MessageBoxResult.No ? MessageBoxResult.No : MessageBoxResult.Cancel;
        }
    }
}
