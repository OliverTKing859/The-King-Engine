using TKingEngine.Internal.Shader.Domain;

namespace TKingEngine.Internal.Shader.Reflection.Validation;

/// <summary>Result of validating the composed interface of a shader program.</summary>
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