namespace TKingEngine.Internal.Shader.Reflection.Results;

/// <summary>Outcome status of a shader reflection run.</summary>
public enum ShaderReflectionStatus
{
    Succeeded,
    Failed,
    Unsupported,
    Invalid,
    Incomplete,
    Cancelled
}