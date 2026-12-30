using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Internal.Shader.Reflection.Diagnostics;

/// <summary>A diagnostic emitted during shader reflection.</summary>
public sealed record ShaderReflectionDiagnostic(
    ShaderReflectionDiagnosticSeverity Severity,
    string                             Code,
    string                             Message,
    ShaderStage?                       Stage = null,
    string?                            EntryPoint = null,
    ShaderArtifactId?                  Artifact = null
    );