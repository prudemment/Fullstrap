using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

using Bloxstrap.UI.ViewModels.Settings;

namespace Bloxstrap.UI.Elements.Settings.Pages
{
    public partial class HomePage
    {
        private static readonly TimeSpan HoverDelay = TimeSpan.FromSeconds(0.5);
        private const double PreviewWidth = 368;

        private readonly DispatcherTimer _hoverTimer = new() { Interval = HoverDelay };
        private FrameworkElement? _hoveredCard;
        private int _previewVersion;
        private ScaleTransform? _scaledCard;
        private UIElement? _raisedCard;

        // puts the hovered card above its neighbours so the enlargement is not hidden behind them
        private void Raise(FrameworkElement element, bool raise)
        {
            if (raise)
            {
                DependencyObject? child = element;

                while (child is not null && VisualTreeHelper.GetParent(child) is { } parent)
                {
                    if (parent is Panel && child is UIElement container)
                    {
                        _raisedCard = container;
                        Panel.SetZIndex(container, 100);
                        return;
                    }

                    child = parent;
                }

                return;
            }

            if (_raisedCard is not null)
            {
                Panel.SetZIndex(_raisedCard, 0);
                _raisedCard = null;
            }
        }

        public HomePage()
        {
            var viewModel = new HomeViewModel();
            viewModel.PlayRequested = async (placeId, name) =>
            {
                HidePreview(true);

                if (System.Windows.Window.GetWindow(this)?.DataContext is MainWindowViewModel main)
                    await main.LaunchGame(placeId, name);
            };

            DataContext = viewModel;
            InitializeComponent();

            _hoverTimer.Tick += HoverTimer_Tick;

            viewModel.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(HomeViewModel.HomeVisibility))
                    HidePreview(true);
            };

            Loaded += async (_, _) =>
            {
                if (System.Windows.Window.GetWindow(this) is Window window)
                    window.Deactivated += (_, _) => HidePreview(true);

                await viewModel.Load();
            };

            Unloaded += (_, _) => HidePreview(true);
        }

        // columns that fit completely in the chart; the margins on both sides stay equal
        private void ChartArea_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (e.NewSize.Width > 0 && DataContext is HomeViewModel viewModel)
                viewModel.Playtime.SetCapacity((int)(e.NewSize.Width / Bloxstrap.UI.ViewModels.Dialogs.PlaytimeViewModel.SlotWidth));
        }

        // the whole card counts as hovered, button included: MouseEnter/MouseLeave only fire when the cursor enters or leaves the card itself
        private void Card_MouseEnter(object sender, MouseEventArgs e)
        {
            _hoveredCard = (FrameworkElement)sender;
            _hoverTimer.Stop();
            _hoverTimer.Start();
        }

        private void Card_MouseLeave(object sender, MouseEventArgs e)
        {
            _hoverTimer.Stop();
            _hoveredCard = null;
            HidePreview(false);
        }

        private void HoverTimer_Tick(object? sender, EventArgs e)
        {
            _hoverTimer.Stop();

            if (_hoveredCard is not { IsMouseOver: true } element)
                return;

            var card = element.DataContext as RecentGameCard ?? (element.DataContext as Bloxstrap.UI.ViewModels.Dialogs.PlaytimeColumn)?.Card;

            if (card is not null)
                ShowPreview(element, card);
        }

        private async void ShowPreview(FrameworkElement element, RecentGameCard card)
        {
            int version = ++_previewVersion;

            try
            {
                await HomeViewModel.RefreshCounts(card);
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("HomePage::ShowPreview", ex);
            }

            if (version != _previewVersion || !element.IsMouseOver)
                return;

            PreviewCard.DataContext = card;
            PreviewCard.UpdateLayout();

            // left of the cursor; right of it if there is no room on the screen
            var position = Mouse.GetPosition(RootPanel);
            var dpi = VisualTreeHelper.GetDpi(this).DpiScaleX;
            double screenX = RootPanel.PointToScreen(position).X;
            bool fitsLeft = screenX - (PreviewWidth + 12) * dpi >= SystemParameters.VirtualScreenLeft;

            PreviewPopup.HorizontalOffset = fitsLeft ? position.X - PreviewWidth - 6 : position.X + 22;
            PreviewPopup.VerticalOffset = Math.Max(0, position.Y - 150);
            PreviewCard.RenderTransformOrigin = new Point(fitsLeft ? 1 : 0, 0.5);

            PreviewPopup.IsOpen = true;

            // the card itself grows a little while the floating card is shown
            // the transform declared in a template is frozen: give the card its own one
            if (element.RenderTransform is not ScaleTransform { IsFrozen: false } own)
            {
                own = new ScaleTransform(1, 1);
                element.RenderTransform = own;
            }

            _scaledCard = own;

            if (element.DataContext is RecentGameCard)
                Raise(element, true);

            if (_scaledCard is not null)
            {
                var grow = new DoubleAnimation(1.04, TimeSpan.FromMilliseconds(240)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
                _scaledCard.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
                _scaledCard.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
            }

            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            var duration = TimeSpan.FromMilliseconds(240);

            PreviewCard.BeginAnimation(OpacityProperty, new DoubleAnimation(1, duration) { EasingFunction = ease });
            PreviewScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1, duration) { EasingFunction = ease });
            PreviewScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1, duration) { EasingFunction = ease });
        }

        private void HidePreview(bool immediately)
        {
            _hoverTimer.Stop();
            int version = ++_previewVersion;

            Raise(PreviewCard, false);

            if (_scaledCard is not null)
            {
                if (immediately)
                {
                    _scaledCard.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                    _scaledCard.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                    _scaledCard.ScaleX = 1;
                    _scaledCard.ScaleY = 1;
                }
                else
                {
                    var shrink = new DoubleAnimation(1, TimeSpan.FromMilliseconds(160)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
                    _scaledCard.BeginAnimation(ScaleTransform.ScaleXProperty, shrink);
                    _scaledCard.BeginAnimation(ScaleTransform.ScaleYProperty, shrink);
                }

                _scaledCard = null;
            }

            if (!PreviewPopup.IsOpen)
                return;

            if (immediately)
            {
                PreviewCard.BeginAnimation(OpacityProperty, null);
                PreviewCard.Opacity = 0;
                PreviewPopup.IsOpen = false;
                return;
            }

            // quick fade out, then close; a new preview cancels it
            var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(140)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
            fade.Completed += (_, _) =>
            {
                if (version == _previewVersion)
                    PreviewPopup.IsOpen = false;
            };

            PreviewCard.BeginAnimation(OpacityProperty, fade);
            PreviewScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.96, TimeSpan.FromMilliseconds(140)));
            PreviewScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.96, TimeSpan.FromMilliseconds(140)));
        }
    }
}
