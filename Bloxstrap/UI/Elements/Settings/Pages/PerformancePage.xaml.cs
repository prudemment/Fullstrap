using Bloxstrap.UI.ViewModels.Settings;

namespace Bloxstrap.UI.Elements.Settings.Pages
{
    public partial class PerformancePage
    {
        public PerformancePage()
        {
            InitializeComponent();

            Loaded += (_, _) => DataContext = new PerformanceViewModel();
        }
    }
}
