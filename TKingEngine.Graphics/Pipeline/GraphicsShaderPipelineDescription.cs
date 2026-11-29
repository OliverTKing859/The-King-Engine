namespace TKingEngine.Graphics.Pipeline
{
    /// <summary>
    ///     Describes a shader-backed pipeline selection using a backend-neutral shader asset path.
    /// </summary>
    internal sealed record class GraphicsShaderPipelineDescription : GraphicsPipelineDescription
    {
        public GraphicsShaderPipelineDescription(string shaderPath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(shaderPath);

            ShaderPath = shaderPath;
        }

        public string ShaderPath { get; }
    }
}
