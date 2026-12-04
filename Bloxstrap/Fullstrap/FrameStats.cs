namespace Bloxstrap.Fullstrap
{
    public class FrameStats
    {
        private const double KeepMs = 10000;

        private readonly Queue<double> _times = new();
        private readonly object _lock = new();
        private double _last;

        public void Add(double timestampMs)
        {
            lock (_lock)
            {
                if (timestampMs <= _last)
                    return;

                _last = timestampMs;
                _times.Enqueue(timestampMs);

                while (_times.Count > 0 && timestampMs - _times.Peek() > KeepMs)
                    _times.Dequeue();
            }
        }

        public (double Fps, double Low)? Read(double nowMs)
        {
            double[] times;

            lock (_lock)
                times = _times.ToArray();

            if (times.Length < 2 || nowMs - times[^1] > 3000)
                return null;

            double end = times[^1];
            var recent = times.Where(x => end - x <= 1000).ToArray();

            if (recent.Length < 2)
                recent = times.Skip(times.Length - 2).ToArray();

            double fps = (recent.Length - 1) * 1000.0 / (recent[^1] - recent[0]);

            var durations = new double[times.Length - 1];

            for (int i = 1; i < times.Length; i++)
                durations[i - 1] = times[i] - times[i - 1];

            Array.Sort(durations);

            double slow = durations[(int)Math.Floor((durations.Length - 1) * 0.99)];

            return (fps, 1000.0 / slow);
        }
    }
}
