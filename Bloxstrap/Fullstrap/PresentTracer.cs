using System.Runtime.InteropServices;

namespace Bloxstrap.Fullstrap
{
    public sealed class PresentTracer : IDisposable
    {
        private const string SessionName = "FullstrapFrameMeter";
        private static readonly Guid DxgiProvider = new("ca11c036-0102-4a2d-a6ad-f03cfed5d3c9");

        private const int PresentStart = 42;
        private const int PresentMultiplaneOverlayStart = 55;
        private const uint ErrorAccessDenied = 5;
        private const uint ErrorAlreadyExists = 183;
        private const int PropertiesSize = 120;
        private const int NameBytes = 1024;

        private readonly int _processId;
        private readonly Dictionary<long, FrameStats> _swapChains = new();
        private readonly EventRecordCallback _callback;

        private ulong _session;
        private ulong _trace = ulong.MaxValue;
        private Thread? _thread;
        private IntPtr _loggerName;

        public bool PermissionDenied { get; private set; }

        public bool Running { get; private set; }

        public PresentTracer(int processId)
        {
            _processId = processId;
            _callback = OnEvent;
        }

        public void Start()
        {
            const string LOG_IDENT = "PresentTracer::Start";

            Control(0, 1);

            uint result = Create();

            if (result == ErrorAlreadyExists)
            {
                Control(0, 1);
                result = Create();
            }

            if (result != 0)
            {
                PermissionDenied = result == ErrorAccessDenied;
                App.Logger.WriteLine(LOG_IDENT, $"Could not start the trace session (error {result})");
                return;
            }

            Guid provider = DxgiProvider;
            result = EnableTraceEx2(_session, ref provider, 1, 4, 0, 0, 0, IntPtr.Zero);

            if (result != 0)
            {
                PermissionDenied = result == ErrorAccessDenied;
                App.Logger.WriteLine(LOG_IDENT, $"Could not enable the provider (error {result})");
                Dispose();
                return;
            }

            _loggerName = Marshal.StringToHGlobalUni(SessionName);

            var logFile = new EventTraceLogFile
            {
                LoggerName = _loggerName,
                ProcessTraceMode = 0x00000100 | 0x10000000,
                EventRecordCallback = Marshal.GetFunctionPointerForDelegate(_callback)
            };

            _trace = OpenTrace(ref logFile);

            if (_trace == ulong.MaxValue)
            {
                App.Logger.WriteLine(LOG_IDENT, $"Could not open the trace (error {Marshal.GetLastWin32Error()})");
                Dispose();
                return;
            }

            Running = true;

            ulong handle = _trace;
            _thread = new Thread(() => ProcessTrace(new[] { handle }, 1, IntPtr.Zero, IntPtr.Zero)) { IsBackground = true };
            _thread.Start();
        }

        public (double Fps, double Low)? Read()
        {
            double now = DateTime.UtcNow.ToFileTimeUtc() / 10000.0;
            FrameStats[] chains;

            lock (_swapChains)
                chains = _swapChains.Values.ToArray();

            return chains.Select(x => x.Read(now)).Where(x => x is not null).OrderByDescending(x => x!.Value.Fps).FirstOrDefault();
        }

        private void OnEvent(IntPtr record)
        {
            if (Marshal.ReadInt32(record, 12) != _processId)
                return;

            int id = (ushort)Marshal.ReadInt16(record, 40);

            if (id != PresentStart && id != PresentMultiplaneOverlayStart)
                return;

            long timestamp = Marshal.ReadInt64(record, 16);
            int length = (ushort)Marshal.ReadInt16(record, 86);
            IntPtr data = Marshal.ReadIntPtr(record, 96);
            long swapChain = data != IntPtr.Zero && length >= 8 ? Marshal.ReadInt64(data) : 0;

            FrameStats? stats;

            lock (_swapChains)
            {
                if (!_swapChains.TryGetValue(swapChain, out stats))
                    _swapChains[swapChain] = stats = new FrameStats();
            }

            stats.Add(timestamp / 10000.0);
        }

        private uint Create()
        {
            IntPtr properties = Properties();
            uint result = StartTrace(out _session, SessionName, properties);
            Marshal.FreeHGlobal(properties);
            return result;
        }

        private static void Control(ulong session, uint code)
        {
            IntPtr properties = Properties();
            ControlTrace(session, session == 0 ? SessionName : null, properties, code);
            Marshal.FreeHGlobal(properties);
        }

        private static IntPtr Properties()
        {
            int size = PropertiesSize + NameBytes;
            IntPtr buffer = Marshal.AllocHGlobal(size);

            for (int i = 0; i < size; i++)
                Marshal.WriteByte(buffer, i, 0);

            Marshal.WriteInt32(buffer, 0, size);
            Marshal.WriteInt32(buffer, 40, 1);
            Marshal.WriteInt32(buffer, 44, 0x00020000);
            Marshal.WriteInt32(buffer, 64, 0x100);
            Marshal.WriteInt32(buffer, 68, 1);
            Marshal.WriteInt32(buffer, 116, PropertiesSize);

            return buffer;
        }

        public void Dispose()
        {
            Running = false;

            if (_session != 0)
            {
                Control(_session, 1);
                _session = 0;
            }

            if (_trace != ulong.MaxValue)
            {
                CloseTrace(_trace);
                _trace = ulong.MaxValue;
            }

            _thread?.Join(2000);
            _thread = null;

            Marshal.FreeHGlobal(_loggerName);
            _loggerName = IntPtr.Zero;
        }

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate void EventRecordCallback(IntPtr record);

        [StructLayout(LayoutKind.Explicit, Size = 448)]
        private struct EventTraceLogFile
        {
            [FieldOffset(8)] public IntPtr LoggerName;
            [FieldOffset(28)] public uint ProcessTraceMode;
            [FieldOffset(424)] public IntPtr EventRecordCallback;
        }

        [DllImport("advapi32.dll", EntryPoint = "StartTraceW", CharSet = CharSet.Unicode)]
        private static extern uint StartTrace(out ulong session, string name, IntPtr properties);

        [DllImport("advapi32.dll", EntryPoint = "ControlTraceW", CharSet = CharSet.Unicode)]
        private static extern uint ControlTrace(ulong session, string? name, IntPtr properties, uint code);

        [DllImport("advapi32.dll")]
        private static extern uint EnableTraceEx2(ulong session, ref Guid provider, uint code, byte level, ulong any, ulong all, uint timeout, IntPtr parameters);

        [DllImport("advapi32.dll", EntryPoint = "OpenTraceW", SetLastError = true)]
        private static extern ulong OpenTrace(ref EventTraceLogFile logFile);

        [DllImport("advapi32.dll")]
        private static extern uint ProcessTrace(ulong[] handles, uint count, IntPtr start, IntPtr end);

        [DllImport("advapi32.dll")]
        private static extern uint CloseTrace(ulong handle);
    }
}
