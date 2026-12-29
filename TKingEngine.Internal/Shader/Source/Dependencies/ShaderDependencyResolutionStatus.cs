namespace TKingEngine.Internal.Shader.Source.Dependencies;

/// <summary>Resolution status of a shader source dependency.</summary>
public enum ShaderDependencyResolutionStatus
{
    Resolved,
    Missing,
    Invalid,
    CycleDetected,
    ProcessingFailed
}