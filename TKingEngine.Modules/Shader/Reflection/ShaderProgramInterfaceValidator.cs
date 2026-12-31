using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Reflection.Diagnostics;
using TKingEngine.Internal.Shader.Reflection.EntryPoints;
using TKingEngine.Internal.Shader.Reflection.Reflectors;
using TKingEngine.Internal.Shader.Reflection.Resources;
using TKingEngine.Internal.Shader.Reflection.Results;
using TKingEngine.Internal.Shader.Reflection.Types;
using TKingEngine.Internal.Shader.Reflection.Validation;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Modules.Shader.Registry;

namespace TKingEngine.Modules.Shader.Reflection;

internal interface IShaderProgramInterfaceValidator
{
    ShaderProgramInterfaceValidationResult Validate(IComposedShaderProgram program);
}

internal sealed class ShaderProgramInterfaceValidator : IShaderProgramInterfaceValidator
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly IShaderRegistry           _artifacts;
    private readonly IShaderReflectionRegistry _reflections;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderProgramInterfaceValidator(
        IShaderRegistry           artifacts,
        IShaderReflectionRegistry reflections
        )
    {
        _artifacts   = artifacts   ?? throw new ArgumentNullException(nameof(artifacts));
        _reflections = reflections ?? throw new ArgumentNullException(nameof(reflections));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // INTERFACE VALIDATION
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderProgramInterfaceValidationResult Validate(IComposedShaderProgram program)
    {
        ArgumentNullException.ThrowIfNull(program);
        var diagnostics = new List<ShaderProgramInterfaceDiagnostic>();
        var reflected = new Dictionary<ShaderStage, (ShaderArtifact Artifact, ShaderEntryPointReflection Entry)>();
        bool incomplete = false;

        foreach ((ShaderStage stage, ShaderArtifactId id) in program.Artifacts)
        {
            if (!_artifacts.TryGet(id, out ShaderArtifact artifact))
            {
                Add(
                    diagnostics,
                    ShaderReflectionDiagnosticSeverity.Error,
                    "ArtifactNotFound",
                    $"Artifact '{id}' was not found.",
                    stage,
                    artifact: id
                    );
                incomplete = true;
                continue;
            }

            if (!_reflections.TryGetForArtifact(id, out ShaderReflectionResult reflection))
            {
                Add(
                    diagnostics,
                    ShaderReflectionDiagnosticSeverity.Error,
                    "ReflectionMissing",
                    $"No reflection result exists for artifact '{id}'.",
                    stage,
                    artifact: id
                    );
                incomplete = true;
                continue;
            }

            if (reflection.Status != ShaderReflectionStatus.Succeeded)
            {
                Add(
                    diagnostics,
                    ShaderReflectionDiagnosticSeverity.Error,
                    "ReflectionUnavailable",
                    $"Reflection for artifact '{id}' is {reflection.Status}.",
                    stage,
                    artifact: id
                    );
                incomplete = reflection.Status is ShaderReflectionStatus.Incomplete or ShaderReflectionStatus.Unsupported;
                continue;
            }

            ShaderEntryPointReflection? entry = reflection.EntryPoints.FirstOrDefault(value =>
                value.Stage == artifact.Stage && string.Equals(
                    value.Name,
                    artifact.EntryPoint,
                    StringComparison.Ordinal
                    )
            );
            if (entry is null)
            {
                Add(
                    diagnostics,
                    ShaderReflectionDiagnosticSeverity.Error,
                    "EntryPointReflectionMissing",
                    $"Entry point '{artifact.EntryPoint}' is not present in reflection.",
                    stage,
                    artifact: id
                    );
                incomplete = true;
                continue;
            }

            reflected[stage] = (artifact, entry);
        }

        if (program.Kind == ShaderProgramExecutionKind.Graphics)
            ValidateGraphics(reflected, diagnostics);
        else if (program.Kind == ShaderProgramExecutionKind.Compute)
                ValidateCompute(reflected, diagnostics);

        ShaderProgramInterfaceValidationStatus status = diagnostics.Any(static d => d.Severity == ShaderReflectionDiagnosticSeverity.Error)
            ? (incomplete ? ShaderProgramInterfaceValidationStatus.Incomplete : ShaderProgramInterfaceValidationStatus.Invalid)
            : ShaderProgramInterfaceValidationStatus.Valid;

        return new ShaderProgramInterfaceValidationResult(
            program.Id,
            program.CompositionFingerprint,
            status,
            program.Artifacts.Values,
            diagnostics
            );
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPER METHODS
    // ════════════════════════════════════════════════════════════════════════════════
    private static void ValidateGraphics(
        IReadOnlyDictionary<ShaderStage, (ShaderArtifact Artifact, ShaderEntryPointReflection Entry)> stages,
        ICollection<ShaderProgramInterfaceDiagnostic>                                                 diagnostics
        )
    {
        ShaderStage[] order =
        {
            ShaderStage.Vertex,
            ShaderStage.TessellationControl,
            ShaderStage.TessellationEvaluation,
            ShaderStage.Geometry,
            ShaderStage.Fragment
        };
        for (int index = 0; index < order.Length - 1; index++)
        {
            ShaderStage previousStage = order[index];
            if (!stages.TryGetValue(previousStage, out (ShaderArtifact Artifact, ShaderEntryPointReflection Entry) previous))
                continue;

            ShaderStage nextStage = order.Skip(index + 1).FirstOrDefault(stages.ContainsKey);
            if (!stages.TryGetValue(nextStage, out (ShaderArtifact Artifact, ShaderEntryPointReflection Entry) next))
                continue;

            foreach (ShaderInterfaceVariable input in next.Entry.Inputs.Where(static variable => variable.Location.HasValue))
            {
                ShaderInterfaceVariable? output = previous.Entry.Outputs.FirstOrDefault(candidate =>
                    candidate.Location == input.Location && candidate.Component == input.Component
                );
                if (output is null)
                {
                    Add(
                        diagnostics,
                        ShaderReflectionDiagnosticSeverity.Error,
                        "MissingStageOutput",
                        $"Stage '{nextStage}' input '{input.Name}' has no matching output from '{previousStage}'.",
                        nextStage,
                        next.Artifact.Id,
                        input.EntryPoint
                        );
                    continue;
                }

                if (!TypesCompatible(output.Type, input.Type))
                    Add(
                        diagnostics,
                        ShaderReflectionDiagnosticSeverity.Error,
                        "InterfaceTypeMismatch",
                        $"Interface location {input.Location} is type-incompatible between '{previousStage}' and '{nextStage}'.",
                        nextStage,
                        next.Artifact.Id,
                        input.EntryPoint
                        );
            }
        }

        ValidateResourceCompatibility(stages.Values.SelectMany(value => value.Entry.Resources), diagnostics);
    }

    private static void ValidateCompute(
        IReadOnlyDictionary<ShaderStage, (ShaderArtifact Artifact, ShaderEntryPointReflection Entry)> stages,
        ICollection<ShaderProgramInterfaceDiagnostic>                                                 diagnostics
        )
    {
        if (!stages.TryGetValue(ShaderStage.Compute, out (ShaderArtifact Artifact, ShaderEntryPointReflection Entry) compute))
            return;

        if (compute.Entry.WorkgroupSize is null)
            Add(
                diagnostics,
                ShaderReflectionDiagnosticSeverity.Error,
                "WorkgroupSizeMissing",
                "The compute entry point has no reflected workgroup size.",
                ShaderStage.Compute,
                compute.Artifact.Id,
                compute.Entry.Name
                );

        ValidateResourceCompatibility(compute.Entry.Resources, diagnostics);
    }

    private static void ValidateResourceCompatibility(
        IEnumerable<ShaderResourceBinding>            resources,
        ICollection<ShaderProgramInterfaceDiagnostic> diagnostics
        )
    {
        var positions = new Dictionary<(int Set, int Binding), ShaderResourceBinding>();
        foreach (ShaderResourceBinding resource in resources.Where(resource => resource.LogicalSet.HasValue && resource.Binding.HasValue))
        {
            var key = (Set: resource.LogicalSet!.Value, Binding: resource.Binding!.Value);
            if (!positions.TryGetValue(key, out ShaderResourceBinding? previous))
            {
                positions.Add(key, resource);
                continue;
            }

            if (previous.Kind != resource.Kind || previous.ArrayCount != resource.ArrayCount || previous.RuntimeArray != resource.RuntimeArray)
                Add(
                    diagnostics,
                    ShaderReflectionDiagnosticSeverity.Error,
                    "ResourceBindingConflict",
                    $"Resource binding set {key.Set}, binding {key.Binding} is incompatible across shader stages.",
                    resource.Stages.FirstOrDefault(),
                    resource: resource.Name
                    );
        }
    }

    private static bool TypesCompatible(ShaderTypeDescription left, ShaderTypeDescription right)
        => left.Kind == right.Kind && left.Scalar == right.Scalar
            && left.VectorWidth == right.VectorWidth
            && left.MatrixColumns == right.MatrixColumns
            && left.MatrixRows == right.MatrixRows;

    private static void Add(
        ICollection<ShaderProgramInterfaceDiagnostic> diagnostics,
        ShaderReflectionDiagnosticSeverity            severity,
        string                                        code,
        string                                        message,
        ShaderStage?                                  stage = null,
        ShaderArtifactId?                             artifact = null,
        string?                                       entryPoint = null,
        string?                                       resource = null
        )

        => diagnostics.Add(new(severity, code, message, stage, entryPoint, artifact, resource));
}
