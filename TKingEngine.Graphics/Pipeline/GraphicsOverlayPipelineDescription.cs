namespace TKingEngine.Graphics.Pipeline
{
    /// <summary>
    ///     Describes an overlay pipeline: alpha blending enabled, backface culling disabled.
    ///     Used for UI overlay rendering independent of any specific UI backend.
    ///     The Vulkan backend recognises this type and selects overlay-appropriate state
    ///     without requiring any UI-backend knowledge.
    /// </summary>
    internal sealed record class GraphicsOverlayPipelineDescription : GraphicsPipelineDescription
    {
        public GraphicsOverlayPipelineDescription(string shaderPath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(shaderPath);
            ShaderPath = shaderPath;
        }

        public string ShaderPath { get; }
    }
}
