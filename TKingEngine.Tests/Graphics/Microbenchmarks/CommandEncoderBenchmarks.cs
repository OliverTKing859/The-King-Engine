using TKingEngine.Neutral.Graphics.Buffer;
using TKingEngine.Neutral.Graphics.Commands;
using TKingEngine.Neutral.Graphics.Commands.Draw;
using TKingEngine.Neutral.Graphics.Commands.Encoder;
using TKingEngine.Neutral.Graphics.Device;
using TKingEngine.Neutral.Graphics.Image;
using TKingEngine.Neutral.Graphics.Presentation;
using TKingEngine.Neutral.Graphics.Primitives;
using TKingEngine.Neutral.Graphics.Sampler;
using TKingEngine.Neutral.Graphics.Transfer;
using TKingEngine.Tests.Core.Microbenchmarks;
using Xunit;
using Xunit.Abstractions;

namespace TKingEngine.Tests.Graphics.Microbenchmarks;

/// <summary>
///     CPU microbenchmarks for <see cref="RecordingGraphicsCommandEncoder"/> and
///     <see cref="TKingEngine.Neutral.Graphics.Commands.Encoder.Render.RecordingGraphicsRenderEncoder"/>.
///
///     Measures: lifecycle overhead, draw recording throughput at varying command
///     counts, and submission snapshot allocation at Finish time.
///     GPU execution is not measured in this phase.
/// </summary>
[Collection("Microbenchmarks")]
public sealed class CommandEncoderBenchmarks
{
    private readonly ITestOutputHelper _output;
    private readonly StubDevice        _device;
    private readonly StubPresenter     _presenter;

    public CommandEncoderBenchmarks(ITestOutputHelper output)
    {
        _output    = output;
        _device    = new StubDevice();
        _presenter = new StubPresenter();
    }

    private void Report(string label, MicrobenchmarkHelper.ExecutionProfile profile)
        => _output.WriteLine($"{label}: {profile}");

    private RecordingGraphicsCommandEncoder CreateEncoder() => new(_device);

    // ══════════════════════════════════════════════════════════════════════════════
    // Finish — empty recording (no render sections opened)
    // ══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Bench_Finish_Empty()
    {
        var profile = MicrobenchmarkHelper.MeasureProfile(() =>
        {
            using var encoder = CreateEncoder();
            encoder.Finish(1);
        });

        Report("[Finish — 0 commands]", profile);
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // BeginRender + Dispose — single render section lifecycle
    // ══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Bench_BeginRender_Dispose()
    {
        var profile = MicrobenchmarkHelper.MeasureProfile(() =>
        {
            using var encoder = CreateEncoder();
            var render = encoder.BeginRender(_presenter);
            render.Dispose();
        });

        Report("[BeginRender + Dispose — no draws]", profile);
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // Full encode cycle: BeginRender → N×Draw → Dispose render → Finish
    // ══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Bench_FullCycle_8Draws()
    {
        var cmd = MakeDrawCommand();

        var profile = MicrobenchmarkHelper.MeasureProfile(() =>
        {
            using var encoder = CreateEncoder();
            using var render  = encoder.BeginRender(_presenter);
            for (int i = 0; i < 8; i++)
                render.Draw(cmd);
            render.Dispose();
            encoder.Finish(1);
        });

        Report("[Full cycle — 8 draw commands]", profile);
    }

    [Fact]
    public void Bench_FullCycle_32Draws()
    {
        var cmd = MakeDrawCommand();

        var profile = MicrobenchmarkHelper.MeasureProfile(() =>
        {
            using var encoder = CreateEncoder();
            using var render  = encoder.BeginRender(_presenter);
            for (int i = 0; i < 32; i++)
                render.Draw(cmd);
            render.Dispose();
            encoder.Finish(1);
        });

        Report("[Full cycle — 32 draw commands]", profile);
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // Finish-only with pre-recorded draws — isolates the snapshot creation cost
    // ══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Bench_Finish_After8Draws()
    {
        var cmd = MakeDrawCommand();

        // Setup: record 8 draws per iteration before measuring Finish.
        // The encoder is recreated per iteration inside the action to get a clean recording.
        var profile = MicrobenchmarkHelper.MeasureProfile(() =>
        {
            using var encoder = CreateEncoder();
            using var render  = encoder.BeginRender(_presenter);
            for (int i = 0; i < 8; i++)
                render.Draw(cmd);
            render.Dispose();
            encoder.Finish(1); // creates GraphicsSubmission with 2 ToArray() snapshots
        });

        Report("[Finish after 8 draws — GraphicsSubmission snapshot]", profile);
    }

    [Fact]
    public void Bench_Finish_After32Draws()
    {
        var cmd = MakeDrawCommand();

        var profile = MicrobenchmarkHelper.MeasureProfile(() =>
        {
            using var encoder = CreateEncoder();
            using var render  = encoder.BeginRender(_presenter);
            for (int i = 0; i < 32; i++)
                render.Draw(cmd);
            render.Dispose();
            encoder.Finish(1);
        });

        Report("[Finish after 32 draws — GraphicsSubmission snapshot]", profile);
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // Individual Draw recording — isolates per-command cost
    // ══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Bench_Draw_SingleCommand()
    {
        var cmd = MakeDrawCommand();

        // Keep the encoder and render encoder alive for the full benchmark duration.
        // Measure only the Draw call itself.
        using var encoder = CreateEncoder();
        using var render  = encoder.BeginRender(_presenter);

        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => render.Draw(cmd));

        Report("[render.Draw — single command per iteration]", profile);
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // HELPERS
    // ══════════════════════════════════════════════════════════════════════════════

    private static GraphicsDrawCommand MakeDrawCommand()
        => new(
            VertexCount: 36,
            IndexCount:  0,
            Geometry:    null!,
            Resources:   null,
            Pipeline:    new TKingEngine.Neutral.Graphics.Pipeline.GraphicsShaderPipelineDescription(
                             "engine://shaders/benchmark/stub.vert"),
            Model:       default,
            View:        default,
            Projection:  default);

    private sealed class StubDevice : GraphicsDevice
    {
        public override GraphicsAdapter      Adapter      => new() { Name = "Benchmark Stub" };
        public override GraphicsCapabilities Capabilities => new();

        public override GraphicsBuffer CreateBuffer(GraphicsBufferDescriptor d) =>
            throw new NotImplementedException();
        public override GraphicsBuffer CreateBuffer(GraphicsBufferDescriptor d, ReadOnlySpan<byte> data) =>
            throw new NotImplementedException();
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
        public override void Resize(GraphicsExtent2D extent)       { }
        public override void Present(TKingEngine.Neutral.Graphics.Commands.Submission.GraphicsSubmission s) { }
        public override void Dispose()                             { }
    }
}
