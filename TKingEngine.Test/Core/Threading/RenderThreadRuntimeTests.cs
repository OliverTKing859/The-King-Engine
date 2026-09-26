using System.Collections.Concurrent;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Core.Context;
using TKingEngine.Core.Events;
using TKingEngine.Core.Lifecycle;
using TKingEngine.Core.Loop;
using TKingEngine.Core.Threading;
using TKingEngine.Infrastructure.Logger.Console;
using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Modules.Time.State;
using Xunit;

namespace TKingEngine.Test.Core.Threading;

public sealed class RenderThreadRuntimeTests
{
    [Fact]
    public void RenderWorkAndRenderDisposalRunOnPhysicalRenderRole()
    {
        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform)) { }
        threading.Start();

        ILogger logger = new ConsoleLogger();
        var lifecycle = new EngineLifecycle(logger);
        lifecycle.BindThreadingContext(threading);
        lifecycle.RegisterRenderInitializable(new RecordingRenderInitializer(threading));
        using var rendered = new ManualResetEventSlim();
        var observations = new ConcurrentQueue<(string Phase, ThreadRole Role, int ThreadId)>();
        lifecycle.RegisterRender(new RecordingRenderable(threading, observations, rendered));

        var runtime = new RenderThreadRuntime(threading, lifecycle, logger);
        using var presentationApplied = new ManualResetEventSlim();
        int renderThreadId = 0;
        int disposedThreadId = 0;
        int presentationCount = 0;
        string? renderThreadName = null;
        runtime.BindPresentationHandler(change =>
        {
            threading.RequireRole(ThreadRole.Render);
            renderThreadName = Thread.CurrentThread.Name;
            Assert.Equal((ulong)7, change.Generation);
            Interlocked.Increment(ref presentationCount);
            presentationApplied.Set();
        });
        runtime.Configure(() =>
        {
            threading.RequireRole(ThreadRole.Render);
            disposedThreadId = Environment.CurrentManagedThreadId;
        });

        var time = new TimeState();
        FrameContext frame = new()
        {
            FrameId = 1,
            Width = 1280,
            Height = 720
        };
        FrameContextSnapshot snapshot = FrameContextSnapshot.Capture(frame);

        try
        {
            runtime.Start();
            using (threading.EnterRole(ThreadRole.Platform))
            {
                runtime.StartRuntime();
                Assert.Equal(RenderMessageWriteResult.Accepted, runtime.PostPresentationChange(new RenderPresentationChange(
                    new(1280, 720),
                    false,
                    7)));
                Assert.Equal(RenderMessageWriteResult.Accepted, runtime.PostPresentationChange(new RenderPresentationChange(
                    new(640, 480),
                    false,
                    6)));
                Assert.Equal(RenderMessageWriteResult.Accepted, runtime.PostFrame(snapshot));
            }

            Assert.True(presentationApplied.Wait(TimeSpan.FromSeconds(5)));
            Assert.True(rendered.Wait(TimeSpan.FromSeconds(5)));
            renderThreadId = observations.First().ThreadId;
            Assert.All(observations, observation =>
            {
                Assert.Equal(ThreadRole.Render, observation.Role);
                Assert.Equal(renderThreadId, observation.ThreadId);
            });
        }
        finally
        {
            threading.BeginShutdown();
            runtime.StopAndJoin();
            runtime.Dispose();
            threading.Dispose();
        }

        Assert.Equal(renderThreadId, disposedThreadId);
        Assert.Equal(1, presentationCount);
        Assert.Equal("TKE Render Thread", renderThreadName);
        Assert.Equal(ThreadingLifecycleState.Disposed, runtime.State);
    }

    private sealed class RecordingRenderInitializer(IEngineThreadingContext threading) : IInitializable
    {
        public void Initialize()
            => threading.RequireRole(ThreadRole.Render);
    }

    private sealed class RecordingRenderable(
        IEngineThreadingContext threading,
        ConcurrentQueue<(string Phase, ThreadRole Role, int ThreadId)> observations,
        ManualResetEventSlim rendered) : IRenderable
    {
        public void Render(FrameContext frameContext)
        {
            threading.RequireRole(ThreadRole.Render);
            observations.Enqueue(("Render", threading.CurrentRole, Environment.CurrentManagedThreadId));
            rendered.Set();
        }
    }
}
