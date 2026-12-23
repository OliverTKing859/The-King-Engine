using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Modules.Shader.Program;
using TKingEngine.Modules.Shader.Stage;
using TKingEngine.Modules.Shader.Variant;

namespace TKingEngine.Modules.Shader.HotReload;

/// <summary>Coordinates validation and publication of a complete shader runtime generation.</summary>
internal sealed class ShaderRuntimeRecompositionCoordinator
{
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // FIELDS
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    private readonly ShaderProgramComposer _programs;
    private readonly ShaderProgramVariantComposer _variants;
    private readonly ShaderProgramDefinitionRegistry _programDefinitions;
    private readonly ShaderProgramVariantDefinitionRegistry _variantDefinitions;
    private readonly ShaderRuntimeStateStore _runtime;
    private readonly ShaderStageResolver _stages = new();

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // CONSTRUCTOR
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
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

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // RECOMPOSITION
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    public ShaderRecompositionResult Recompose(
        string shaderKey,
        ShaderArtifactId previousArtifact,
        ShaderArtifactId currentArtifact,
        long generation)
    {
        ShaderStage stage = _stages.Resolve(shaderKey);
        var programs = new Dictionary<ShaderProgramDomainId, IShaderProgramDefinition>();
        foreach (IShaderProgramDefinition definition in _programDefinitions.FindByArtifact(previousArtifact))
            programs[definition.Id] = ReplaceArtifact(definition, stage, currentArtifact);
        foreach (IShaderProgramDefinition definition in _programDefinitions.FindByArtifact(currentArtifact))
            programs[definition.Id] = definition;

        foreach (ShaderProgramDomainId id in programs.Keys)
        {
            ShaderProgramCompositionResult result = _programs.ComposeCandidate(programs[id], generation);
            if (!result.Succeeded || result.Program is null)
            {
                RejectPrograms(programs.Keys, generation);
                return ShaderRecompositionResult.Failure;
            }
        }

        var variants = new Dictionary<ShaderProgramVariantDomainId, ShaderProgramVariantArtifactDefinition>();
        foreach (ShaderProgramDomainId programId in programs.Keys)
            foreach (ShaderProgramVariantArtifactDefinition definition in _variantDefinitions.FindByProgram(programId))
                variants[definition.Id] = ReplaceArtifact(definition, stage, currentArtifact);
        foreach (ShaderProgramVariantArtifactDefinition definition in _variantDefinitions.FindByArtifact(previousArtifact))
            variants[definition.Id] = ReplaceArtifact(definition, stage, currentArtifact);

        foreach (ShaderProgramVariantDomainId id in variants.Keys)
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
        foreach ((ShaderProgramDomainId id, IShaderProgramDefinition definition) in result.Programs)
        {
            _programDefinitions.Register(definition);
            if (_runtime.TryGetActiveProgram(id, out IComposedShaderProgram program, out _))
                _runtime.RegisterProgramDependencies(id, program.Artifacts.Values);
        }
        foreach ((ShaderProgramVariantDomainId id, ShaderProgramVariantArtifactDefinition definition) in result.Variants)
        {
            _variantDefinitions.Register(definition);
            if (_runtime.TryGetActiveVariant(id, out ShaderProgramVariant variant, out _))
                _runtime.RegisterVariantDependencies(id, variant.Program,
                    variant.Assignments.Select(static assignment => assignment.Artifact)
                );
        }
    }

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    // HELPER METHODS
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    private void RejectPrograms(IEnumerable<ShaderProgramDomainId> ids, long generation)
    {
        foreach (ShaderProgramDomainId id in ids)
            _runtime.RejectProgramCandidate(id, generation);
    }

    private void RejectVariants(IEnumerable<ShaderProgramVariantDomainId> ids, long generation)
    {
        foreach (ShaderProgramVariantDomainId id in ids)
            _runtime.RejectVariantCandidate(id, generation);
    }

    private static IShaderProgramDefinition ReplaceArtifact(IShaderProgramDefinition definition, ShaderStage stage, ShaderArtifactId artifact)
    {
        IEnumerable<ShaderProgramArtifactReference> references = definition.Artifacts.Select(reference =>
            reference.Stage == stage ? new ShaderProgramArtifactReference(stage, artifact) : reference);
        return definition.Kind == ShaderProgramExecutionKind.Compute
            ? new ComputeShaderProgramArtifactDefinition(definition.Id, references, definition.Label)
            : new GraphicsShaderProgramArtifactDefinition(definition.Id, references, definition.Label);
    }

    private static ShaderProgramVariantArtifactDefinition ReplaceArtifact(ShaderProgramVariantArtifactDefinition definition, ShaderStage stage, ShaderArtifactId artifact)
        => new(definition.Id, definition.Program,
            definition.Assignments.Select(assignment => assignment.Stage == stage
                ? new ShaderProgramVariantAssignment(stage, assignment.Variant, artifact)
                : assignment), definition.Label);
}
