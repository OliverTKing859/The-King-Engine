using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Reflection.Diagnostics;
using TKingEngine.Internal.Shader.Reflection.Validation;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Modules.Shader.HotReload;
using TKingEngine.Modules.Shader.Reflection;
using TKingEngine.Modules.Shader.Registry;

namespace TKingEngine.Modules.Shader.Program;

internal sealed class ShaderProgramComposer
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly IShaderRegistry                   _artifacts;
    private readonly IShaderProgramRegistry            _programs;
    private readonly IShaderProgramInterfaceValidator? _interfaceValidator;
    private readonly ShaderRuntimeStateStore?          _runtimeState;
    private readonly ShaderProgramDefinitionRegistry?  _definitions;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderProgramComposer(
        IShaderRegistry                   artifacts,
        IShaderProgramRegistry            programs,
        IShaderProgramInterfaceValidator? interfaceValidator = null,
        ShaderRuntimeStateStore?          runtimeState = null,
        ShaderProgramDefinitionRegistry?  definitions = null
        )
    {
        _artifacts          = artifacts ?? throw new ArgumentNullException(nameof(artifacts));
        _programs           = programs  ?? throw new ArgumentNullException(nameof(programs));
        _interfaceValidator = interfaceValidator;
        _runtimeState       = runtimeState;
        _definitions        = definitions;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // COMPOSITION
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderProgramCompositionResult Compose(IShaderProgramDefinition definition)
        => ComposeInternal(
            definition,
            0,
            publish: true
            );

    public ShaderProgramCompositionResult ComposeCandidate(IShaderProgramDefinition definition, long generation)
        => ComposeInternal(
            definition,
            generation,
            publish: false
            );

    private ShaderProgramCompositionResult ComposeInternal(
        IShaderProgramDefinition definition,
        long                     generation,
        bool                     publish
        )
    {
        ArgumentNullException.ThrowIfNull(definition);
        var diagnostics = new List<ShaderProgramDiagnostic>();
        var resolved = new Dictionary<ShaderStage, ShaderArtifact>();

        ValidateReferences(
            definition,
            diagnostics,
            resolved
            );
        if (definition.Kind == ShaderProgramExecutionKind.Graphics)
            ValidateGraphics(
                definition,
                diagnostics,
                resolved
                );
        else if (definition.Kind == ShaderProgramExecutionKind.Compute)
                ValidateCompute(
                definition,
                diagnostics,
                resolved
                );
        else
            Add(
                diagnostics,
                "InvalidProgramKind",
                "The shader program kind is invalid."
                );

        if (diagnostics.Count > 0)
            return ShaderProgramCompositionResult.Failure(diagnostics);

        var artifactMap = resolved.ToDictionary(
            pair => pair.Key,
            pair => pair.Value.Id
            );
        string fingerprint = ShaderProgramIdentityCalculator.Calculate(definition.Kind, artifactMap);
        IComposedShaderProgram program = definition.Kind == ShaderProgramExecutionKind.Graphics
            ? new GraphicsShaderProgram(
                definition.Id,
                definition.Label,
                fingerprint,
                artifactMap
                )
            : new ComputeShaderProgram(
                definition.Id,
                definition.Label,
                fingerprint,
                artifactMap
                );

        if (_interfaceValidator is not null)
        {
            ShaderProgramInterfaceValidationResult interfaceValidation = _interfaceValidator.Validate(program);
            if (!interfaceValidation.IsValid)
            {
                return ShaderProgramCompositionResult.Failure(interfaceValidation.Diagnostics.Select(static diagnostic =>
                    new ShaderProgramDiagnostic(
                        diagnostic.Severity == ShaderReflectionDiagnosticSeverity.Error
                            ? ShaderProgramDiagnosticSeverity.Error
                            : ShaderProgramDiagnosticSeverity.Warning,
                        diagnostic.Code,
                        diagnostic.Message,
                        diagnostic.Stage,
                        diagnostic.Artifact
                        )
                )
                );
            }
        }

        try
        {
            if (publish)
                _programs.Publish(program);
        }

        catch (InvalidOperationException exception)
        {
            return ShaderProgramCompositionResult.Failure(new[]
            {
                new ShaderProgramDiagnostic(
                    ShaderProgramDiagnosticSeverity.Error,
                    "ProgramPublicationConflict",
                    exception.Message
                    )
                }
            );
        }

        if (_runtimeState is not null)
        {
            if (!_runtimeState.TryBeginProgramCandidate(
                program.Id,
                program,
                generation
                ))
                return ShaderProgramCompositionResult.Failure(new[]
                {
                    new ShaderProgramDiagnostic(
                        ShaderProgramDiagnosticSeverity.Error,
                        "ProgramCandidateSuperseded",
                        "The program candidate was superseded by a newer generation."
                        )
                    }
                );

            if (publish)
            {
                _runtimeState.RegisterProgramDependencies(program.Id, program.Artifacts.Values);
                if (!_runtimeState.TryActivateProgramCandidate(program.Id, generation))
                    return ShaderProgramCompositionResult.Failure(new[]
                    {
                        new ShaderProgramDiagnostic(
                            ShaderProgramDiagnosticSeverity.Error,
                            "ProgramActivationFailed",
                            "The validated program candidate could not be activated."
                            )
                        }
                    );
            }
        }

        if (publish)
            _definitions?.Register(definition);

        return ShaderProgramCompositionResult.Success(program);
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPER METHODS
    // ════════════════════════════════════════════════════════════════════════════════
    private void ValidateReferences(
        IShaderProgramDefinition                 definition,
        ICollection<ShaderProgramDiagnostic>     diagnostics,
        IDictionary<ShaderStage, ShaderArtifact> resolved
        )
    {
        foreach (ShaderProgramArtifactReference reference in definition.Artifacts)
        {
            if (!reference.IsValid)
            {
                Add(
                    diagnostics,
                    "InvalidArtifactReference",
                    "The program contains an invalid artifact reference.",
                    reference.Stage,
                    reference.Artifact
                    );

                continue;
            }

            if (!resolved.TryAdd(reference.Stage, null!))
            {
                Add(
                    diagnostics,
                    "DuplicateStage",
                    $"Stage '{reference.Stage}' is assigned more than once.",
                    reference.Stage,
                    reference.Artifact
                    );

                continue;
            }

            if (!_artifacts.TryGet(reference.Artifact, out ShaderArtifact artifact))
            {
                Add(
                    diagnostics,
                    "ArtifactNotFound",
                    $"Artifact '{reference.Artifact}' was not found.",
                    reference.Stage,
                    reference.Artifact
                    );
                resolved.Remove(reference.Stage);

                continue;
            }

            if (artifact.Stage != reference.Stage)
            {
                Add(
                    diagnostics,
                    "StageMismatch",
                    $"Artifact '{reference.Artifact}' has stage '{artifact.Stage}', not '{reference.Stage}'.",
                    reference.Stage,
                    reference.Artifact
                    );
                resolved.Remove(reference.Stage);

                continue;
            }

            if (string.IsNullOrWhiteSpace(artifact.EntryPoint))
            {
                Add(
                    diagnostics,
                    "InvalidEntryPoint",
                    $"Artifact '{reference.Artifact}' has no valid entry point.",
                    reference.Stage,
                    reference.Artifact
                    );
                resolved.Remove(reference.Stage);

                continue;
            }

            resolved[reference.Stage] = artifact;
        }
    }

    private static void ValidateGraphics(
        IShaderProgramDefinition                         definition,
        ICollection<ShaderProgramDiagnostic>             diagnostics,
        IReadOnlyDictionary<ShaderStage, ShaderArtifact> resolved
        )
    {
        if (resolved.ContainsKey(ShaderStage.Compute))
            Add(
                diagnostics,
                "ComputeStageInGraphicsProgram",
                "A graphics program cannot contain a compute stage.",
                ShaderStage.Compute
                );
        if (!resolved.ContainsKey(ShaderStage.Vertex))
            Add(
                diagnostics,
                "MissingVertexStage",
                "A graphics program requires a vertex stage.",
                ShaderStage.Vertex
                );
        if (!resolved.ContainsKey(ShaderStage.Fragment))
            Add(
                diagnostics,
                "MissingFragmentStage",
                "A graphics program requires a fragment stage.",
                ShaderStage.Fragment
                );

        bool hasControl = resolved.ContainsKey(ShaderStage.TessellationControl);
        bool hasEvaluation = resolved.ContainsKey(ShaderStage.TessellationEvaluation);
        if (hasControl != hasEvaluation)
            Add(
                diagnostics,
                "IncompleteTessellation",
                "Tessellation control and evaluation stages must be provided together."
                );
    }

    private static void ValidateCompute(
        IShaderProgramDefinition                         definition,
        ICollection<ShaderProgramDiagnostic>             diagnostics,
        IReadOnlyDictionary<ShaderStage, ShaderArtifact> resolved
        )
    {
        if (definition.Artifacts.Count != 1 || !resolved.ContainsKey(ShaderStage.Compute))
            Add(
                diagnostics,
                "InvalidComputeComposition",
                "A compute program requires exactly one compute artifact.",
                ShaderStage.Compute
                );

        foreach (ShaderStage stage in resolved.Keys)
        {
            if (stage != ShaderStage.Compute)
                Add(
                    diagnostics,
                    "GraphicsStageInComputeProgram",
                    $"Stage '{stage}' is not valid in a compute program.",
                    stage
                    );
        }
    }

    private static void Add(
        ICollection<ShaderProgramDiagnostic> diagnostics,
        string                               code,
        string                               message,
        ShaderStage?                         stage = null,
        ShaderArtifactId?                    artifact = null
        )
        => diagnostics.Add(new ShaderProgramDiagnostic(
            ShaderProgramDiagnosticSeverity.Error, code, message, stage, artifact
            )
        );
}
