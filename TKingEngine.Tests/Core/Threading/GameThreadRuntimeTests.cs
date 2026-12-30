using System.Collections.Concurrent;

using Xunit;

using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Module.Input.Mapping.Keyboard;
using TKingEngine.API.Module.Window;

using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Input.Sink;

using TKingEngine.Core.Context;
using TKingEngine.Core.Events;
using TKingEngine.Core.Lifecycle;
using TKingEngine.Core.Loop;
using TKingEngine.Core.Threading;

using TKingEngine.Infrastructure.Logger.Console;

using TKingEngine.Modules.Time.State;

namespace TKingEngine.Tests.Core.Threading;

public sealed class GameThreadRuntimeTests
{
    [Fact]
    public void RuntimeWorkAndFramePreparationRunOnDedicatedGameRole()
    {
        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform))
        {
        }
        threading.Start();

        ILogger logger = new ConsoleLogger();
        var time = new TimeState();
        var lifecycle = new EngineLifecycle(logger);
        lifecycle.BindThreadingContext(threading);
        using var ticked = new ManualResetEventSlim();
        using var framePrepared = new ManualResetEventSlim();
        var observations = new ConcurrentQueue<(string Phase, ThreadRole Role, int ThreadId)>();
        lifecycle.RegisterUpdate(new RecordingTick(
            threading,
            observations,
            ticked
            )
        );
        lifecycle.RegisterFixedUpdate(new RecordingFixedTick(threading, observations));
        lifecycle.RegisterPreUpdate(new RecordingPreTick(threading, observations));
        lifecycle.RegisterPostUpdate(new RecordingPostTick(threading, observations));
        var recordingPreparer = new RecordingFramePreparer(
            threading,
            observations,
            framePrepared
            );
        lifecycle.RegisterFramePreparer(recordingPreparer);

        var context = new EngineContext(
            new EventBus(),
            time,
            time,
            time
            );
        var runtime = new GameThreadRuntime(
            threading,
            lifecycle,
            context,
            time,
            logger
            );
        int gameThreadId = 0;
        string? gameThreadName = null;
        var inputEventApplied = new ManualResetEventSlim();
        var configApplied = new ManualResetEventSlim();

        runtime.Configure(
            () =>
            {
                threading.RequireRole(ThreadRole.Game);
                gameThreadId = Environment.CurrentManagedThreadId;
                gameThreadName = Thread.CurrentThread.Name;
                observations.Enqueue(("Initialize", threading.CurrentRole, gameThreadId));
            },
            input =>
            {
                threading.RequireRole(ThreadRole.Game);
                Assert.Equal(PlatformInputEventKind.KeyDown, input.Kind);
                Assert.Equal(KeyCode.W, input.Key);
                inputEventApplied.Set();
            },
            change =>
            {
                threading.RequireRole(ThreadRole.Game);
                Assert.Equal(WindowMode.Fullscreen, change.Mode);
                configApplied.Set();
            },
            () => threading.RequireRole(ThreadRole.Game)
            );

        try
        {
            runtime.Start();
            Assert.Equal(ThreadingLifecycleState.Starting, runtime.State);
            Assert.NotEqual(Environment.CurrentManagedThreadId, gameThreadId);

            using (threading.EnterRole(ThreadRole.Platform))
            {
                runtime.StartRuntime(new Vec2I<int>(1280, 720));
                Assert.True(runtime.PostInputEvent(new PlatformInputEvent(
                    PlatformInputEventKind.KeyDown,
                    Key: KeyCode.W
                    )
                )
                );
                Assert.True(runtime.PostWindowConfiguration(
                    new WindowSettingsChange { Mode = WindowMode.Fullscreen }
                    )
                );
            }

            Assert.True(ticked.Wait(TimeSpan.FromSeconds(5)));
            Assert.True(inputEventApplied.Wait(TimeSpan.FromSeconds(5)));
            Assert.True(configApplied.Wait(TimeSpan.FromSeconds(5)));
            Assert.True(framePrepared.Wait(TimeSpan.FromSeconds(5)));
            Assert.Equal(ThreadingLifecycleState.Running, runtime.State);

            FrameContextSnapshot? snapshot = runtime.LatestFrame;
            Assert.NotNull(snapshot);
            Assert.Equal((uint)1280, snapshot.Width);
            Assert.Equal((uint)720, snapshot.Height);
            // ═══ Use the DeltaTime captured directly from the first signalling FrameContext
            // ═══ to avoid a race where the game thread publishes a later frame before this
            // ═══ thread reads LatestFrame.
            Assert.Equal(
                time.FixedDeltaTime,
                recordingPreparer.CapturedFirstDeltaTime,
                precision: 3
                );
            Assert.All(observations, observation =>
            {
                    Assert.Equal(ThreadRole.Game, observation.Role);
                    Assert.Equal(gameThreadId, observation.ThreadId);
            }
            );
        }

        finally
        {
            threading.BeginShutdown();
            runtime.StopAndJoin();
            runtime.Dispose();
            threading.Dispose();
            inputEventApplied.Dispose();
            configApplied.Dispose();
        }

        Assert.Equal(ThreadingLifecycleState.Disposed, runtime.State);
        Assert.Equal("TKE Game Thread", gameThreadName);
    }

    [Fact]
    public void CancellationStopsGameRuntimeBeforeItCanAccessDisposedState()
    {
        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform))
        {
        }
        threading.Start();

        ILogger logger = new ConsoleLogger();
        var time = new TimeState();
        var lifecycle = new EngineLifecycle(logger);
        lifecycle.BindThreadingContext(threading);
        var context = new EngineContext(
            new EventBus(),
            time,
            time,
            time
            );
        var runtime = new GameThreadRuntime(
            threading,
            lifecycle,
            context,
            time,
            logger
            );
        int gameInitializations = 0;

        runtime.Configure(
            () => Interlocked.Increment(ref gameInitializations),
            _ => Assert.Fail("Input was dispatched after cancellation."),
            _ => Assert.Fail("Configuration was dispatched after cancellation."),
            () => threading.RequireRole(ThreadRole.Game)
            );

        runtime.Start();
        threading.BeginShutdown();
        runtime.StopAndJoin();
        runtime.Dispose();
        threading.Dispose();

        Assert.Equal(1, gameInitializations);
        Assert.Equal(ThreadingLifecycleState.Disposed, runtime.State);
    }

    private sealed class RecordingPreTick(
        IEngineThreadingContext                                        threading,
        ConcurrentQueue<(string Phase, ThreadRole Role, int ThreadId)> observations
        ) : IPreTickable
    {
        public void PreTick(double preDeltaTime)
            => Record("PreTick");

        private void Record(string phase)
            => observations.Enqueue((phase, threading.CurrentRole, Environment.CurrentManagedThreadId));
    }

    private sealed class RecordingTick(
        IEngineThreadingContext                                        threading,
        ConcurrentQueue<(string Phase, ThreadRole Role, int ThreadId)> observations,
        ManualResetEventSlim                                           ticked
        ) : ITickable
    {
        public void Tick(double deltaTime)
        {
            observations.Enqueue(("Tick", threading.CurrentRole, Environment.CurrentManagedThreadId));
            ticked.Set();
        }
    }

    private sealed class RecordingFixedTick(
        IEngineThreadingContext                                        threading,
        ConcurrentQueue<(string Phase, ThreadRole Role, int ThreadId)> observations
        ) : IFixedTickable
    {
        public void FixedTick(double fixedDeltaTime)
            => observations.Enqueue(("FixedTick", threading.CurrentRole, Environment.CurrentManagedThreadId));
    }

    private sealed class RecordingPostTick(
        IEngineThreadingContext                                        threading,
        ConcurrentQueue<(string Phase, ThreadRole Role, int ThreadId)> observations
        ) : IPostTickable
    {
        public void PostTick(double postDeltaTime)
            => observations.Enqueue(("PostTick", threading.CurrentRole, Environment.CurrentManagedThreadId));
    }

    private sealed class RecordingFramePreparer(
        IEngineThreadingContext                                        threading,
        ConcurrentQueue<(string Phase, ThreadRole Role, int ThreadId)> observations,
        ManualResetEventSlim                                           framePrepared
        ) : IGameFramePreparable
    {
        // ═══ Captured from the first FrameContext with UpdateSequence > 0 at signal time.
        // ═══ ManualResetEventSlim.Set() / Wait() provide the required acquire-release fence:
        // ═══ the test reads this field only after Wait() returns, guaranteeing visibility.
        private double _capturedFirstDeltaTime;
        private int    _firstFrameCaptured;
        public double CapturedFirstDeltaTime => _capturedFirstDeltaTime;

        public void PrepareFrame(FrameContext frameContext)
        {
            observations.Enqueue(("PrepareFrame", threading.CurrentRole, Environment.CurrentManagedThreadId));
            if (frameContext.UpdateSequence > 0 &&
                Interlocked.CompareExchange(
                    ref _firstFrameCaptured,
                    1,
                    0
                    ) == 0)
            {
                _capturedFirstDeltaTime = frameContext.DeltaTime;
                framePrepared.Set();
            }
        }
    }
}
