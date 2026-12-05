using System.Runtime.InteropServices;

namespace Bloxstrap.Fullstrap
{
    public static class DisplayResolution
    {
        private const int DevModeSize = 220;

        private static bool _changed;

        public static bool TryParse(string? value, out int width, out int height)
        {
            width = 0;
            height = 0;

            var parts = (value ?? "").Split('x');

            return parts.Length == 2
                && int.TryParse(parts[0], out width)
                && int.TryParse(parts[1], out height)
                && width >= 640
                && height >= 480;
        }

        public static void Apply(string value)
        {
            const string LOG_IDENT = "DisplayResolution::Apply";

            if (!TryParse(value, out int width, out int height))
                return;

            IntPtr mode = Marshal.AllocHGlobal(DevModeSize);

            try
            {
                for (int i = 0; i < DevModeSize; i++)
                    Marshal.WriteByte(mode, i, 0);

                Marshal.WriteInt16(mode, 68, DevModeSize);
                Marshal.WriteInt32(mode, 72, 0x180000);
                Marshal.WriteInt32(mode, 172, width);
                Marshal.WriteInt32(mode, 176, height);

                int result = ChangeDisplaySettings(mode, 2);

                if (result == 0)
                    result = ChangeDisplaySettings(mode, 4);

                if (result == 0)
                    _changed = true;
                else
                    App.Logger.WriteLine(LOG_IDENT, $"The screen refused {width}x{height} (code {result})");
            }
            finally
            {
                Marshal.FreeHGlobal(mode);
            }
        }

        public static void Restore()
        {
            if (!_changed)
                return;

            ChangeDisplaySettings(IntPtr.Zero, 0);
            _changed = false;
        }

        [DllImport("user32.dll", EntryPoint = "ChangeDisplaySettingsW")]
        private static extern int ChangeDisplaySettings(IntPtr mode, uint flags);
    }
}
