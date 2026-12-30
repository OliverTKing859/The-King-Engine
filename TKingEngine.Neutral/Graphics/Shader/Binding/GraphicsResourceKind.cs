namespace TKingEngine.Neutral.Graphics.Shader.Binding;

/// <summary>
///     Backend-neutral classification of the resource a binding refers to.
/// </summary>
public enum GraphicsResourceKind
{
    UniformBuffer,
    StorageBuffer,
    SampledImage,
    StorageImage,
    Sampler,
    CombinedImageSampler,
    TexelBuffer,
    InputAttachment,
    AccelerationStructure,
    Opaque
}
