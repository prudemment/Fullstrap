using Bloxstrap.UI.ViewModels.Settings;

namespace Bloxstrap.UI.Elements.Settings.Pages
{
    public partial class HomePage
    {
        public HomePage()
        {
            var viewModel = new HomeViewModel();
            DataContext = viewModel;
            InitializeComponent();

            Loaded += async (_, _) => await viewModel.Load();
        }
    }
}
