using TKingEngine.Core.Threading;
using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Mathematics.Albredo;
using TKingEngine.Modules.Mesh.Domain;
using TKingEngine.Modules.Mesh.Layout;
using TKingEngine.Modules.Renderer.Manager;
using TKingEngine.Modules.Renderer.Submission;
using Xunit;

namespace TKingEngine.Test.Modules.Renderer;

public sealed class GameRenderSubmissionQueueTests
{
    [Fact]
    public void CompleteRenderFrameTransfersAsOneOwnedUnit()
    {
        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform)) { }
        threading.Start();

        var mesh = new MeshData(
            "triangle",
            new byte[20],
            ReadOnlyMemory<byte>.Empty,
            MeshVertexLayout.CreatePackedFloat32());
        var submission = new RenderSubmission(
            mesh,
            "shaders/basic",
            new Dictionary<string, TKingEngine.Modules.Texture.Domain.TextureRenderData>(),
            Mat4x4<float>.Identity,
            7);
        var frame = new RenderFrame(
            FrameContextSnapshot.Capture(new FrameContext { FrameId = 7 }),
            [submission]);
        var secondFrame = new RenderFrame(
            FrameContextSnapshot.Capture(new FrameContext { FrameId = 8 }),
            []);
        var queue = new RenderFrameQueue(threading, capacity: 1);

        using (threading.EnterRole(ThreadRole.Game))
        {
            Assert.Equal(FrameQueueWriteResult.Accepted, queue.TryWrite(frame));
            Assert.Equal(FrameQueueWriteResult.Full, queue.TryWrite(secondFrame));
        }

        using (threading.EnterRole(ThreadRole.Render))
        {
            Assert.True(queue.TryRead(out RenderFrame? received));
            Assert.Same(frame, received);
            Assert.Equal(7UL, received!.FrameId);
            Assert.Single(received.Submissions);
            Assert.Equal(7UL, received.Submissions[0].FrameId);
            Assert.False(queue.TryRead(out _));
        }

        queue.Complete();
        using (threading.EnterRole(ThreadRole.Game))
            Assert.Equal(FrameQueueWriteResult.Stopping, queue.TryWrite(secondFrame));
    }
}
