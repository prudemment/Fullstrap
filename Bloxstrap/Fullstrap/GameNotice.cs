using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace Bloxstrap.Fullstrap
{
    // notification drawn over the Roblox window (works in fullscreen too), like the ping overlay
    public class GameNotice : Window
    {
        private readonly int _processId;
        private readonly TextBlock _title;
        private readonly TextBlock _text;
        private readonly DispatcherTimer _timer;
        private DateTime _until = DateTime.MinValue;
        private DateTime _shownAt = DateTime.MinValue;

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
            Opacity = 0;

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

            Content = new Border
            {
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(220, 14, 14, 14)),
                BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(60, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(16, 10, 16, 12),
                MinWidth = 220,
                Child = new StackPanel { Children = { _title, _text } }
            };

            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            _timer.Tick += (_, _) => Refresh();
        }

        public void Notify(string title, string text, int seconds)
        {
            Dispatcher.Invoke(() =>
            {
                _title.Text = title;
                _text.Text = text;
                _shownAt = DateTime.UtcNow;
                _until = _shownAt.AddSeconds(seconds);

                if (!IsVisible)
                    Show();

                _timer.Start();
                Refresh();
            });
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            IntPtr handle = new WindowInteropHelper(this).Handle;
            SetWindowLong(handle, -20, GetWindowLong(handle, -20) | 0x20 | 0x80 | 0x08000000);
        }

        private void Refresh()
        {
            var now = DateTime.UtcNow;

            if (now >= _until)
            {
                _timer.Stop();
                Opacity = 0;
                Hide();
                return;
            }

            IntPtr foreground = GetForegroundWindow();
            GetWindowThreadProcessId(foreground, out uint owner);

            // only drawn while Roblox is the window in front, and for as long as the notification lasts
            if (owner != _processId || !GetWindowRect(foreground, out Rect rect))
            {
                Opacity = 0;
                return;
            }

            // quick fade in and fade out
            double fadeIn = Math.Min(1, (now - _shownAt).TotalMilliseconds / 250);
            double fadeOut = Math.Min(1, (_until - now).TotalMilliseconds / 400);
            Opacity = Math.Min(fadeIn, fadeOut);

            IntPtr handle = new WindowInteropHelper(this).Handle;
            var dpi = VisualTreeHelper.GetDpi(this);
            int width = (int)(ActualWidth * dpi.DpiScaleX);
            int margin = (int)(28 * dpi.DpiScaleY);

            SetWindowPos(handle, new IntPtr(-1), rect.Left + (rect.Right - rect.Left - width) / 2, rect.Top + margin, 0, 0, 0x1 | 0x10);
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
