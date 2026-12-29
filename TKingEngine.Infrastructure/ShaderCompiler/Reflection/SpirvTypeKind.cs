namespace TKingEngine.Infrastructure.ShaderCompiler.Reflection;

/// <summary>
///     SPIR-V type classification used by the shader type domain model.
/// </summary>
internal enum SpirvTypeKind
{
    Unknown,
    Bool,
    Int,
    Float,
    Vector,
    Matrix,
    Image,
    Sampler,
    SampledImage,
    Array,
    RuntimeArray,
    Structure,
    Pointer,
    Opaque
}