using System.Windows.Media.Imaging;

using Bloxstrap.Fullstrap;
using Bloxstrap.UI.ViewModels.Installer;

namespace Bloxstrap.UI.Elements.Dialogs
{
    /// <summary>
    /// Interaction logic for LaunchMenuDialog.xaml
    /// </summary>
    public partial class LaunchMenuDialog
    {
        public NextAction CloseAction = NextAction.Terminate;

        private bool _closed;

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

            Closed += (_, _) => _closed = true;
            Loaded += (_, _) => AutoUpdate(viewModel);
        }

        // checks for a new Fullstrap at each launch; if there is one, the same loading screen as the Roblox launch is shown
        private async void AutoUpdate(LaunchMenuViewModel viewModel)
        {
            if (!App.Settings.Prop.CheckForUpdates || App.LaunchSettings.UpgradeFlag.Active || Updater.OtherInstancesRunning())
                return;

            IBootstrapperDialog? dialog = null;

            try
            {
                var update = await Updater.Check();

                if (_closed || update.State != UpdateState.Available)
                    return;

                viewModel.UpdateStatus = String.Format(Strings.Fullstrap_Update_Updating, update.Version);

                dialog = App.Settings.Prop.BootstrapperStyle.GetNew();
                dialog.Message = Strings.Bootstrapper_Status_UpgradingBloxstrap;
                dialog.CancelEnabled = false;
                dialog.ProgressStyle = System.Windows.Forms.ProgressBarStyle.Marquee;

                Hide();

                var shown = dialog;

                var work = Task.Run(async () =>
                {
                    try
                    {
                        string path = await Updater.Download(update);

                        Updater.Start(path, App.LaunchSettings.Args);
                        App.Terminate();
                    }
                    catch (Exception ex)
                    {
                        App.Logger.WriteException("LaunchMenuDialog::AutoUpdate", ex);
                        shown.CloseBootstrapper();
                    }
                });

                // blocks until the update is over or failed
                dialog.ShowBootstrapper();

                await work;

                if (!_closed)
                {
                    viewModel.UpdateStatus = Strings.Fullstrap_Update_Failed;
                    Show();
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("LaunchMenuDialog::AutoUpdate", ex);
                viewModel.UpdateStatus = Strings.Fullstrap_Update_Failed;

                if (dialog is not null && !_closed)
                    Show();
            }
        }
    }
}
