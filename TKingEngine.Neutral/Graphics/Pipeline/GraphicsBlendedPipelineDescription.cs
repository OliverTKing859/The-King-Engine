namespace TKingEngine.Neutral.Graphics.Pipeline
{
    /// <summary>
    ///     Describes a GPU pipeline with alpha blending enabled and backface culling disabled.
    ///     Suitable for any rendering that requires transparency, such as UI overlays, particles, or decals.
    ///     The Vulkan backend recognises this type and selects the appropriate rasterization
    ///     and blending state without requiring caller knowledge of backend internals.
    /// </summary>
    public sealed record class GraphicsBlendedPipelineDescription : GraphicsPipelineDescription
    {
        public GraphicsBlendedPipelineDescription(string shaderPath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(shaderPath);
            ShaderPath = shaderPath;
        }

        public string ShaderPath { get; }
    }
}
