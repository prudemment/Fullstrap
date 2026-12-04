using System.Windows.Media.Imaging;

using Bloxstrap.UI.ViewModels.Installer;

namespace Bloxstrap.UI.Elements.Dialogs
{
    /// <summary>
    /// Interaction logic for LaunchMenuDialog.xaml
    /// </summary>
    public partial class LaunchMenuDialog
    {
        public NextAction CloseAction = NextAction.Terminate;

        public LaunchMenuDialog()
        {
            var viewModel = new LaunchMenuViewModel();

            viewModel.CloseWindowRequest += (_, closeAction) =>
            {
                CloseAction = closeAction;
                Close();
            };

            DataContext = viewModel;

            InitializeComponent();

            string logoFilename = "WordmarkDark.png";

            if (App.Settings.Prop.Theme.GetFinal() == Theme.Light)
                logoFilename = "WordmarkLight.png";

            Logo.Source = new BitmapImage(new Uri($"pack://application:,,,/Resources/{logoFilename}"));
        }
    }
}
