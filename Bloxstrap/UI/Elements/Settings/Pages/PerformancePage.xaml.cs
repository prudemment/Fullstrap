using Bloxstrap.UI.ViewModels.Settings;

namespace Bloxstrap.UI.Elements.Settings.Pages
{
    public partial class PerformancePage
    {
        public PerformancePage()
        {
            SetupViewModel();
            InitializeComponent();

            // flags may have been edited on another page
            Loaded += (_, _) => SetupViewModel();
        }

        private void SetupViewModel()
        {
            var viewModel = new PerformanceViewModel();
            viewModel.RequestReload += (_, _) => SetupViewModel();
            DataContext = viewModel;
        }
    }
}
