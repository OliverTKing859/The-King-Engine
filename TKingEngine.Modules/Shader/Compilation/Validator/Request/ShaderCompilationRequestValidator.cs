using TKingEngine.Internal.Shader.Compiler;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Modules.Shader.Compilation.Validator.Result;

namespace TKingEngine.Modules.Shader.Compilation.Validator.Request;

internal sealed class ShaderCompilationRequestValidator : IShaderCompilationRequestValidator
{
    // ════════════════════════════════════════════════════════════════════════════════
    // VALIDATION
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderCompilationValidationResult Validate(IShaderCompilationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var diagnostics = new List<ShaderCompilationDiagnostic>();

        if (!request.Id.IsValid)
            Add(
                diagnostics,
                "InvalidRequestIdentity",
                "The compilation request identity is invalid."
                );

        if (!request.Source.IsValid)
            Add(
                diagnostics,
                "InvalidSourceIdentity",
                "The source-unit identity is invalid."
                );

        if (request.SourceUnit is null)
        {
            Add(
                diagnostics,
                "MissingProcessedSource",
                "A processed source unit is required."
                );
        }

        else
        {
            if (!request.SourceUnit.Id.IsValid || request.SourceUnit.Id != request.Source)
                Add(
                    diagnostics,
                    "InvalidSourceIdentity",
                    "The request source identity does not match the source unit."
                    );

            if (request.SourceUnit.Kind != ShaderSourceUnitKind.Processed)
                Add(
                    diagnostics,
                    "UnprocessedSource",
                    "Compilation requires a processed source unit."
                    );

            if (request.SourceUnit.DeclaredStage is ShaderStage declaredStage
                && declaredStage != request.Stage)
            {
                Add(
                    diagnostics,
                    "StageMismatch",
                    "The request stage does not match the source unit stage."
                    );
            }

            if (string.IsNullOrWhiteSpace(request.SourceUnit.Content))
                Add(
                    diagnostics,
                    "EmptySource",
                    "The processed source unit has no content."
                    );
        }

        if (!Enum.IsDefined(request.Stage))
            Add(
                diagnostics,
                "InvalidStage",
                "The requested shader stage is invalid."
                );

        if (string.IsNullOrWhiteSpace(request.EntryPoint))
            Add(
                diagnostics,
                "MissingEntryPoint",
                "The compilation request has no entry point."
                );

        if (!request.Target.IsValid)
            Add(
                diagnostics,
                "InvalidTarget",
                "The compilation target is invalid."
                );

        if (request.Options is null)
        {
            Add(
                diagnostics,
                "MissingOptions",
                "The compilation options are missing."
                );
        }

        else
        {
            foreach ((string key, string value) in request.Options.Defines)
            {
                if (string.IsNullOrWhiteSpace(key))
                    Add(
                        diagnostics,
                        "InvalidDefine",
                        "Compilation define names must not be empty."
                        );

                if (value is null)
                    Add(
                        diagnostics,
                        "InvalidDefine",
                        $"Compilation define '{key}' has no value."
                        );
            }
        }

        if (request.VariantConfiguration is not null && request.Variant is null)
            Add(
                diagnostics,
                "MissingVariantIdentity",
                "A variant configuration requires a variant identity."
                );

        return new ShaderCompilationValidationResult(diagnostics);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPER METHODS
    // ════════════════════════════════════════════════════════════════════════════════
    private static void Add(
        ICollection<ShaderCompilationDiagnostic> diagnostics,
        string                                   code,
        string                                   message
        )
        => diagnostics.Add(
            new ShaderCompilationDiagnostic(
                ShaderCompilationDiagnosticSeverity.Error,
                message,
                Code: code,
                Origin: ShaderDiagnosticOrigin.Validation
                )
            );
}
