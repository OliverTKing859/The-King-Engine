namespace TKingEngine.API.Module.Shader;

public sealed record ShaderDiagnostic(
    ShaderDiagnosticSeverity Severity,
    string                   Code,
    string                   Message,
    ShaderStageKind?         Stage = null,
    int?                     Line = null,
    int?                     Column = null
    );
