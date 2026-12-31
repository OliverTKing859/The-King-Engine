using Xunit;

using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Internal.Core.Threading;

using TKingEngine.Core.Threading;

using TKingEngine.Infrastructure.Logger.Console;

namespace TKingEngine.Tests.Core.Threading;

public sealed class WorkerPoolTests
{
    [Fact]
    public void WorkerExecutesWorkAndDeliversResultToGameOwner()
    {
        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform))
        {
        }
        threading.Start();

        ILogger logger = new ConsoleLogger();
        using var pool = new WorkerPool(
            threading,
            logger,
            workerCount: 2,
            resultCapacity: 4
            );
        using (threading.EnterRole(ThreadRole.Platform))
            pool.Start();

        using (threading.EnterRole(ThreadRole.Game))
        {
            Assert.NotNull(pool.Submit(
                token =>
                {
                        threading.RequireRole(ThreadRole.Worker);
                        Assert.StartsWith("TKE Worker ", Thread.CurrentThread.Name);
                        token.ThrowIfCancellationRequested();

                        return 42;
                },
                generation: 9
                )
            );
        }

        WorkerResult result = default;
        bool received = false;
        using (threading.EnterRole(ThreadRole.Game))
        {
            SpinWait spinner = new();
            while (!(received = pool.TryReadResult(out result)))
                spinner.SpinOnce();
        }

        Assert.True(received);
        Assert.Equal(WorkerWorkStatus.Completed, result.Status);
        Assert.Equal((ulong)9, result.Generation);
        Assert.Equal(42, result.Value);

        threading.BeginShutdown();
        using (threading.EnterRole(ThreadRole.Platform))
            pool.StopAndJoin();
        threading.Dispose();
    }

    [Fact]
    public void CancelledWorkProducesCancelledResult()
    {
        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform))
        {
        }
        threading.Start();

        ILogger logger = new ConsoleLogger();
        using var pool = new WorkerPool(
            threading,
            logger,
            workerCount: 1
            );
        using (threading.EnterRole(ThreadRole.Platform))
            pool.Start();
        using var cancellation = new CancellationTokenSource();

        using (threading.EnterRole(ThreadRole.Game))
        {
            Assert.NotNull(pool.Submit(
                token =>
                {
                        token.ThrowIfCancellationRequested();
                        token.WaitHandle.WaitOne();
                        token.ThrowIfCancellationRequested();

                        return 1;
                },
                cancellationToken: cancellation.Token
                )
            );
        }

        cancellation.Cancel();

        WorkerResult result = default;
        using (threading.EnterRole(ThreadRole.Game))
        {
            SpinWait spinner = new();
            while (!pool.TryReadResult(out result))
                spinner.SpinOnce();
        }

        Assert.Equal(WorkerWorkStatus.Cancelled, result.Status);

        threading.BeginShutdown();
        using (threading.EnterRole(ThreadRole.Platform))
            pool.StopAndJoin();
        threading.Dispose();
    }

    [Fact]
    public void BoundedPoolCompletesBurstWithoutUnboundedQueueGrowth()
    {
        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform))
        {
        }
        threading.Start();

        ILogger logger = new ConsoleLogger();
        using var pool = new WorkerPool(
            threading,
            logger,
            workerCount: 2,
            resultCapacity: 256
            );
        using (threading.EnterRole(ThreadRole.Platform))
            pool.Start();

        const int workCount = 128;
        int accepted = 0;
        using (threading.EnterRole(ThreadRole.Game))
        {
            for (int i = 0; i < workCount; i++)
            {
                if (pool.Submit(_ => i) is not null)
                    accepted++;
            }
        }

        int completed = 0;
        DateTime deadline = DateTime.UtcNow.AddSeconds(5);
        using (threading.EnterRole(ThreadRole.Game))
        {
            while (completed < accepted && DateTime.UtcNow < deadline)
            {
                if (pool.TryReadResult(out WorkerResult result) &&
                    result.Status == WorkerWorkStatus.Completed)
                    completed++;
                else
                    Thread.Yield();
            }
        }

        Assert.Equal(workCount, accepted);
        Assert.Equal(accepted, completed);

        threading.BeginShutdown();
        using (threading.EnterRole(ThreadRole.Platform))
            pool.StopAndJoin();
        threading.Dispose();
    }
}
