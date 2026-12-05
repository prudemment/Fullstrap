namespace Bloxstrap.Models.Persistable
{
    public class State
    {
        public bool PromptWebView2Install { get; set; } = true;

        public bool ForceReinstall { get; set; } = false;

        public List<string> StarredBootstrappers { get; set; } = new();

        public WindowState SettingsWindow { get; set; } = new();
    }
}
