using Bloxstrap.UI.ViewModels.Settings;

namespace Bloxstrap.UI.Elements.Settings.Pages
{
    /// <summary>
    /// Interaction logic for ModsPage.xaml
    /// </summary>
    public partial class ModsPage
    {
        public ModsPage()
        {
            DataContext = new ModsViewModel();
            InitializeComponent();
        }

        private void OpenSkyboxes_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            if (System.Windows.Window.GetWindow(this) is MainWindow window)
                window.Navigate(typeof(SkyboxPage));
        }
    }
}
