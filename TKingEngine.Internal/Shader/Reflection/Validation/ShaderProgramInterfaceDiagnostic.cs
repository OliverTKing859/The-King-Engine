using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Reflection.Diagnostics;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Internal.Shader.Reflection.Validation;

/// <summary>A diagnostic emitted during shader program interface validation.</summary>
public sealed record ShaderProgramInterfaceDiagnostic(
    ShaderReflectionDiagnosticSeverity Severity,
    string                             Code,
    string                             Message,
    ShaderStage?                       Stage = null,
    string?                            EntryPoint = null,
    ShaderArtifactId?                  Artifact = null,
    string?                            ResourceName = null
    );