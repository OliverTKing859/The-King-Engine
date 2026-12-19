using TKingEngine.Neutral.Graphics.Buffer;
using TKingEngine.Neutral.Graphics.Commands;
using TKingEngine.Neutral.Graphics.Commands.Encoder;
using TKingEngine.Neutral.Graphics.Commands.Submission;
using TKingEngine.Neutral.Graphics.Device;
using TKingEngine.Neutral.Graphics.Image;
using TKingEngine.Neutral.Graphics.Presentation;
using TKingEngine.Neutral.Graphics.Primitives;
using TKingEngine.Neutral.Graphics.Sampler;
using TKingEngine.Neutral.Graphics.Transfer;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Mesh.Data;
using TKingEngine.Internal.Texture.Data;
using TKingEngine.Internal.Shader.Binary;
using TKingEngine.Modules.Graphics.Contracts;

namespace TKingEngine.Test.Modules.Renderer.Microbenchmarks;

/// <summary>
///     Minimal stub IGraphicsManager for use in Render thread integration tests.
///     Does not perform GPU operations. Immediately invokes the frame-completion
///     callback in Submit() to prevent RendererManager._inFlightFrames from growing.
/// </summary>
/// <remarks>
///     SYNTHETIC: This stub eliminates GPU work from render timing measurements.
///     Timing results using this stub reflect thread scheduling, synchronization,
///     and RendererManager logic only — not Vulkan command encoding or GPU execution.
/// </remarks>
internal sealed class StubGraphicsManager : IGraphicsManager
{
    public bool RequiresRenderDisposal => false;
    private Action<ulong>? _completionHandler;
    private readonly StubDevice    _device    = new();
    private readonly StubPresenter _presenter = new();

    public void BindThreadingContext(IEngineThreadingContext threading) { }
    public void BindFrameCompletionHandler(Action<ulong> handler) => _completionHandler = handler;

    public GraphicsDevice?    TryGetDevice()    => null;      // overlay disabled
    public GraphicsPresenter? TryGetPresenter() => _presenter;
    public GraphicsCommandEncoder CreateCommandEncoder() => new RecordingGraphicsCommandEncoder(_device);

    public void Submit(GraphicsSubmission submission)
        => _completionHandler?.Invoke(submission.FrameId); // immediate retirement

    public void Initialize()   { }
    public void Dispose()      { }
    public void ReleaseResourceBindings()   { }
    public void Resize(GraphicsExtent2D extent) { }
    public void RequestPipelineInvalidation(string vertexShaderLogicalPath) { }

    // ── Nested stubs ──────────────────────────────────────────────────────

    private sealed class StubDevice : GraphicsDevice
    {
        public override GraphicsAdapter      Adapter      => new() { Name = "Pipeline Stub" };
        public override GraphicsCapabilities Capabilities => new();
        public override GraphicsBuffer CreateBuffer(GraphicsBufferDescriptor d)
            => throw new NotImplementedException();
        public override GraphicsBuffer CreateBuffer(GraphicsBufferDescriptor d, ReadOnlySpan<byte> data)
            => throw new NotImplementedException();
        public override GraphicsImage        CreateImage(GraphicsImageDescriptor d)         => throw new NotImplementedException();
        public override GraphicsImage        CreateImage(GraphicsImageDescriptor d, ReadOnlySpan<byte> data) => throw new NotImplementedException();
        public override GraphicsImageView    CreateImageView(GraphicsImage image, GraphicsImageViewDescriptor d) => throw new NotImplementedException();
        public override GraphicsSampler      CreateSampler(GraphicsSamplerDescriptor d)     => throw new NotImplementedException();
        public override GraphicsCommandEncoder CreateCommandEncoder()                       => throw new NotImplementedException();
        public override GraphicsTransferBatch  CreateTransferBatch()                       => throw new NotImplementedException();
        public override GraphicsTransferFence  CreateQueueFence()                          => throw new NotImplementedException();
        public override void WriteBuffer(GraphicsBuffer buffer, ReadOnlySpan<byte> data)   => throw new NotImplementedException();
        public override void WaitIdle() { }
        public override void Dispose()  { }
    }

    private sealed class StubPresenter : GraphicsPresenter
    {
        public override GraphicsDevice   Device  => throw new NotImplementedException();
        public override GraphicsSurface  Surface => throw new NotImplementedException();
        public override GraphicsExtent2D Extent  => new(0, 0);
        public override void Resize(GraphicsExtent2D extent) { }
        public override void Present(GraphicsSubmission submission) { }
        public override void Dispose() { }
    }
}
