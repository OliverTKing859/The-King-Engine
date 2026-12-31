using TKingEngine.Internal.Shader.Compiler;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Source.Results;

using TKingEngine.Modules.Shader.Registry;

namespace TKingEngine.Modules.Shader.Artifacts;

internal sealed class ShaderArtifactManager
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly IShaderRegistry _registry;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderArtifactManager(IShaderRegistry registry)
        => _registry = registry ?? throw new ArgumentNullException(nameof(registry));

    // ════════════════════════════════════════════════════════════════════════════════
    // ARTIFACT PUBLISHING
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderArtifact Publish(
        IShaderCompilationRequest     request,
        ShaderCompilationResult       result,
        IShaderSourceProcessingResult processing
        )
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(processing);

        if (!result.Succeeded || result.Artifact is null)
            throw new InvalidOperationException(
                "Only successful shader compilations can be published."
                );

        if (result.Compiler is null || !result.Compiler.IsValid)
            throw new InvalidOperationException(
                "A successful compilation requires compiler identity metadata."
                );

        if (result.Artifact.Data.IsEmpty)
            throw new InvalidOperationException(
                "A shader artifact must contain binary data."
                );

        ShaderCompilerIdentity compiler = result.Compiler;
        string format = result.Artifact.Format.Value;
        string identity = ShaderArtifactIdentityCalculator.Calculate(
            request,
            compiler,
            format
            );
        var dependencies = processing.Dependencies.Nodes
            .Select(
                node => new ShaderArtifactDependency(
                    node.Unit,
                    node.Asset,
                    node.LogicalPath,
                    ContentFingerprint: null,
                    node.Status
                    )
                )
            .ToArray();

        var metadata = new ShaderArtifactMetadata(
            processing.RootAsset.Id,
            processing.ProcessedRootSource.Id,
            processing.RootAsset.LogicalPath,
            ShaderArtifactIdentityCalculator.Fingerprint(processing.ProcessedRootSource.Content),
            compiler,
            request.Target,
            request.Options,
            request.Variant,
            dependencies,
            variantConfigurationFingerprint: request.VariantConfiguration?.Fingerprint
            );

        var artifact = new ShaderArtifact(
            new ShaderArtifactId(identity),
            request.Id,
            result.Artifact.Stage,
            result.Artifact.EntryPoint,
            result.Artifact.Format,
            result.Artifact.Data,
            metadata
            );

        _registry.Publish(artifact);

        return artifact;
    }
}
