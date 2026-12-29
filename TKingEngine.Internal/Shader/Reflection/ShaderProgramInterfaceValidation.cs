using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Internal.Shader.Reflection;

public enum ShaderProgramInterfaceValidationStatus
{
    Valid,
    Invalid,
    Incomplete,
    Unsupported
}

public sealed record ShaderProgramInterfaceDiagnostic(
    ShaderReflectionDiagnosticSeverity Severity,
    string                             Code,
    string                             Message,
    ShaderStage?                       Stage = null,
    string?                            EntryPoint = null,
    ShaderArtifactId?                  Artifact = null,
    string?                            ResourceName = null
);

public sealed class ShaderProgramInterfaceValidationResult
{

    public ShaderProgramDomainId Program { get; }
    public string CompositionFingerprint { get; }
    public ShaderProgramInterfaceValidationStatus Status { get; }
    public IReadOnlyList<ShaderArtifactId> Artifacts { get; }
    public IReadOnlyList<ShaderProgramInterfaceDiagnostic> Diagnostics { get; }
    public bool IsValid => Status == ShaderProgramInterfaceValidationStatus.Valid;
    public ShaderProgramInterfaceValidationResult(
        ShaderProgramDomainId                         program,
        string                                        compositionFingerprint,
        ShaderProgramInterfaceValidationStatus        status,
        IEnumerable<ShaderArtifactId>                 artifacts,
        IEnumerable<ShaderProgramInterfaceDiagnostic> diagnostics
    )
    {
        Program                = program;
        CompositionFingerprint = compositionFingerprint;
        Status                 = status;
        Artifacts              = artifacts.ToArray();
        Diagnostics            = diagnostics.ToArray();
    }
}
