namespace TKingEngine.Internal.Shader.Reflection.Validation;

/// <summary>Outcome status of a shader program interface validation run.</summary>
public enum ShaderProgramInterfaceValidationStatus
{
    Valid,
    Invalid,
    Incomplete,
    Unsupported
}