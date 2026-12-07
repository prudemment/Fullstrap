using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Bloxstrap.Fullstrap
{
    public class PingStats
    {
        private const int Window = 15;
        private readonly Queue<long?> _samples = new();

        public void Add(long? sample)
        {
            _samples.Enqueue(sample);

            if (_samples.Count > Window)
                _samples.Dequeue();
        }

        public long? Median
        {
            get
            {
                var values = _samples.Where(x => x is not null).Select(x => x!.Value).OrderBy(x => x).ToArray();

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
            bool partial = false;
            int failures = 0;

            while (!token.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(1000, token);

                    string? current = _server();

                    if (current != server)
                    {
                        server = current;
                        target = IPAddress.TryParse(current, out var parsed) ? parsed : null;
                        stats = new PingStats();
                        partial = false;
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
                        Text = partial ? String.Format(Strings.Fullstrap_Ping_Partial, median) : String.Format(Strings.Fullstrap_Ping_Value, median) + (loss > 0 ? "  " + String.Format(Strings.Fullstrap_Ping_Loss, loss) : "");
                    }

                    if (failures >= 4 && !partial && stats.Median is null)
                    {
                        var hop = await FindClosestHop(ping, target, token);

                        if (hop is null)
                        {
                            Text = Strings.Fullstrap_Ping_Unavailable;
                            target = null;
                        }
                        else
                        {
                            target = hop;
                            partial = true;
                            stats = new PingStats();
                            failures = 0;
                        }
                    }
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

        private static async Task<IPAddress?> FindClosestHop(Ping ping, IPAddress destination, CancellationToken token)
        {
            var hops = new List<IPAddress>();
            int silent = 0;

            for (int ttl = 1; ttl <= 30 && silent < 5; ttl++)
            {
                token.ThrowIfCancellationRequested();

                var reply = await ping.SendPingAsync(destination, 700, new byte[32], new PingOptions(ttl, true));

                if (reply.Status == IPStatus.TtlExpired && reply.Address is not null)
                {
                    hops.Add(reply.Address);
                    silent = 0;
                }
                else
                {
                    silent++;
                }
            }

            foreach (var hop in Enumerable.Reverse(hops).Where(IsPublic))
            {
                token.ThrowIfCancellationRequested();

                if (await Measure(ping, hop) is not null)
                    return hop;
            }

            return null;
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
