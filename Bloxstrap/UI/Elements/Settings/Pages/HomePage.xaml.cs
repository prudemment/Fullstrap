using Bloxstrap.UI.ViewModels.Settings;

namespace Bloxstrap.UI.Elements.Settings.Pages
{
    public partial class HomePage
    {
        public HomePage()
        {
            var viewModel = new HomeViewModel();
            viewModel.PlayRequested = async placeId =>
            {
                if (System.Windows.Window.GetWindow(this)?.DataContext is MainWindowViewModel main)
                    await main.LaunchGame(placeId);
            };

            DataContext = viewModel;
            InitializeComponent();

            Loaded += async (_, _) => await viewModel.Load();
        }
    }
}
