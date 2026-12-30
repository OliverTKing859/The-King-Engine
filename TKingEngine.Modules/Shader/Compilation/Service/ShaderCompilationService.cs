using TKingEngine.Internal.Shader.Compiler;
using TKingEngine.Internal.Shader.Domain;

using TKingEngine.Modules.Shader.Compilation.Resolution;
using TKingEngine.Modules.Shader.Compilation.Resolver;
using TKingEngine.Modules.Shader.Compilation.Validator.Request;
using TKingEngine.Modules.Shader.Compilation.Validator.Result;

namespace TKingEngine.Modules.Shader.Compilation.Service;

internal sealed class ShaderCompilationService : IShaderCompilationService
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly IShaderCompilationRequestValidator _validator;
    private readonly IShaderCompilerResolver            _resolver;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderCompilationService(
        IShaderCompilationRequestValidator validator,
        IShaderCompilerResolver            resolver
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

            IShaderCompiler compiler  = resolution.Compiler;

            ShaderCompilationResult execution = compiler.Compile(request, cancellationToken);

            return execution.WithContext(request.Id, compiler.Descriptor.Identity);
        }

        catch (OperationCanceledException)
        {
            return ShaderCompilationResult.Cancelled(
                new[]
                {
                    new ShaderCompilationDiagnostic(
                        ShaderCompilationDiagnosticSeverity.Info,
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
                    new ShaderCompilationDiagnostic(
                        ShaderCompilationDiagnosticSeverity.Error,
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
