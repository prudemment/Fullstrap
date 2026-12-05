using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace Bloxstrap.Fullstrap
{
    public class GameOverlay : Window
    {
        private readonly int _processId;
        private readonly TextBlock _text;
        private readonly DispatcherTimer _timer;
        private readonly PresentTracer? _tracer;
        private readonly PingMeter? _ping;

        public GameOverlay(int processId, bool showFps, bool showPing, Func<string?> server, bool trackingEnabled)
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

            _text = new TextBlock
            {
                Foreground = System.Windows.Media.Brushes.White,
                FontFamily = new System.Windows.Media.FontFamily("Consolas"),
                FontSize = 14
            };

            Content = new Border
            {
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(180, 14, 14, 14)),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10, 4, 10, 4),
                Child = _text
            };

            if (showFps)
            {
                _tracer = new PresentTracer(processId);
                _tracer.Start();
            }

            if (showPing && trackingEnabled)
            {
                _ping = new PingMeter(server);
                _ping.Start();
            }

            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _timer.Tick += (_, _) => Refresh();
            _timer.Start();
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            IntPtr handle = new WindowInteropHelper(this).Handle;
            SetWindowLong(handle, -20, GetWindowLong(handle, -20) | 0x20 | 0x80 | 0x08000000);
        }

        private void Refresh()
        {
            IntPtr foreground = GetForegroundWindow();
            GetWindowThreadProcessId(foreground, out uint owner);

            if (owner != _processId || !GetWindowRect(foreground, out Rect rect))
            {
                Opacity = 0;
                return;
            }

            var parts = new List<string>();

            if (_tracer is not null)
            {
                if (_tracer.PermissionDenied)
                    parts.Add("FPS : autorisation requise");
                else if (_tracer.Read() is { } frames)
                    parts.Add($"FPS {frames.Fps:0}  1% bas {frames.Low:0}");
                else
                    parts.Add("FPS --");
            }

            if (_ping is not null)
                parts.Add(_ping.Text);

            _text.Text = string.Join("   |   ", parts);
            Opacity = 1;

            IntPtr handle = new WindowInteropHelper(this).Handle;
            int width = (int)(ActualWidth * VisualTreeHelper.GetDpi(this).DpiScaleX);
            int x = rect.Left + (rect.Right - rect.Left - width) / 2;

            SetWindowPos(handle, new IntPtr(-1), x, rect.Top + 40, 0, 0, 0x1 | 0x10);
        }

        protected override void OnClosed(EventArgs e)
        {
            _timer.Stop();
            _tracer?.Dispose();
            _ping?.Dispose();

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
