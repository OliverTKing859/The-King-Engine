using TKingEngine.API.Module.Shader.Stage;
using TKingEngine.Internal.Graphics.Shader;

namespace TKingEngine.Assets
{
    /// <summary>
    ///     🔨 Contract for compiling GLSL/HLSL shader source into a SPIR-V <see cref="ShaderBinary"/>.
    /// </summary>
    /// <remarks>
    ///     Implementations (e.g. GLSLang, Shaderc, DXC) live in a separate project.
    ///     This interface is part of the Asset pipeline – not the Vulkan backend.
    ///     No Vulkan resources are created here.
    /// </remarks>
    internal interface IShaderCompiler
    {
        /// <summary>
        ///     Compiles GLSL source into a SPIR-V <see cref="ShaderBinary"/>.
        /// </summary>
        /// <param name="glslSource">Raw GLSL source code.</param>
        /// <param name="stage">Target shader stage.</param>
        /// <param name="name">Logical shader name for diagnostics.</param>
        /// <param name="entryPoint">Entry point function (default: <c>"main"</c>).</param>
        ShaderBinary Compile(
            string glslSource,
            ShaderStage stage,
            string name,
            string entryPoint = "main");
    }
}
