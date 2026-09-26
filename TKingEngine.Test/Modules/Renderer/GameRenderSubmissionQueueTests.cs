using TKingEngine.Core.Threading;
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
    public void GameSubmissionsTransferToRenderOwnerThroughBoundedQueue()
    {
        using var threading = new EngineThreadingContext();
        using (threading.EnterRole(ThreadRole.Platform)) { }
        threading.Start();

        var queue = new GameRenderSubmissionQueue(threading, capacity: 1);
        var mesh = new MeshData(
            "triangle",
            new byte[20],
            ReadOnlyMemory<byte>.Empty,
            MeshVertexLayout.CreatePackedFloat32());
        var first = new RenderSubmission(
            mesh,
            "shaders/basic",
            new Dictionary<string, TKingEngine.Modules.Texture.Domain.TextureRenderData>(),
            Mat4x4<float>.Identity);
        var second = first with { ShaderPath = "shaders/other" };

        using (threading.EnterRole(ThreadRole.Game))
        {
            Assert.True(queue.TryWrite(first));
            Assert.False(queue.TryWrite(second));
            Assert.Throws<ThreadAffinityException>(() => queue.TryRead(out _));
        }

        using (threading.EnterRole(ThreadRole.Render))
        {
            Assert.True(queue.TryRead(out RenderSubmission? received));
            Assert.Same(first, received);
            Assert.False(queue.TryRead(out _));
        }

        queue.Complete();
        using (threading.EnterRole(ThreadRole.Game))
            Assert.False(queue.TryWrite(second));
    }
}
