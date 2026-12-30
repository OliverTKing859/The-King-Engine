using System.Text;

using Silk.NET.Shaderc;

using TKingEngine.Internal.Shader.Compiler;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

using ShadercApi = Silk.NET.Shaderc.Shaderc;

namespace TKingEngine.Infrastructure.ShaderCompiler.Shaderc;

/// <summary>
///     Shaderc implementation of the neutral shader compiler integration contract.
/// </summary>
internal unsafe sealed class ShadercShaderCompiler : IShaderCompiler
{
    private const string Language = "GLSL";
    private const string TargetApi = "Vulkan";
    private const string TargetFormat = "SPIR-V";

    private static readonly IReadOnlySet<ShaderStage> SupportedStages =
        new HashSet<ShaderStage>
        {
            ShaderStage.Vertex,
            ShaderStage.Fragment
        };

    private static readonly ShaderCompilerCapabilities CompilerCapabilities =
        new(
            new[] { new ShaderLanguageCapability(Language) },
            new[]
            {
                new ShaderCompilerTargetCapability(
                    Language,
                    LanguageVersion: null,
                    new ShaderCompilationTarget(TargetApi, TargetFormat),
                    SupportedStages,
                    new ShaderEntryPointCapability(
                        SupportsExplicitEntryPoint: true,
                        SupportsArbitraryNames: true,
                        RequiresExplicitEntryPoint: true
                        ),
                     new HashSet<ShaderCompilerOptionKind> { ShaderCompilerOptionKind.Defines }
                    )
            }
            );

    public ShaderCompilerDescriptor Descriptor
    {
        get
        {
            bool available;
            string? message = null;

            try
            {
                _ = ShadercApi.GetApi();
                available = true;
            }

            catch (Exception exception)
            {
                available = false;
                message = exception.Message;
            }

            return new ShaderCompilerDescriptor(
                new ShaderCompilerIdentity(
                    new ShaderCompilerId("shaderc"),
                    "Shaderc",
                    "Shaderc via Silk.NET",
                    typeof(ShadercShaderCompiler).Assembly.GetName().Version?.ToString() ?? "unknown"
                    ),
                available,
                message
                );
        }
    }

    public ShaderCompilerCapabilities Capabilities => CompilerCapabilities;

    public ShaderCompilationResult Compile(
        IShaderCompilationRequest request,
        CancellationToken         cancellationToken = default
        )
    {
        ArgumentNullException.ThrowIfNull(request);

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            ShaderCapabilityAssessment assessment = Capabilities.Assess(request);
            if (!assessment.IsSupported)
            {
                return ShaderCompilationResult.Unsupported(
                    assessment.Issues.Select(static issue => new ShaderCompilationDiagnostic(
                        ShaderCompilationDiagnosticSeverity.Error,
                        issue.Message,
                        Code: issue.Kind.ToString(),
                        Context: issue.Capability,
                        Origin: ShaderDiagnosticOrigin.Capability
                        )
                    ),
                    request.Id
                    );
            }

            IShaderSourceUnit sourceUnit = request.SourceUnit
                ?? throw new InvalidOperationException(
                    "The compilation request has no source unit."
                    );

            // A compiler/options pair is deliberately owned by this invocation.
            // Shaderc does not provide a portable managed thread-safety contract for
            // sharing these native handles, so worker jobs never share compiler state.
            ShadercApi shaderc = ShadercApi.GetApi();
            Compiler* compiler = null;
            CompileOptions* options = null;
            CompilationResult* result = null;
            try
            {
                compiler = shaderc.CompilerInitialize();
                if (compiler is null)
                    return Failure(
                        request,
                        "Shaderc compiler initialization failed.",
                        "CompilerInitialize"
                        );

                options = shaderc.CompileOptionsInitialize();
                if (options is null)
                    return Failure(
                        request,
                        "Shaderc compile options initialization failed.",
                        "CompileOptionsInitialize"
                        );

                shaderc.CompileOptionsSetSourceLanguage(options, SourceLanguage.Glsl);
                foreach ((string name, string value) in request.Options.Defines)
                {
                    shaderc.CompileOptionsAddMacroDefinition(
                        options,
                        name,
                        (nuint)Encoding.UTF8.GetByteCount(name),
                        value,
                        (nuint)Encoding.UTF8.GetByteCount(value)
                        );
                }
                cancellationToken.ThrowIfCancellationRequested();

                result = shaderc.CompileIntoSpv(
                    compiler,
                    sourceUnit.Content,
                    (nuint)Encoding.UTF8.GetByteCount(sourceUnit.Content),
                    ToShaderKind(request.Stage),
                    sourceUnit.SourceAsset.Value,
                    request.EntryPoint,
                    options
                    );

                if (result is null)
                {
                    return Failure(
                        request,
                        "Shaderc returned no compilation result.",
                        "CompileIntoSpv"
                        );
                }

                CompilationStatus status = shaderc.ResultGetCompilationStatus(result);
                if (status != CompilationStatus.Success)
                {
                    string diagnostic = shaderc.ResultGetErrorMessageS(result)
                        ?? "Unknown Shaderc compilation error.";

                    return Failure(
                        request,
                        diagnostic,
                        status.ToString()
                        );
                }

                nuint length = shaderc.ResultGetLength(result);
                byte* bytes = shaderc.ResultGetBytes(result);
                byte[] bytecode = new ReadOnlySpan<byte>(bytes, checked((int)length)).ToArray();

                // The Shader Module replaces this transport identity during artifact
                // finalization. Request IDs must never become persistent artifact IDs.
                var artifact = new ShaderArtifact(
                    new ShaderArtifactId("compiler-output"),
                    request.Id,
                    request.Stage,
                    request.EntryPoint,
                    new ShaderArtifactFormat(TargetFormat),
                    bytecode
                    );

                return ShaderCompilationResult.Success(artifact);
            }

            finally
            {
                if (result is not null)
                    shaderc.ResultRelease(result);

                if (options is not null)
                    shaderc.CompileOptionsRelease(options);
                if (compiler is not null)
                    shaderc.CompilerRelease(compiler);
            }
        }

        catch (OperationCanceledException)
        {
            throw;
        }

        catch (Exception exception)
        {
            return ShaderCompilationResult.Failure(
                new[]
                {
                    new ShaderCompilationDiagnostic(
                        ShaderCompilationDiagnosticSeverity.Error,
                        exception.Message,
                        Code: exception.GetType().Name,
                        Context: "Shaderc"
                        )
                }
                );
        }
    }

    private static ShaderCompilationResult Failure(
        IShaderCompilationRequest request,
        string                    message,
        string                    code
        )
        => ShaderCompilationResult.Failure(
            new[]
            {
                new ShaderCompilationDiagnostic(
                    ShaderCompilationDiagnosticSeverity.Error,
                    $"Shader compilation failed for '{request.SourceUnit?.SourceAsset.Value ?? request.Source.Value}'. {message}",
                    SourceName: request.SourceUnit?.SourceAsset.Value,
                    Code: code,
                    Context: "Shaderc"
                    )
            }
            );

    private static ShaderKind ToShaderKind(ShaderStage stage)
        => stage switch
        {
            ShaderStage.Vertex   => ShaderKind.VertexShader,
            ShaderStage.Fragment => ShaderKind.FragmentShader,
            _ => throw new NotSupportedException(
                $"Shaderc compilation for stage '{stage}' is not configured."
                )
        };
}
