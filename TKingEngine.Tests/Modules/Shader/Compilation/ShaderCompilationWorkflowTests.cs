using Xunit;

using TKingEngine.Internal.Shader.Compiler;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Modules.Shader.Compilation.Registry;
using TKingEngine.Modules.Shader.Compilation.Resolver;
using TKingEngine.Modules.Shader.Compilation.Service;
using TKingEngine.Modules.Shader.Compilation.Validator.Request;

namespace TKingEngine.Tests.Modules.Shader.Compilation;

public sealed class ShaderCompilationWorkflowTests
{
    [Fact]
    public void Workflow_RejectsRawSourceBeforeCompilerExecution()
    {
        var compiler = new RecordingCompiler();
        ShaderCompilationService service = CreateService(compiler);
        ShaderCompilationRequest request = CreateRequest(ShaderSourceUnitKind.Raw);

        ShaderCompilationResult result = service.Compile(request);

        Assert.Equal(ShaderCompilationStatus.Invalid, result.Status);
        Assert.Null(result.Artifact);
        Assert.Equal(0, compiler.CompileCount);
        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Code == "UnprocessedSource");
    }

    [Fact]
    public void Workflow_SelectsFirstCompatibleCompilerInRegistrationOrder()
    {
        var incompatible = new RecordingCompiler("incompatible", ShaderStage.Fragment);
        var compatible = new RecordingCompiler("compatible", ShaderStage.Vertex);
        ShaderCompilationService service = CreateService(incompatible, compatible);

        ShaderCompilationResult result = service.Compile(CreateRequest(ShaderSourceUnitKind.Processed));

        Assert.Equal(ShaderCompilationStatus.Succeeded, result.Status);
        Assert.Equal("compatible", result.Compiler?.Id.Value);
        Assert.Equal(0, incompatible.CompileCount);
        Assert.Equal(1, compatible.CompileCount);
    }

    [Fact]
    public void Workflow_ReturnsUnsupportedWhenNoCompilerMatches()
    {
        var compiler = new RecordingCompiler("fragment-only", ShaderStage.Fragment);
        ShaderCompilationResult result = CreateService(compiler)
            .Compile(CreateRequest(ShaderSourceUnitKind.Processed));

        Assert.Equal(ShaderCompilationStatus.Unsupported, result.Status);
        Assert.Null(result.Artifact);
        Assert.Contains(result.Diagnostics, diagnostic =>
            diagnostic.Origin == ShaderDiagnosticOrigin.Capability
        );
        Assert.Equal(0, compiler.CompileCount);
    }

    [Fact]
    public void Workflow_ReturnsCancelledBeforeCompilerExecution()
    {
        var compiler = new RecordingCompiler("compiler", ShaderStage.Vertex);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        ShaderCompilationResult result = CreateService(compiler)
            .Compile(CreateRequest(ShaderSourceUnitKind.Processed), cancellation.Token);

        Assert.Equal(ShaderCompilationStatus.Cancelled, result.Status);
        Assert.Null(result.Artifact);
        Assert.Equal(0, compiler.CompileCount);
        Assert.Contains(result.Diagnostics, diagnostic =>
            diagnostic.Origin == ShaderDiagnosticOrigin.Cancellation
        );
    }

    [Fact]
    public void Workflow_ConvertsCompilerCancellationToCancelledResult()
    {
        var compiler = new RecordingCompiler(
            "compiler",
            ShaderStage.Vertex,
            cancel: true
            );

        ShaderCompilationResult result = CreateService(compiler)
            .Compile(CreateRequest(ShaderSourceUnitKind.Processed));

        Assert.Equal(ShaderCompilationStatus.Cancelled, result.Status);
        Assert.Null(result.Artifact);
    }

    private static ShaderCompilationService CreateService(params RecordingCompiler[] compilers)
        => new(
            new ShaderCompilationRequestValidator(),
            new ShaderCompilerResolver(new ShaderCompilerRegistry(compilers))
            );

    private static ShaderCompilationRequest CreateRequest(ShaderSourceUnitKind kind)
    {
        var asset = new ShaderSourceAsset(
            new ShaderSourceAssetId("game://shaders/test.vert"),
            "game://shaders/test.vert",
            "GLSL",
            "game"
            );
        var source = new ShaderSourceUnit(
            new ShaderSourceUnitId($"{kind}:test"),
            asset.Id,
            "GLSL",
            "void main(){}",
            format: "GLSL",
            declaredStage: ShaderStage.Vertex,
            kind: kind
            );

        return new ShaderCompilationRequest(
            new ShaderCompilationRequestId($"request:{kind}"),
            source,
            ShaderStage.Vertex,
            "main",
            new ShaderCompilationTarget("Vulkan", "SPIR-V")
            );
    }

    private sealed class RecordingCompiler : IShaderCompiler
    {
        private readonly ShaderStage _stage;
        private readonly bool        _cancel;

        public ShaderCompilerDescriptor Descriptor { get; }

        public ShaderCompilerCapabilities Capabilities => new(
            new[] { new ShaderLanguageCapability("GLSL") },
            new[]
            {
                new ShaderCompilerTargetCapability(
                    "GLSL",
                    null,
                    new ShaderCompilationTarget("Vulkan", "SPIR-V"),
                    new HashSet<ShaderStage> { _stage },
                    new ShaderEntryPointCapability(
                        true,
                        true,
                        true
                        ),
                    new HashSet<ShaderCompilerOptionKind>()
                    )
            }
            );

        public int CompileCount { get; private set; }

        public RecordingCompiler(
            string      id = "compiler",
            ShaderStage stage = ShaderStage.Vertex,
            bool        cancel = false
            )
        {
            Descriptor = new ShaderCompilerDescriptor(
                new ShaderCompilerIdentity(
                    new ShaderCompilerId(id),
                    id,
                    "Test",
                    "1.0"
                    ),
                true
                );
            _stage     = stage;
            _cancel    = cancel;
        }

        public ShaderCompilationResult Compile(
            IShaderCompilationRequest request,
            CancellationToken         cancellationToken = default
            )
        {
            CompileCount++;
            if (_cancel)
                throw new OperationCanceledException(cancellationToken);

            return ShaderCompilationResult.Success(
                new ShaderArtifact(
                    new ShaderArtifactId($"artifact:{request.Id}"),
                    request.Id,
                    request.Stage,
                    request.EntryPoint,
                    new ShaderArtifactFormat("test-format"),
                    new byte[] { 1, 2, 3 }
                    )
                );
        }
    }
}
