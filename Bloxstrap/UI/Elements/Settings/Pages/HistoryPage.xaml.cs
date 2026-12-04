using Bloxstrap.UI.ViewModels.Settings;

namespace Bloxstrap.UI.Elements.Settings.Pages
{
    public partial class HistoryPage
    {
        public HistoryPage()
        {
            var viewModel = new HistoryViewModel();
            DataContext = viewModel;
            InitializeComponent();

            Loaded += async (_, _) => await viewModel.Load();
        }
    }
}
