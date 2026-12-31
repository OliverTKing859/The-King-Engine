namespace TKingEngine.Internal.Shader.Reflection.Types;

/// <summary>Availability state of a reflected piece of shader information.</summary>
public enum ShaderInformationAvailability
{
    Known,
    Unknown,
    Unsupported,
    Unavailable
}