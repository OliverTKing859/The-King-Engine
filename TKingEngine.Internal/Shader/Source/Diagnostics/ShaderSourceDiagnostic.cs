using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Internal.Shader.Source.Diagnostics;

/// <summary>A diagnostic emitted during shader source resolution or processing.</summary>
public sealed record ShaderSourceDiagnostic(
    ShaderSourceDiagnosticSeverity Severity,
    string                         Message,
    ShaderSourceUnitId?            SourceUnit = null,
    int?                           Line = null,
    int?                           Column = null,
    string?                        Code = null
    );