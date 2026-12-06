using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Infrastructure.Logger.Level;
using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Mesh;
using TKingEngine.API.Module.Mesh.Element;
using TKingEngine.API.Module.Mesh.Element.Format;
using TKingEngine.API.Module.Shader;
using TKingEngine.API.Module.Texture;
using TKingEngine.API.Module.Texture.Format;
using TKingEngine.Core.Threading;
using TKingEngine.Infrastructure.Logger;
using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Mathematics.Albredo;
using TKingEngine.Modules.Mesh.Domain;
using TKingEngine.Modules.Mesh.Layout;
using TKingEngine.Modules.Renderer.Manager;
using TKingEngine.Modules.Renderer.Submission;
using TKingEngine.Graphics.Pipeline;
using TKingEngine.Modules.Texture.Domain;
using TKingEngine.Test.Core.Microbenchmarks;
using Xunit;
using Xunit.Abstractions;

namespace TKingEngine.Test.Modules.Renderer.Microbenchmarks;

/// <summary>
///     CPU microbenchmarks for <see cref="RendererManager"/> and
///     <see cref="RenderFrame"/> operations.
///
///     Covers:
///     <list type="bullet">
///       <item>PrepareFrame with 0 submissions — empty-frame cost</item>
///       <item>Enqueue + PrepareFrame combined cycle — 1, 8, and 32 submissions</item>
///       <item>RenderFrame construction — direct allocation cost at varying sizes</item>
///     </list>
///
///     Threading: benchmarks run on the calling thread with <see cref="ThreadRole.Game"/>
///     entered, matching the production Game-thread ownership model.
/// </summary>
[Collection("Microbenchmarks")]
public sealed class RendererManagerBenchmarks : IDisposable
{
    private readonly ITestOutputHelper      _output;
    private readonly EngineThreadingContext _threading;
    private readonly RendererManager        _manager;
    private readonly IDisposable            _gameRole;

    private readonly FrameContext _frameContext;
    private readonly StubMesh     _mesh;
    private readonly StubMaterial _material;

    // Pre-built MeshData used by the mesh-data-capture factory.
    private readonly MeshData _meshData;

    // Pre-built submission array for RenderFrame construction benchmarks.
    private readonly RenderSubmission[] _submissions8;
    private readonly RenderSubmission[] _submissions32;

    public RendererManagerBenchmarks(ITestOutputHelper output)
    {
        _output = output;

        // Build a minimal MeshData — 1 vertex, packed float32 layout.
        // CreatePackedFloat32 stride = max(0+8, 8+12) = 20 bytes.
        var layout     = MeshVertexLayout.CreatePackedFloat32();
        var vertexData = new byte[layout.Stride]; // 1 vertex
        _meshData      = new MeshData("benchmark-mesh", vertexData, Array.Empty<byte>(), layout);

        // Build RenderSubmission arrays for direct RenderFrame construction benchmarks.
        var pipeline    = new GraphicsShaderPipelineDescription("engine://shaders/benchmark/stub.vert");
        var textures    = new Dictionary<string, TextureRenderData>(0, StringComparer.Ordinal);
        var singleSub   = new RenderSubmission(_meshData, pipeline, textures, default);
        _submissions8   = Enumerable.Repeat(singleSub, 8).ToArray();
        _submissions32  = Enumerable.Repeat(singleSub, 32).ToArray();

        // Threading context — Game role entered for all benchmark iterations.
        _threading = new EngineThreadingContext();
        _threading.Start();

        // Create the manager and wire minimal dependencies for PrepareFrame + Enqueue.
        _manager = new RendererManager(new NullLogger());
        _manager.AttachThreadingContext(_threading);
        _manager.AttachMeshDataCapture(_  => _meshData);
        // Required to satisfy the null-check in CaptureTextureSnapshots.
        // With an untextured material the lambda is never actually invoked.
        _manager.AttachTextureDataCapture(_ => null!);

        // Stubs reused across all Enqueue benchmark iterations.
        _mesh     = new StubMesh();
        _material = new StubMaterial();

        // Enter Game role before the measurement loop starts.
        _gameRole = _threading.EnterRole(ThreadRole.Game);

        // Warm the material-texture-snapshot cache so Enqueue measurements
        // reflect the steady-state (cache-hit) path, not first-use allocation.
        _manager.Enqueue(_mesh, _material, default);
        _manager.PrepareFrame(new FrameContext
            { UpdateSequence = 0, DeltaTime = 0.016, Width = 1920, Height = 1080 });

        _frameContext = new FrameContext
        {
            UpdateSequence = 1,
            DeltaTime      = 0.016,
            Alpha          = 0.5,
            Width          = 1920,
            Height         = 1080
        };
    }

    public void Dispose()
    {
        _gameRole.Dispose();
        _manager.Dispose();
        _threading.Dispose();
    }

    private void Report(string label, MicrobenchmarkHelper.ExecutionProfile profile)
        => _output.WriteLine($"{label}: {profile}");

    // ══════════════════════════════════════════════════════════════════════════════
    // PrepareFrame — 0 submissions
    // ══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Bench_PrepareFrame_0Submissions()
    {
        // No pending submissions: array copy is a no-op; only snapshot + Volatile.Write.
        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => _manager.PrepareFrame(_frameContext));

        Report("[PrepareFrame — 0 submissions]", profile);
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // Enqueue + PrepareFrame combined — steady-state Game-thread work per frame
    // ══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Bench_EnqueueAndPrepareFrame_1Submission()
    {
        var profile = MicrobenchmarkHelper.MeasureProfile(() =>
        {
            _manager.Enqueue(_mesh, _material, default);
            _manager.PrepareFrame(_frameContext);
        });

        Report("[Enqueue×1 + PrepareFrame — 1 submission, cached material]", profile);
    }

    [Fact]
    public void Bench_EnqueueAndPrepareFrame_8Submissions()
    {
        var profile = MicrobenchmarkHelper.MeasureProfile(() =>
        {
            for (int i = 0; i < 8; i++)
                _manager.Enqueue(_mesh, _material, default);
            _manager.PrepareFrame(_frameContext);
        });

        Report("[Enqueue×8 + PrepareFrame — 8 submissions, cached material]", profile);
    }

    [Fact]
    public void Bench_EnqueueAndPrepareFrame_32Submissions()
    {
        var profile = MicrobenchmarkHelper.MeasureProfile(() =>
        {
            for (int i = 0; i < 32; i++)
                _manager.Enqueue(_mesh, _material, default);
            _manager.PrepareFrame(_frameContext);
        });

        Report("[Enqueue×32 + PrepareFrame — 32 submissions, cached material]", profile);
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // RenderFrame construction — direct allocation cost (bypasses manager)
    // ══════════════════════════════════════════════════════════════════════════════

    [Fact]
    public void Bench_RenderFrame_New_0Submissions()
    {
        var snapshot    = FrameContextSnapshot.Capture(_frameContext);
        var submissions = Array.Empty<RenderSubmission>();

        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => _ = new RenderFrame(snapshot, submissions));

        Report("[new RenderFrame — 0 submissions]", profile);
    }

    [Fact]
    public void Bench_RenderFrame_New_8Submissions()
    {
        var snapshot = FrameContextSnapshot.Capture(_frameContext);

        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => _ = new RenderFrame(snapshot, _submissions8));

        Report("[new RenderFrame — 8 submissions]", profile);
    }

    [Fact]
    public void Bench_RenderFrame_New_32Submissions()
    {
        var snapshot = FrameContextSnapshot.Capture(_frameContext);

        var profile = MicrobenchmarkHelper.MeasureProfile(
            () => _ = new RenderFrame(snapshot, _submissions32));

        Report("[new RenderFrame — 32 submissions]", profile);
    }

    // ══════════════════════════════════════════════════════════════════════════════
    // HELPERS — minimal stubs required for Enqueue
    // ══════════════════════════════════════════════════════════════════════════════

    private sealed class NullLogger : LoggerBase
    {
        public override void Trace(LogCategory c, string ctx, string m) { }
        public override void Debug(LogCategory c, string ctx, string m) { }
        public override void Info(LogCategory c,  string ctx, string m) { }
        public override void Warn(LogCategory c,  string ctx, string m) { }
        public override void Error(LogCategory c, string ctx, string m) { }
        public override void Error(LogCategory c, string ctx, string m, Exception e) { }
        public override void Fatal(LogCategory c, string ctx, string m) { }
        public override void Fatal(LogCategory c, string ctx, string m, Exception e) { }
    }

    private sealed class StubMesh : IMesh
    {
        public string               Name       => "benchmark-mesh";
        public ReadOnlyMemory<byte> VertexData => Array.Empty<byte>();
        public ReadOnlyMemory<byte> IndexData  => Array.Empty<byte>();
        public uint                 VertexCount => 0;
        public uint                 IndexCount  => 0;
        public IMesh Create(string name, ReadOnlyMemory<byte> v, ReadOnlyMemory<byte> i)
            => throw new NotImplementedException();
        public IMesh Create(string name, ReadOnlyMemory<byte> v, ReadOnlyMemory<byte> i,
            params MeshVertexElement[] elements) => throw new NotImplementedException();
        public IMesh? Get(string name)  => throw new NotImplementedException();
        public bool Remove(string name) => throw new NotImplementedException();
    }

    private sealed class StubMaterial : IMaterial
    {
        private static readonly IShader _shader = new StubShader();
        private static readonly IReadOnlyDictionary<string, MaterialParameter> _params =
            new Dictionary<string, MaterialParameter>(0, StringComparer.Ordinal);
        private static readonly IReadOnlyDictionary<string, ITexture> _textures =
            new Dictionary<string, ITexture>(0, StringComparer.Ordinal);

        public string Name   => "benchmark-material";
        public IShader Shader => _shader;
        public IReadOnlyDictionary<string, MaterialParameter> Parameters => _params;
        public IReadOnlyDictionary<string, ITexture>          Textures   => _textures;

        public void SetParameter(string name, MaterialParameter value) { }
        public void SetTexture(string slot, ITexture texture)          { }
        public void SetTexture(string slot, ITexture texture, TextureFilter filter) { }
        public IMaterial Create(string name, IShader shader)   => throw new NotImplementedException();
        public IMaterial? Get(string name)                     => throw new NotImplementedException();
        public bool Remove(string name)                        => throw new NotImplementedException();
    }

    private sealed class StubShader : IShader
    {
        public string Path       => "engine://shaders/benchmark/stub.vert";
        public string EntryPoint => "main";
        public ShaderRegistrationResult<TKingEngine.API.Module.Shader.ShaderProgram> RegisterGraphicsProgram(TKingEngine.API.Module.Shader.GraphicsShaderProgramDefinition definition) => throw new NotSupportedException();
        public ShaderRegistrationResult<TKingEngine.API.Module.Shader.ShaderProgram> RegisterComputeProgram(TKingEngine.API.Module.Shader.ComputeShaderProgramDefinition definition) => throw new NotSupportedException();
        public bool TryGetProgram(TKingEngine.API.Module.Shader.ShaderProgramId id, out TKingEngine.API.Module.Shader.ShaderProgram program) { program = null!; return false; }
        public ShaderRegistrationResult<TKingEngine.API.Module.Shader.ShaderProgramVariant> RegisterVariant(TKingEngine.API.Module.Shader.ShaderProgramVariantDefinition definition) => throw new NotSupportedException();
        public bool TryGetVariant(TKingEngine.API.Module.Shader.ShaderProgramVariantId id, out TKingEngine.API.Module.Shader.ShaderProgramVariant variant) { variant = null!; return false; }
        public ShaderDiagnostics GetDiagnostics(ShaderResourceId resource) => ShaderDiagnostics.Empty;
    }
}
