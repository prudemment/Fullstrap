using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Bloxstrap.Fullstrap
{
    // notification drawn over the Roblox window (works in fullscreen too), like the ping overlay
    public class GameNotice : Window
    {
        private const double SlideDistance = 70;
        private const int AnimationMs = 550;
        private const int HoldSeconds = 3;
        private const int CooldownSeconds = 2;

        private readonly int _processId;
        private readonly TextBlock _title;
        private readonly TextBlock _text;
        private readonly Border _card;
        private readonly TranslateTransform _slide = new(SlideDistance, 0);
        private readonly DispatcherTimer _timer;

        private bool _hasContent;
        private bool _shown;        // the card is on screen (or sliding in)
        private bool _leaving;      // sliding out
        private DateTime _hideAt = DateTime.MinValue;
        private DateTime _cooldownUntil = DateTime.MinValue;
        private int _lastX = int.MinValue;
        private int _lastY = int.MinValue;

        public GameNotice(int processId)
        {
            _processId = processId;

            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = System.Windows.Media.Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            Focusable = false;
            SizeToContent = SizeToContent.WidthAndHeight;

            _title = new TextBlock
            {
                Foreground = System.Windows.Media.Brushes.White,
                FontSize = 15,
                FontWeight = FontWeights.SemiBold
            };

            _text = new TextBlock
            {
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(200, 200, 200)),
                FontSize = 13,
                Margin = new Thickness(0, 2, 0, 0)
            };

            _card = new Border
            {
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(220, 14, 14, 14)),
                BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(60, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(16, 10, 16, 12),
                MinWidth = 220,
                HorizontalAlignment = HorizontalAlignment.Left,
                Opacity = 0,
                RenderTransform = _slide,
                Child = new StackPanel { Children = { _title, _text } }
            };

            // transparent room on the right so the card can slide without moving the window
            Content = new Border { Padding = new Thickness(0, 0, SlideDistance, 0), Child = _card };

            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
            _timer.Tick += (_, _) => Tick();
        }

        public void Notify(string title, string text, int seconds)
        {
            Dispatcher.Invoke(() =>
            {
                _title.Text = title;
                _text.Text = text;
                _hasContent = true;
                _cooldownUntil = DateTime.MinValue;
                _hideAt = DateTime.UtcNow.AddSeconds(seconds);

                _timer.Start();
                SlideIn();
                Tick();
            });
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            IntPtr handle = new WindowInteropHelper(this).Handle;
            SetWindowLong(handle, -20, GetWindowLong(handle, -20) | 0x20 | 0x80 | 0x08000000);
        }

        private void SlideIn()
        {
            if (_shown && !_leaving)
                return;

            _shown = true;
            _leaving = false;

            if (!IsVisible)
                Show();

            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

            _slide.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(SlideDistance, 0, TimeSpan.FromMilliseconds(AnimationMs)) { EasingFunction = ease });
            _card.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(AnimationMs)) { EasingFunction = ease });
        }

        private void SlideOut()
        {
            if (!_shown || _leaving)
                return;

            _leaving = true;

            var ease = new CubicEase { EasingMode = EasingMode.EaseIn };

            var move = new DoubleAnimation(SlideDistance, TimeSpan.FromMilliseconds(AnimationMs)) { EasingFunction = ease };
            var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(AnimationMs)) { EasingFunction = ease };

            fade.Completed += (_, _) =>
            {
                if (!_leaving)
                    return;

                _shown = false;
                _leaving = false;
                _cooldownUntil = DateTime.UtcNow.AddSeconds(CooldownSeconds);
                Hide();
            };

            _slide.BeginAnimation(TranslateTransform.XProperty, move);
            _card.BeginAnimation(OpacityProperty, fade);
        }

        private void Tick()
        {
            var now = DateTime.UtcNow;
            bool ctrl = (GetAsyncKeyState(0x11) & 0x8000) != 0;

            IntPtr foreground = GetForegroundWindow();
            GetWindowThreadProcessId(foreground, out uint owner);
            bool inRoblox = owner == _processId && GetWindowRect(foreground, out _);

            if (!inRoblox)
            {
                // Roblox is not in front: nothing is drawn, the time keeps running
                if (IsVisible)
                    Hide();

                if (_shown && now >= _hideAt)
                {
                    _shown = false;
                    _leaving = false;
                    _cooldownUntil = now.AddSeconds(CooldownSeconds);
                }

                return;
            }

            // Ctrl brings it back for at least 3 seconds, and for as long as it is held, after a short cooldown
            if (!_shown && ctrl && _hasContent && now >= _cooldownUntil)
            {
                _hideAt = now.AddSeconds(HoldSeconds);
                SlideIn();
            }

            if (_shown && ctrl && !_leaving && now >= _hideAt)
                _hideAt = now;

            if (_shown && !_leaving && !ctrl && now >= _hideAt)
                SlideOut();

            if (_shown && !IsVisible)
                Show();

            Place(foreground);
        }

        private void Place(IntPtr foreground)
        {
            if (!IsVisible || !GetWindowRect(foreground, out Rect rect))
                return;

            var dpi = VisualTreeHelper.GetDpi(this);
            int cardWidth = (int)(_card.ActualWidth * dpi.DpiScaleX);
            int x = rect.Right - (int)(28 * dpi.DpiScaleX) - cardWidth;
            int y = rect.Top + (int)(90 * dpi.DpiScaleY);

            if (x == _lastX && y == _lastY)
                return;

            _lastX = x;
            _lastY = y;

            IntPtr handle = new WindowInteropHelper(this).Handle;
            SetWindowPos(handle, new IntPtr(-1), x, y, 0, 0, 0x1 | 0x10);
        }

        protected override void OnClosed(EventArgs e)
        {
            _timer.Stop();
            base.OnClosed(e);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int key);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr window, out Rect rect);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        private static extern int GetWindowLong(IntPtr window, int index);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
        private static extern int SetWindowLong(IntPtr window, int index, int value);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
    }
}
