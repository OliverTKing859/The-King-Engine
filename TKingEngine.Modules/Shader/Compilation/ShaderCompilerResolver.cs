using TKingEngine.Internal.Shader.Compiler;
using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Modules.Shader.Compilation;

internal interface IShaderCompilerResolver
{
    ShaderCompilerResolution Resolve(IShaderCompilationRequest request);
}

internal sealed class ShaderCompilerResolution
{
    // ════════════════════════════════════════════════════════════════════════════════
    // PROPERTIES
    // ════════════════════════════════════════════════════════════════════════════════
    public IShaderCompiler? Compiler { get; }

    public IReadOnlyList<ShaderDiagnostic> Diagnostics { get; }

    public bool Succeeded => Compiler is not null;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderCompilerResolution(
        IShaderCompiler? compiler,
        IEnumerable<ShaderDiagnostic> diagnostics)
    {
        Compiler = compiler;
        Diagnostics = diagnostics.ToArray();
    }
}

internal sealed class ShaderCompilerResolver : IShaderCompilerResolver
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly IShaderCompilerRegistry _registry;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderCompilerResolver(IShaderCompilerRegistry registry)
        => _registry = registry ?? throw new ArgumentNullException(nameof(registry));

    // ════════════════════════════════════════════════════════════════════════════════
    // RESOLUTION
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderCompilerResolution Resolve(IShaderCompilationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var diagnostics = new List<ShaderDiagnostic>();
        foreach (IShaderCompiler compiler in _registry.Compilers)
        {
            ShaderCompilerDescriptor descriptor = compiler.Descriptor;
            string compilerId = descriptor.Identity.Id.Value;

            if (!descriptor.IsAvailable)
            {
                diagnostics.Add(new ShaderDiagnostic(
                    ShaderDiagnosticSeverity.Info,
                    descriptor.AvailabilityMessage
                        ?? $"Compiler '{compilerId}' is not available.",
                    Code: "CompilerUnavailable",
                    Context: compilerId,
                    Origin: ShaderDiagnosticOrigin.Capability
                ));
                continue;
            }

            ShaderCapabilityAssessment assessment = compiler.Capabilities.Assess(request);
            if (assessment.IsSupported)
                return new ShaderCompilerResolution(compiler, diagnostics);

            diagnostics.AddRange(assessment.Issues.Select(issue => new ShaderDiagnostic(
                ShaderDiagnosticSeverity.Info,
                issue.Message,
                Code: issue.Kind.ToString(),
                Context: $"{compilerId}:{issue.Capability}",
                Origin: ShaderDiagnosticOrigin.Capability
            )));
        }

        if (_registry.Compilers.Count == 0)
        {
            diagnostics.Add(new ShaderDiagnostic(
                ShaderDiagnosticSeverity.Error,
                "No shader compiler is registered.",
                Code: "NoCompilerRegistered",
                Origin: ShaderDiagnosticOrigin.Capability
            ));
        }
        else if (!diagnostics.Any(static diagnostic => diagnostic.Severity == ShaderDiagnosticSeverity.Error))
        {
            diagnostics.Add(new ShaderDiagnostic(
                ShaderDiagnosticSeverity.Error,
                "No registered shader compiler supports the compilation request.",
                Code: "UnsupportedRequest",
                Origin: ShaderDiagnosticOrigin.Capability
            ));
        }

        return new ShaderCompilerResolution(null, diagnostics);
    }
}
