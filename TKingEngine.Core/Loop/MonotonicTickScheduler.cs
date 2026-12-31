using System.Diagnostics;

namespace TKingEngine.Core.Loop;

/// <summary>Plans thread-local ticks without making platform callbacks part of the schedule.</summary>
internal sealed class MonotonicTickScheduler
{
    private const int UnboundedWaitQuantumMs = 1;

    private long _intervalTicks;
    private long _nextTick;

    public void ConfigureRate(double hz)
    {
        if (double.IsNaN(hz) || double.IsInfinity(hz) || hz < 0)
            throw new ArgumentOutOfRangeException(nameof(hz));

        _intervalTicks = hz > 0
            ? Math.Max(1, (long)Math.Round(Stopwatch.Frequency / hz))
            : 0;
        _nextTick = 0;
    }

    public bool WaitForNextTick(CancellationToken cancellationToken, out double waitDurationMs)
    {
        long waitStart = Stopwatch.GetTimestamp();

        while (!cancellationToken.IsCancellationRequested)
        {
            long now = Stopwatch.GetTimestamp();
            if (_nextTick == 0)
                _nextTick = now;

            int timeoutMs;
            if (_intervalTicks == 0)
            {
                // ═══ No engine rate limit: yield to the OS instead of spinning.
                timeoutMs = UnboundedWaitQuantumMs;
            }

            else
            {
                long remainingTicks = _nextTick - now;
                if (remainingTicks <= 0)
                {
                    waitDurationMs = Stopwatch.GetElapsedTime(waitStart).TotalMilliseconds;

                    return true;
                }

                timeoutMs = Math.Max(1, (int)Math.Ceiling(
                    remainingTicks * 1000d / Stopwatch.Frequency
                    )
                );
            }

            if (cancellationToken.WaitHandle.WaitOne(timeoutMs))
                break;

            if (_intervalTicks == 0)
            {
                waitDurationMs = Stopwatch.GetElapsedTime(waitStart).TotalMilliseconds;

                return true;
            }

            now = Stopwatch.GetTimestamp();
            if (now >= _nextTick)
            {
                waitDurationMs = Stopwatch.GetElapsedTime(waitStart).TotalMilliseconds;

                return true;
            }
        }

        waitDurationMs = Stopwatch.GetElapsedTime(waitStart).TotalMilliseconds;

        return false;
    }

    public void CompleteTick()
    {
        if (_intervalTicks == 0)
            return;

        long now = Stopwatch.GetTimestamp();
        _nextTick += _intervalTicks;
        if (_nextTick <= now)
            _nextTick = now + _intervalTicks;
    }
}
