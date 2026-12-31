namespace TKingEngine.Internal.Shader.Reflection.Resources;

/// <summary>Resource role of a reflected shader binding.</summary>
public enum ShaderResourceKind
{
    Unknown,
    UniformBuffer,
    StorageBuffer,
    SampledImage,
    StorageImage,
    Sampler,
    CombinedImageSampler,
    TexelBuffer,
    InputAttachment,
    PushConstant,
    AccelerationStructure,
    Opaque
}