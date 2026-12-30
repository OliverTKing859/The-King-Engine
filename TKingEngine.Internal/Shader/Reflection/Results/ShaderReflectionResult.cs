using System.Collections.ObjectModel;

using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Reflection.Diagnostics;
using TKingEngine.Internal.Shader.Reflection.EntryPoints;
using TKingEngine.Internal.Shader.Reflection.Reflectors;

namespace TKingEngine.Internal.Shader.Reflection.Results;

/// <summary>Complete result of a shader reflection run for one artifact.</summary>
public sealed class ShaderReflectionResult
{
    public ShaderReflectionResultId Id { get; }
    public ShaderArtifactId Artifact { get; }
    public ShaderReflectionSchemaVersion Schema { get; }
    public ShaderReflectorIdentity Reflector { get; }
    public ShaderReflectionStatus Status { get; }
    public IReadOnlyList<ShaderEntryPointReflection> EntryPoints { get; }
    public IReadOnlyList<ShaderReflectionDiagnostic> Diagnostics { get; }

    public ShaderReflectionResult(
        ShaderReflectionResultId                 id,
        ShaderArtifactId                         artifact,
        ShaderReflectionSchemaVersion            schema,
        ShaderReflectorIdentity                  reflector,
        ShaderReflectionStatus                   status,
        IEnumerable<ShaderEntryPointReflection>  entryPoints,
        IEnumerable<ShaderReflectionDiagnostic>? diagnostics = null
        )
    {
        if (!id.IsValid || !artifact.IsValid || !schema.IsValid || !reflector.IsValid)
            throw new ArgumentException(
                "Reflection identity metadata is invalid."
                );

        Id          = id;
        Artifact    = artifact;
        Schema      = schema;
        Reflector   = reflector;
        Status      = status;
        EntryPoints = new ReadOnlyCollection<ShaderEntryPointReflection>((entryPoints ?? throw new ArgumentNullException(nameof(entryPoints))).ToArray());
        Diagnostics = new ReadOnlyCollection<ShaderReflectionDiagnostic>((diagnostics ?? Enumerable.Empty<ShaderReflectionDiagnostic>()).ToArray());
    }
}