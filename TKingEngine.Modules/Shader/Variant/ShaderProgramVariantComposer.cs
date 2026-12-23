using System.Security.Cryptography;
using System.Text;

using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Reflection;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Modules.Shader.HotReload;
using TKingEngine.Modules.Shader.Program;
using TKingEngine.Modules.Shader.Reflection;
using TKingEngine.Modules.Shader.Registry;

namespace TKingEngine.Modules.Shader.Variant;

internal sealed class ShaderProgramVariantComposer
{
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // FIELDS
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    private readonly IShaderProgramRegistry _programs;
    private readonly IShaderVariantRegistry _variants;
    private readonly IShaderRegistry _artifacts;
    private readonly ShaderProgramVariantRegistry _programVariants;
    private readonly IShaderProgramInterfaceValidator? _interfaceValidator;
    private readonly ShaderRuntimeStateStore? _runtimeState;
    private readonly ShaderProgramVariantDefinitionRegistry? _definitions;

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // CONSTRUCTOR
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public ShaderProgramVariantComposer(
        IShaderProgramRegistry programs,
        IShaderVariantRegistry variants,
        IShaderRegistry artifacts,
        ShaderProgramVariantRegistry programVariants,
        IShaderProgramInterfaceValidator? interfaceValidator = null,
        ShaderRuntimeStateStore? runtimeState = null,
        ShaderProgramVariantDefinitionRegistry? definitions = null)
    {
        _programs = programs ?? throw new ArgumentNullException(nameof(programs));
        _variants = variants ?? throw new ArgumentNullException(nameof(variants));
        _artifacts = artifacts ?? throw new ArgumentNullException(nameof(artifacts));
        _programVariants = programVariants ?? throw new ArgumentNullException(nameof(programVariants));
        _interfaceValidator = interfaceValidator;
        _runtimeState = runtimeState;
        _definitions = definitions;
    }

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // COMPOSITION
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public ShaderProgramVariantCompositionResult Compose(ShaderProgramVariantArtifactDefinition definition)
        => ComposeInternal(definition, 0, publish: true);

    public ShaderProgramVariantCompositionResult ComposeCandidate(ShaderProgramVariantArtifactDefinition definition, long generation)
        => ComposeInternal(definition, generation, publish: false);

    private ShaderProgramVariantCompositionResult ComposeInternal(ShaderProgramVariantArtifactDefinition definition, long generation, bool publish)
    {
        ArgumentNullException.ThrowIfNull(definition);
        var diagnostics = new List<ShaderProgramVariantDiagnostic>();
        IComposedShaderProgram? program = null;
        bool hasProgram = (_runtimeState is not null &&
                           (_runtimeState.TryGetCandidateProgram(definition.Program, generation, out program!)
                            || _runtimeState.TryGetActiveProgram(definition.Program, out program!, out _)))
                          || _programs.TryGet(definition.Program, out program!);
        if (!hasProgram)
        {
            diagnostics.Add(new("ProgramNotFound", $"Program '{definition.Program}' was not found."));
            return ShaderProgramVariantCompositionResult.Failure(diagnostics);
        }

        var stages = new HashSet<ShaderStage>();
        foreach (ShaderProgramVariantAssignment assignment in definition.Assignments)
        {
            if (!assignment.IsValid)
            {
                diagnostics.Add(new("InvalidAssignment", "The program variant contains an invalid assignment."));
                continue;
            }
            if (!stages.Add(assignment.Stage))
            {
                diagnostics.Add(new("DuplicateStage", $"Stage '{assignment.Stage}' is assigned more than once."));
                continue;
            }
            if (!program.Artifacts.ContainsKey(assignment.Stage))
                diagnostics.Add(new("StageNotInProgram", $"Stage '{assignment.Stage}' is not part of the base program."));
            if (!_variants.TryGet(assignment.Variant, out ShaderVariant variant))
                diagnostics.Add(new("VariantNotFound", $"Variant '{assignment.Variant}' was not found."));
            else if (variant.Target.Kind == ShaderVariantTargetKind.Program
                     && variant.Target.Program != definition.Program)
                diagnostics.Add(new("VariantTargetMismatch", $"Variant '{assignment.Variant}' targets another program."));
            if (!_artifacts.TryGet(assignment.Artifact, out ShaderArtifact artifact))
                diagnostics.Add(new("ArtifactNotFound", $"Artifact '{assignment.Artifact}' was not found."));
            else if (artifact.Stage != assignment.Stage)
                diagnostics.Add(new("StageMismatch", $"Artifact '{assignment.Artifact}' does not match stage '{assignment.Stage}'."));
        }

        if (stages.Count != program.Artifacts.Count)
            diagnostics.Add(new("IncompleteAssignment", "A program variant must explicitly assign every base-program stage."));

        if (diagnostics.Count > 0)
            return ShaderProgramVariantCompositionResult.Failure(diagnostics);

        if (_interfaceValidator is not null)
        {
            var artifactMap = definition.Assignments.ToDictionary(
                assignment => assignment.Stage,
                assignment => assignment.Artifact
            );
            string validationFingerprint = string.Join(";", artifactMap.OrderBy(pair => pair.Key)
                .Select(pair => $"{pair.Key}:{pair.Value}"));
            IComposedShaderProgram validationProgram = program.Kind == ShaderProgramExecutionKind.Graphics
                ? new GraphicsShaderProgram(definition.Program, definition.Label, validationFingerprint, artifactMap)
                : new ComputeShaderProgram(definition.Program, definition.Label, validationFingerprint, artifactMap);
            ShaderProgramInterfaceValidationResult interfaceResult = _interfaceValidator.Validate(validationProgram);
            if (!interfaceResult.IsValid)
                return ShaderProgramVariantCompositionResult.Failure(interfaceResult.Diagnostics.Select(static diagnostic =>
                    new ShaderProgramVariantDiagnostic(diagnostic.Code, diagnostic.Message)
                ));
        }

        string fingerprint = CalculateFingerprint(definition.Program, definition.Assignments);
        var result = new ShaderProgramVariant(
            definition.Id,
            definition.Program,
            fingerprint,
            definition.Assignments,
            definition.Label
        );
        try
        {
            if (publish)
                _programVariants.Publish(result);
        }
        catch (InvalidOperationException exception)
        {
            return ShaderProgramVariantCompositionResult.Failure(new[]
            {
                new ShaderProgramVariantDiagnostic("PublicationConflict", exception.Message)
            });
        }

        if (_runtimeState is not null)
        {
            if (!_runtimeState.TryBeginVariantCandidate(result.Id, result, generation))
                return ShaderProgramVariantCompositionResult.Failure(new[]
                {
                    new ShaderProgramVariantDiagnostic("VariantCandidateSuperseded",
                        "The variant candidate was superseded by a newer generation.")
                });
            if (publish)
            {
                _runtimeState.RegisterVariantDependencies(result.Id, result.Program,
                    result.Assignments.Select(static assignment => assignment.Artifact)
                );
                if (!_runtimeState.TryActivateVariantCandidate(result.Id, generation))
                    return ShaderProgramVariantCompositionResult.Failure(new[]
                    {
                        new ShaderProgramVariantDiagnostic("VariantActivationFailed",
                            "The validated variant candidate could not be activated.")
                    });
            }
        }

        if (publish)
            _definitions?.Register(definition);

        return ShaderProgramVariantCompositionResult.Success(result);
    }

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // HELPER METHODS
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    private static string CalculateFingerprint(
        ShaderProgramDomainId program,
        IEnumerable<ShaderProgramVariantAssignment> assignments
        )
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(program.Value);
            foreach (ShaderProgramVariantAssignment assignment in assignments.OrderBy(static value => value.Stage))
            {
                writer.Write((int)assignment.Stage);
                writer.Write(assignment.Variant.Value);
                writer.Write(assignment.Artifact.Value);
            }
        }

        return $"sha256:{Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant()}";
    }
}

internal sealed record ShaderProgramVariantDiagnostic(string Code, string Message);

internal sealed class ShaderProgramVariantCompositionResult
{
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // PROPERTIES
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public bool Succeeded { get; }
    public ShaderProgramVariant? Variant { get; }
    public IReadOnlyList<ShaderProgramVariantDiagnostic> Diagnostics { get; }

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // CONSTRUCTOR
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    private ShaderProgramVariantCompositionResult(
        bool succeeded,
        ShaderProgramVariant? variant,
        IEnumerable<ShaderProgramVariantDiagnostic> diagnostics
        )
    {
        Succeeded = succeeded;
        Variant = variant;
        Diagnostics = diagnostics.ToArray();
    }

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // RESULT FACTORIES
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public static ShaderProgramVariantCompositionResult Success(ShaderProgramVariant variant)
        => new(true, variant, Array.Empty<ShaderProgramVariantDiagnostic>());

    public static ShaderProgramVariantCompositionResult Failure(
        IEnumerable<ShaderProgramVariantDiagnostic> diagnostics
        )
        => new(false, null, diagnostics);
}
