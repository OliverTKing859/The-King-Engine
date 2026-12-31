using System.Security.Cryptography;
using System.Text;

using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Reflection.Diagnostics;
using TKingEngine.Internal.Shader.Reflection.EntryPoints;
using TKingEngine.Internal.Shader.Reflection.Reflectors;
using TKingEngine.Internal.Shader.Reflection.Results;

namespace TKingEngine.Modules.Shader.Reflection;

internal interface IShaderReflectionService
{
    ShaderReflectionResult Reflect(
        IShaderArtifact   artifact,
        CancellationToken cancellationToken = default
        );
}

internal sealed class ShaderReflectionService : IShaderReflectionService
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly IReadOnlyList<IShaderReflector> _reflectors;
    private readonly IShaderReflectionRegistry       _registry;

    // ════════════════════════════════════════════════════════════════════════════════
    // CONSTRUCTOR
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderReflectionService(
        IEnumerable<IShaderReflector> reflectors,
        IShaderReflectionRegistry     registry
        )
    {
        ArgumentNullException.ThrowIfNull(reflectors);
        _reflectors = reflectors.ToArray();
        _registry   = registry ?? throw new ArgumentNullException(nameof(registry));
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // REFLECTION
    // ════════════════════════════════════════════════════════════════════════════════
    public ShaderReflectionResult Reflect(
        IShaderArtifact   artifact,
        CancellationToken cancellationToken = default
        )
    {
        ArgumentNullException.ThrowIfNull(artifact);
        cancellationToken.ThrowIfCancellationRequested();

        IShaderReflector? reflector = _reflectors.FirstOrDefault(candidate =>
            candidate.Descriptor.IsAvailable
            && candidate.Descriptor.Formats.Contains(artifact.Format)
        );
        if (reflector is null)
        {
            var unsupported = new ShaderReflectionResult(
                CreateIdentity(artifact, new ShaderReflectorIdentity(
                    "none",
                    "none",
                    "0"
                    )
                ),
                artifact.Id,
                new ShaderReflectionSchemaVersion(1, 0),
                new ShaderReflectorIdentity(
                    "none",
                    "none",
                    "0"
                    ),
                ShaderReflectionStatus.Unsupported,
                Array.Empty<ShaderEntryPointReflection>(),
                new[]
                {
                    new ShaderReflectionDiagnostic(
                        ShaderReflectionDiagnosticSeverity.Error,
                        "NoReflector",
                        $"No reflector supports artifact format '{artifact.Format.Value}'.",
                        Artifact: artifact.Id
                        )
                }
                );
            _registry.Publish(unsupported);

            return unsupported;
        }

        ShaderReflectionResult raw = reflector.Reflect(artifact, cancellationToken);
        ShaderReflectionResult result = new(
            CreateIdentity(artifact, reflector.Descriptor.Identity),
            artifact.Id,
            raw.Schema,
            reflector.Descriptor.Identity,
            raw.Status,
            raw.EntryPoints,
            raw.Diagnostics
            );
        _registry.Publish(result);

        return result;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPER METHODS
    // ════════════════════════════════════════════════════════════════════════════════
    private static ShaderReflectionResultId CreateIdentity(
        IShaderArtifact         artifact,
        ShaderReflectorIdentity reflector
        )
    {
        string input = $"{artifact.Id.Value}\0{reflector.Id}\0{reflector.Technology}\0{reflector.Version}\01.0";

        return new ShaderReflectionResultId(
            $"sha256:{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(input))).ToLowerInvariant()}"
            );
    }
}

internal sealed class ShaderReflectionRegistry : IShaderReflectionRegistry
{
    // ════════════════════════════════════════════════════════════════════════════════
    // FIELDS
    // ════════════════════════════════════════════════════════════════════════════════
    private readonly Dictionary<ShaderReflectionResultId, ShaderReflectionResult> _results = new();
    private readonly Dictionary<ShaderArtifactId, ShaderReflectionResultId>       _byArtifact = new();
    private readonly object                                                       _lock = new();

    // ════════════════════════════════════════════════════════════════════════════════
    // REFLECTION REGISTRY
    // ════════════════════════════════════════════════════════════════════════════════
    public void Publish(ShaderReflectionResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        lock (_lock)
        {
            _results[result.Id] = result;
            _byArtifact[result.Artifact] = result.Id;
        }
    }

    public bool TryGet(ShaderReflectionResultId id, out ShaderReflectionResult result)
    {
        lock (_lock)
            return _results.TryGetValue(id, out result!);
    }

    public bool TryGetForArtifact(ShaderArtifactId artifact, out ShaderReflectionResult result)
    {
        lock (_lock)
        {
            result = null!;
            if (!_byArtifact.TryGetValue(artifact, out ShaderReflectionResultId id))
                return false;

            if (_results.TryGetValue(id, out ShaderReflectionResult? found))
            {
                result = found;

                return true;
            }

            return false;
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // RESOURCE LIFECYCLE
    // ════════════════════════════════════════════════════════════════════════════════
    public void Clear()
    {
        lock (_lock)
        {
            _results.Clear();
            _byArtifact.Clear();
        }
    }
}
