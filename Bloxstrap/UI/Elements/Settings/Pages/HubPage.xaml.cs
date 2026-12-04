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
    }
}
