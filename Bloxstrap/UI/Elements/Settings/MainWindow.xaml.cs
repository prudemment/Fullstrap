using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

using Wpf.Ui.Controls.Interfaces;
using Wpf.Ui.Mvvm.Contracts;

using Bloxstrap.UI.ViewModels.Settings;
using Bloxstrap.Fullstrap;

namespace Bloxstrap.UI.Elements.Settings
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : INavigationWindow
    {
        private Models.Persistable.WindowState _state => App.State.Prop.SettingsWindow;

        private readonly MainWindowViewModel _viewModel;

        public MainWindow(bool showAlreadyRunningWarning)
        {
            App.Settings.MarkClean();

            var viewModel = new MainWindowViewModel();
            _viewModel = viewModel;

            viewModel.RequestSaveNoticeEvent += (_, _) => SettingsSavedSnackbar.Show();
            viewModel.RequestCloseWindowEvent += (_, _) => SafeClose();

            DataContext = viewModel;
            
            InitializeComponent();

            App.Logger.WriteLine("MainWindow", "Initializing settings window");

            if (showAlreadyRunningWarning)
                ShowAlreadyRunningSnackbar();

            RootNavigation.Navigated += (_, _) => UpdatePageTitle();
            Loaded += (_, _) => UpdatePageTitle();
            StrakensText.Text = Strakens.Balance.ToString("N0");
            StrakensButton.ToolTip = String.Format(Strings.Fullstrap_Strakens_Tooltip, Strakens.Balance.ToString("N0"));
            RootFrame.Navigated += (_, _) => HookBackButton();

            LoadState();
        }

        // menu of the Straken balance in the top bar
        private void StrakensButton_Click(object sender, RoutedEventArgs e)
        {
            if (StrakensButton.ContextMenu is not { } menu)
                return;

            // no hover text while the menu is open
            ToolTipService.SetIsEnabled(StrakensButton, false);
            menu.Closed -= StrakensMenu_Closed;
            menu.Closed += StrakensMenu_Closed;

            menu.PlacementTarget = StrakensButton;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            menu.IsOpen = true;
        }

        private void StrakensMenu_Closed(object sender, RoutedEventArgs e) => ToolTipService.SetIsEnabled(StrakensButton, true);

        private void Transactions_Click(object sender, RoutedEventArgs e) => new Dialogs.TransactionsDialog { Owner = this }.ShowDialog();

        private void QuestsHome_Click(object sender, RoutedEventArgs e) => Navigate(typeof(Pages.QuestsPage));

        private void Buy_Click(object sender, RoutedEventArgs e) => Utilities.ShellExecute(StaticContent.DiscordURL);

        private HomeViewModel? _homeViewModel;

        // the back button of the top bar is only there when the page has a sub page open
        private void HookBackButton()
        {
            if (_homeViewModel is not null)
                _homeViewModel.ViewChanged -= OnHomeViewChanged;

            _homeViewModel = (RootFrame.Content as FrameworkElement)?.DataContext as HomeViewModel;

            if (_homeViewModel is not null)
                _homeViewModel.ViewChanged += OnHomeViewChanged;

            OnHomeViewChanged(null, EventArgs.Empty);
        }

        private void OnHomeViewChanged(object? sender, EventArgs e)
        {
            BackButton.Visibility = _homeViewModel is { CanGoBack: true } ? Visibility.Visible : Visibility.Collapsed;
        }

        private void BackButton_Click(object sender, RoutedEventArgs e) => _homeViewModel?.GoBack();

        // name of the current page, shown in the top bar
        private void UpdatePageTitle()
        {
            if (RootNavigation.Current?.Content is string title)
                PageTitle.Text = title;
        }

        public void LoadState()
        {
            if (_state.Left > SystemParameters.VirtualScreenWidth)
                _state.Left = 0;

            if (_state.Top > SystemParameters.VirtualScreenHeight)
                _state.Top = 0;

            if (_state.Width > 0)
                this.Width = _state.Width;

            if (_state.Height > 0)
                this.Height = _state.Height;

            if (_state.Left > 0 && _state.Top > 0)
            {
                this.WindowStartupLocation = WindowStartupLocation.Manual;
                this.Left = _state.Left;
                this.Top = _state.Top;
            }
        }

        private async void ShowAlreadyRunningSnackbar()
        {
            await Task.Delay(500); // wait for everything to finish loading
            AlreadyRunningSnackbar.Show();
        }

        #region INavigationWindow methods

        public Frame GetFrame() => RootFrame;

        public INavigation GetNavigation() => RootNavigation;

        public bool Navigate(Type pageType) => RootNavigation.Navigate(pageType);

        public void SetPageService(IPageService pageService) => RootNavigation.PageService = pageService;

        public void ShowWindow() => Show();

        public void CloseWindow() => SafeClose();

        private bool _isClosing;

        // Close throws if the window is already closing
        private void SafeClose()
        {
            if (!_isClosing)
                Close();
        }

        #endregion INavigationWindow methods

        private bool _closeConfirmed;
        private bool _askingToClose;

        // whatever closes the window (X button, Alt+F4, launch...) goes through here
        private void WpfUiWindow_Closing(object sender, CancelEventArgs e)
        {
            if (!_closeConfirmed && !_viewModel.SkipUnsavedCheck && SettingsSaver.HasUnsavedChanges)
            {
                e.Cancel = true;

                // a dialog can't be opened while the window is closing: wait for the Closing event to end
                Dispatcher.BeginInvoke(new Action(AskBeforeClosing), System.Windows.Threading.DispatcherPriority.Background);
                return;
            }

            _isClosing = true;

            _state.Width = this.Width;
            _state.Height = this.Height;

            _state.Top = this.Top;
            _state.Left = this.Left;

            App.State.Save();
        }

        private async void AskBeforeClosing()
        {
            if (_askingToClose)
                return;

            _askingToClose = true;

            try
            {
                var result = await SettingsSaver.AskToSave(Strings.Fullstrap_Menu_UnsavedBeforeClose);

                if (result == MessageBoxResult.Cancel)
                    return;

                _closeConfirmed = true;
                SafeClose();
            }
            finally
            {
                _askingToClose = false;
            }
        }

        private void WpfUiWindow_Closed(object sender, EventArgs e)
        {
            if (App.LaunchSettings.TestModeFlag.Active)
            {
                LaunchHandler.LaunchRoblox(LaunchMode.Player);
                return;
            }

            if (_viewModel.LaunchRequested)
                Process.Start(Paths.Process, _viewModel.LaunchArguments ?? "-player");

            App.SoftTerminate();
        }
    }
}
