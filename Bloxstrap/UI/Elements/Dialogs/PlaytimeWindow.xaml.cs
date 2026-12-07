using Bloxstrap.UI.ViewModels.Dialogs;

namespace Bloxstrap.UI.Elements.Dialogs
{
    public partial class PlaytimeWindow
    {
        public PlaytimeWindow()
        {
            var viewModel = new PlaytimeViewModel();
            DataContext = viewModel;
            InitializeComponent();

            Loaded += async (_, _) => await viewModel.Load();
        }
    }
}
