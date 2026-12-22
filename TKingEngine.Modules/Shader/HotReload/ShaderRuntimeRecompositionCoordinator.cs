using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Modules.Shader.Program;
using TKingEngine.Modules.Shader.Stage;
using TKingEngine.Modules.Shader.Variant;

namespace TKingEngine.Modules.Shader.HotReload;

/// <summary>Coordinates validation and publication of a complete shader runtime generation.</summary>
internal sealed class ShaderRuntimeRecompositionCoordinator
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly ShaderProgramComposer _programs;
    private readonly ShaderProgramVariantComposer _variants;
    private readonly ShaderProgramDefinitionRegistry _programDefinitions;
    private readonly ShaderProgramVariantDefinitionRegistry _variantDefinitions;
    private readonly ShaderRuntimeStateStore _runtime;
    private readonly ShaderStageResolver _stages = new();

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderRuntimeRecompositionCoordinator(
        ShaderProgramComposer programs,
        ShaderProgramVariantComposer variants,
        ShaderProgramDefinitionRegistry programDefinitions,
        ShaderProgramVariantDefinitionRegistry variantDefinitions,
        ShaderRuntimeStateStore runtime)
    {
        _programs = programs;
        _variants = variants;
        _programDefinitions = programDefinitions;
        _variantDefinitions = variantDefinitions;
        _runtime = runtime;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // RECOMPOSITION
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderRecompositionResult Recompose(
        string shaderKey,
        ShaderArtifactId previousArtifact,
        ShaderArtifactId currentArtifact,
        long generation)
    {
        ShaderStage stage = _stages.Resolve(shaderKey);
        var programs = new Dictionary<ShaderProgramId, IShaderProgramDefinition>();
        foreach (IShaderProgramDefinition definition in _programDefinitions.FindByArtifact(previousArtifact))
            programs[definition.Id] = ReplaceArtifact(definition, stage, currentArtifact);
        foreach (IShaderProgramDefinition definition in _programDefinitions.FindByArtifact(currentArtifact))
            programs[definition.Id] = definition;

        foreach (ShaderProgramId id in programs.Keys)
        {
            ShaderProgramCompositionResult result = _programs.ComposeCandidate(programs[id], generation);
            if (!result.Succeeded || result.Program is null)
            {
                RejectPrograms(programs.Keys, generation);
                return ShaderRecompositionResult.Failure;
            }
        }

        var variants = new Dictionary<ShaderProgramVariantId, ShaderProgramVariantDefinition>();
        foreach (ShaderProgramId programId in programs.Keys)
            foreach (ShaderProgramVariantDefinition definition in _variantDefinitions.FindByProgram(programId))
                variants[definition.Id] = ReplaceArtifact(definition, stage, currentArtifact);
        foreach (ShaderProgramVariantDefinition definition in _variantDefinitions.FindByArtifact(previousArtifact))
            variants[definition.Id] = ReplaceArtifact(definition, stage, currentArtifact);

        foreach (ShaderProgramVariantId id in variants.Keys)
        {
            ShaderProgramVariantCompositionResult result = _variants.ComposeCandidate(variants[id], generation);
            if (!result.Succeeded || result.Variant is null)
            {
                RejectPrograms(programs.Keys, generation);
                RejectVariants(variants.Keys, generation);
                return ShaderRecompositionResult.Failure;
            }
        }

        return new ShaderRecompositionResult(true, programs, variants);
    }

    public void Publish(ShaderRecompositionResult result)
    {
        foreach ((ShaderProgramId id, IShaderProgramDefinition definition) in result.Programs)
        {
            _programDefinitions.Register(definition);
            if (_runtime.TryGetActiveProgram(id, out IShaderProgram program, out _))
                _runtime.RegisterProgramDependencies(id, program.Artifacts.Values);
        }
        foreach ((ShaderProgramVariantId id, ShaderProgramVariantDefinition definition) in result.Variants)
        {
            _variantDefinitions.Register(definition);
            if (_runtime.TryGetActiveVariant(id, out ShaderProgramVariant variant, out _))
                _runtime.RegisterVariantDependencies(id, variant.Program,
                    variant.Assignments.Select(static assignment => assignment.Artifact)
                );
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPER METHODS
    // ════════════════════════════════════════════════════════════════════════════════
    private void RejectPrograms(IEnumerable<ShaderProgramId> ids, long generation)
    {
        foreach (ShaderProgramId id in ids)
            _runtime.RejectProgramCandidate(id, generation);
    }

    private void RejectVariants(IEnumerable<ShaderProgramVariantId> ids, long generation)
    {
        foreach (ShaderProgramVariantId id in ids)
            _runtime.RejectVariantCandidate(id, generation);
    }

    private static IShaderProgramDefinition ReplaceArtifact(IShaderProgramDefinition definition, ShaderStage stage, ShaderArtifactId artifact)
    {
        IEnumerable<ShaderProgramArtifactReference> references = definition.Artifacts.Select(reference =>
            reference.Stage == stage ? new ShaderProgramArtifactReference(stage, artifact) : reference);
        return definition.Kind == ShaderProgramKind.Compute
            ? new ComputeShaderProgramDefinition(definition.Id, references, definition.Label)
            : new GraphicsShaderProgramDefinition(definition.Id, references, definition.Label);
    }

    private static ShaderProgramVariantDefinition ReplaceArtifact(ShaderProgramVariantDefinition definition, ShaderStage stage, ShaderArtifactId artifact)
        => new(definition.Id, definition.Program,
            definition.Assignments.Select(assignment => assignment.Stage == stage
                ? new ShaderProgramVariantAssignment(stage, assignment.Variant, artifact)
                : assignment), definition.Label);
}
