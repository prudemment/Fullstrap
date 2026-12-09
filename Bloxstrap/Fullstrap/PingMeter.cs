using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Bloxstrap.Fullstrap
{
    public class PingStats
    {
        private const int Recent = 3;
        private const int LossWindow = 20;
        private readonly Queue<long?> _samples = new();

        public void Add(long? sample)
        {
            _samples.Enqueue(sample);

            if (_samples.Count > LossWindow)
                _samples.Dequeue();
        }

        // the last few answers only, so the value follows the real ping as it moves
        public long? Median
        {
            get
            {
                var values = _samples.Reverse().Take(Recent).Where(x => x is not null).Select(x => x!.Value).OrderBy(x => x).ToArray();

                if (values.Length == 0)
                    return null;

                int middle = values.Length / 2;

                return values.Length % 2 == 1 ? values[middle] : (values[middle - 1] + values[middle]) / 2;
            }
        }

        public int LossPercent => _samples.Count == 0 ? 0 : _samples.Count(x => x is null) * 100 / _samples.Count;
    }

    public class PingMeter : IDisposable
    {
        private readonly Func<string?> _server;
        private readonly CancellationTokenSource _cancel = new();

        public string Text { get; private set; } = "Ping --";

        public PingMeter(Func<string?> server) => _server = server;

        public void Start() => Task.Run(Loop);

        private async Task Loop()
        {
            var token = _cancel.Token;

            using var ping = new Ping();

            string? server = null;
            IPAddress? target = null;
            var stats = new PingStats();
            int failures = 0;

            while (!token.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(500, token);

                    string? current = _server();

                    if (current != server)
                    {
                        server = current;
                        target = IPAddress.TryParse(current, out var parsed) ? parsed : null;
                        stats = new PingStats();
                        failures = 0;
                        Text = "Ping --";
                    }

                    if (target is null)
                        continue;

                    long? sample = await Measure(ping, target);
                    stats.Add(sample);
                    failures = sample is null ? failures + 1 : 0;

                    if (stats.Median is long median)
                    {
                        int loss = stats.LossPercent;
                        Text = String.Format(Strings.Fullstrap_Ping_Value, median) + (loss > 0 ? "  " + String.Format(Strings.Fullstrap_Ping_Loss, loss) : "");
                    }

                    // the server does not answer: no value rather than the ping of something else
                    if (failures >= 4 && stats.Median is null)
                        Text = Strings.Fullstrap_Ping_Unavailable;
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception ex)
                {
                    App.Logger.WriteException("PingMeter::Loop", ex);
                    Text = Strings.Fullstrap_Ping_Unavailable;
                    target = null;
                }
            }
        }

        private static async Task<long?> Measure(Ping ping, IPAddress address)
        {
            try
            {
                var clock = Stopwatch.StartNew();
                var reply = await ping.SendPingAsync(address, 1000);
                clock.Stop();

                if (reply.Status != IPStatus.Success)
                    return null;

                return reply.RoundtripTime > 0 ? reply.RoundtripTime : clock.ElapsedMilliseconds;
            }
            catch (Exception ex) when (ex is PingException or SocketException)
            {
                return null;
            }
        }

        public static bool IsPublic(IPAddress address)
        {
            if (address.AddressFamily != AddressFamily.InterNetwork)
                return false;

            var b = address.GetAddressBytes();

            return !(b[0] == 10
                || b[0] == 127
                || (b[0] == 192 && b[1] == 168)
                || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
                || (b[0] == 100 && b[1] >= 64 && b[1] <= 127)
                || (b[0] == 169 && b[1] == 254));
        }

        public void Dispose()
        {
            _cancel.Cancel();
            GC.SuppressFinalize(this);
        }
    }
}
