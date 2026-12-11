using Bloxstrap.UI.ViewModels.Settings;

namespace Bloxstrap.UI.Elements.Settings.Pages
{
    public partial class HubPage
    {
        public HubPage()
        {
            DataContext = new HubViewModel();
            InitializeComponent();
        }

        private void QuestsLink_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            (System.Windows.Window.GetWindow(this) as Bloxstrap.UI.Elements.Settings.MainWindow)?.Navigate(typeof(QuestsPage));
        }

        private void DiscordLink_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            Utilities.ShellExecute(StaticContent.DiscordURL);
        }
    }
}
