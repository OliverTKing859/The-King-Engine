using TKingEngine.Internal.Shader.Compiler;
using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Modules.Shader.Compilation;

internal interface IShaderCompilationService
{
    ShaderCompilationResult Compile(
        IShaderCompilationRequest request,
        CancellationToken         cancellationToken = default
    );
}

internal sealed class ShaderCompilationService : IShaderCompilationService
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly IShaderCompilationRequestValidator _validator;
    private readonly IShaderCompilerResolver _resolver;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderCompilationService(
        IShaderCompilationRequestValidator validator,
        IShaderCompilerResolver resolver
        )
    {
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        _resolver  = resolver  ?? throw new ArgumentNullException(nameof(resolver));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // COMPILATION
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderCompilationResult Compile(
        IShaderCompilationRequest request,
        CancellationToken         cancellationToken = default
        )
    {
        ArgumentNullException.ThrowIfNull(request);

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            ShaderCompilationValidationResult validation = _validator.Validate(request);

            if (!validation.IsValid)
                return ShaderCompilationResult.Invalid(validation.Diagnostics, request.Id);

            cancellationToken.ThrowIfCancellationRequested();

            ShaderCompilerResolution resolution = _resolver.Resolve(request);

            if (!resolution.Succeeded || resolution.Compiler is null)
                return ShaderCompilationResult.Unsupported(resolution.Diagnostics, request.Id);

            cancellationToken.ThrowIfCancellationRequested();

            IShaderCompiler compiler = resolution.Compiler;

            ShaderCompilationResult execution = compiler.Compile(request, cancellationToken);

            return execution.WithContext(request.Id, compiler.Descriptor.Identity);
        }

        catch (OperationCanceledException)
        {
            return ShaderCompilationResult.Cancelled(
                new[]
                {
                    new ShaderDiagnostic(
                        ShaderDiagnosticSeverity.Info,
                        "Shader compilation was cancelled.",
                        Code: "CompilationCancelled",
                        Origin: ShaderDiagnosticOrigin.Cancellation
                    )
                },

                request.Id
            );
        }

        catch (Exception exception)
        {
            return ShaderCompilationResult.Failure(
                new[]
                {
                    new ShaderDiagnostic(
                        ShaderDiagnosticSeverity.Error,
                        exception.Message,
                        Code: exception.GetType().Name,
                        Origin: ShaderDiagnosticOrigin.Workflow
                    )
                },

                request.Id
            );
        }
    }
}
