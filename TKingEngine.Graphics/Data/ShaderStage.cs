namespace TKingEngine.Graphics.Data
{
    /// <summary>
    ///     Identifies the backend-neutral programmable shader stage represented by a shader asset.
    /// </summary>
    internal enum ShaderStage
    {
        Vertex,
        TessellationControl,
        TessellationEvaluation,
        Geometry,
        Fragment,
        Compute
    }
}
