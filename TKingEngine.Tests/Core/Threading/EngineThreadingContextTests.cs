using Xunit;

using TKingEngine.Internal.Core.Threading;

using TKingEngine.Core.Threading;

namespace TKingEngine.Tests.Core.Threading;

public sealed class EngineThreadingContextTests
{
    [Fact]
    public void ThreadRoleScopeReportsRoleAndRestoresPreviousRole()
    {
        using var threading = new EngineThreadingContext();
        threading.Start();

        Assert.Equal(Environment.CurrentManagedThreadId, threading.CurrentManagedThreadId);
        Assert.Equal(ThreadRole.Unknown, threading.CurrentRole);

        using (threading.EnterRole(ThreadRole.Game))
        {
            Assert.Equal(ThreadRole.Game, threading.CurrentRole);

            using (threading.EnterRole(ThreadRole.Render))
                Assert.Equal(ThreadRole.Render, threading.CurrentRole);

            Assert.Equal(ThreadRole.Game, threading.CurrentRole);
            threading.RequireRole(ThreadRole.Game);
        }

        Assert.Equal(ThreadRole.Unknown, threading.CurrentRole);
    }

    [Fact]
    public void PlatformRoleCanBindDuringWindowCreationBeforeRuntimeStarts()
    {
        using var threading = new EngineThreadingContext();

        using (threading.EnterRole(ThreadRole.Platform))
        {
            Assert.Equal(ThreadingLifecycleState.Created, threading.State);
            Assert.True(threading.IsRoleOwnerThread(ThreadRole.Platform));
            threading.RequireRoleOwnerThread(ThreadRole.Platform);
        }

        threading.Start();
        Assert.True(threading.IsRoleOwnerThread(ThreadRole.Platform));
    }

    [Fact]
    public void PlatformAffinityRejectsWindowAccessFromAnotherOperatingSystemThread()
    {
        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform))
        {
        }
        threading.Start();

        ThreadAffinityException? exception = null;
        var thread = new Thread(() =>
        {
            exception = Assert.Throws<ThreadAffinityException>(
                () => threading.RequireRoleOwnerThread(ThreadRole.Platform)
                );
        }
        );

        thread.Start();
        thread.Join();

        Assert.NotNull(exception);
        Assert.Equal(ThreadRole.Platform, exception.ExpectedRole);
        Assert.NotEqual(Environment.CurrentManagedThreadId, exception.ActualThreadId);
    }

    [Fact]
    public void RequireRoleReportsWrongRole()
    {
        using var threading = new EngineThreadingContext();
        threading.Start();

        using (threading.EnterRole(ThreadRole.Game))
        {
            ThreadAffinityException exception = Assert.Throws<ThreadAffinityException>(
                () => threading.RequireRole(ThreadRole.Render)
                );

            Assert.Equal(ThreadRole.Render, exception.ExpectedRole);
            Assert.Equal(ThreadRole.Game, exception.ActualRole);
            Assert.Equal(Environment.CurrentManagedThreadId, exception.ActualThreadId);
        }
    }

    [Fact]
    public void ExclusiveRoleCannotBeEnteredFromAnotherThread()
    {
        using var threading = new EngineThreadingContext();
        threading.Start();

        using (threading.EnterRole(ThreadRole.Game))
        {
            ThreadAffinityException? exception = null;
            var thread = new Thread(() =>
            {
                    exception = Assert.Throws<ThreadAffinityException>(
                    () => threading.EnterRole(ThreadRole.Game)
                    );
            }
            );

            thread.Start();
            thread.Join();

            Assert.NotNull(exception);
            Assert.Equal(ThreadRole.Game, exception.ExpectedRole);
            Assert.NotEqual(Environment.CurrentManagedThreadId, exception.ActualThreadId);
        }
    }

    [Fact]
    public void WorkerRoleCanBeEnteredByMultipleThreads()
    {
        using var threading = new EngineThreadingContext();
        threading.Start();
        Exception? failure = null;
        var threads = new[]
        {
            new Thread(EnterWorkerRole),
            new Thread(EnterWorkerRole)
        };

        foreach (Thread thread in threads)
            thread.Start();

        foreach (Thread thread in threads)
            thread.Join();

        Assert.Null(failure);

        void EnterWorkerRole()
        {
            try
            {
                using (threading.EnterRole(ThreadRole.Worker))
                    threading.RequireRole(ThreadRole.Worker);
            }

            catch (Exception exception)
            {
                Interlocked.CompareExchange(
                    ref failure,
                    exception,
                    null
                    );
            }
        }
    }

    [Fact]
    public void ExclusiveRoleOwnerCanBeTransferredOnlyAfterScopesEnd()
    {
        using var threading = new EngineThreadingContext();
        threading.Start();

        using (threading.EnterRole(ThreadRole.Game))
        {
            Assert.Throws<InvalidOperationException>(
                () => threading.ReleaseRoleOwner(ThreadRole.Game)
                );
        }

        threading.ReleaseRoleOwner(ThreadRole.Game);

        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                using (threading.EnterRole(ThreadRole.Game))
                    threading.RequireRole(ThreadRole.Game);
            }

            catch (Exception exception)
            {
                failure = exception;
            }
        }
        );

        thread.Start();
        thread.Join();

        Assert.Null(failure);
    }

    [Fact]
    public void LifecycleCancellationAndDisposeFollowEngineLifetime()
    {
        var threading = new EngineThreadingContext();
        CancellationToken token = threading.CancellationToken;

        Assert.Equal(ThreadingLifecycleState.Created, threading.State);
        Assert.False(token.IsCancellationRequested);

        threading.Start();
        Assert.Equal(ThreadingLifecycleState.Running, threading.State);

        threading.BeginShutdown();
        Assert.Equal(ThreadingLifecycleState.Stopping, threading.State);
        Assert.True(token.IsCancellationRequested);

        threading.CompleteShutdown();
        threading.AcknowledgeRuntimeStopped();
        Assert.Equal(ThreadingLifecycleState.Stopped, threading.State);

        threading.Dispose();
        Assert.Equal(ThreadingLifecycleState.Disposed, threading.State);
        Assert.True(token.IsCancellationRequested);
    }

    [Fact]
    public void BoundedMessageQueueTransfersOnlyWhenCapacityAndRolesAllow()
    {
        using var threading = new EngineThreadingContext();
        threading.Start();
        var queue = new BoundedMessageQueue<string>(
            threading,
            ThreadRole.Game,
            ThreadRole.Render,
            capacity: 1
            );

        using (threading.EnterRole(ThreadRole.Game))
        {
            Assert.True(queue.TryWrite("first"));
            Assert.False(queue.TryWrite("second"));
        }

        using (threading.EnterRole(ThreadRole.Render))
        {
            Assert.True(queue.TryRead(out string? message));
            Assert.Equal("first", message);
            Assert.False(queue.TryRead(out _));
        }

        queue.Complete();
        using (threading.EnterRole(ThreadRole.Game))
            Assert.False(queue.TryWrite("after-complete"));
    }

    [Fact]
    public void CompletedMessageQueueCanDrainAcceptedItems()
    {
        using var threading = new EngineThreadingContext();
        threading.Start();
        var queue = new BoundedMessageQueue<int>(
            threading,
            ThreadRole.Worker,
            ThreadRole.Game,
            capacity: 2
            );

        using (threading.EnterRole(ThreadRole.Worker))
            Assert.True(queue.TryWrite(42));

        queue.Complete();

        using (threading.EnterRole(ThreadRole.Game))
        {
            Assert.True(queue.TryRead(out int value));
            Assert.Equal(42, value);
            Assert.False(queue.TryRead(out _));
        }
    }

    [Fact]
    public void MessageQueueRejectsNewWorkAfterEngineCancellation()
    {
        using var threading = new EngineThreadingContext();
        threading.Start();
        var queue = new BoundedMessageQueue<int>(
            threading,
            ThreadRole.Game,
            ThreadRole.Render,
            capacity: 1
            );

        using (threading.EnterRole(ThreadRole.Game))
        {
            threading.BeginShutdown();
            Assert.False(queue.TryWrite(42));
        }
    }
}
