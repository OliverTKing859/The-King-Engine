namespace TKingEngine.Internal.Shader.Stage
{
    /// <summary>
    ///     Identifies the programmable shader stage represented by a shader asset or compiled artifact.
    /// </summary>
    public enum ShaderStage
    {
        Vertex,
        TessellationControl,
        TessellationEvaluation,
        Geometry,
        Fragment,
        Compute
    }
}
