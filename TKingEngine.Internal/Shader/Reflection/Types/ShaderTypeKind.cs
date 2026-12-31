namespace TKingEngine.Internal.Shader.Reflection.Types;

/// <summary>Structural kind of a reflected shader type.</summary>
public enum ShaderTypeKind
{
    Unknown,
    Scalar,
    Vector,
    Matrix,
    Array,
    RuntimeArray,
    Structure,
    Image,
    Sampler,
    SampledImage,
    Opaque
}