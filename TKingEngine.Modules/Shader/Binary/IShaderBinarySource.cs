using TKingEngine.Graphics.Data;

namespace TKingEngine.Modules.Shader.Binary
{
    /// <summary>
    ///     Exposes shader binaries required by runtime graphics initialization.
    /// </summary>
    internal interface IShaderBinarySource
    {
        ShaderBinary RequireStage(ShaderStage stage);
    }
}
