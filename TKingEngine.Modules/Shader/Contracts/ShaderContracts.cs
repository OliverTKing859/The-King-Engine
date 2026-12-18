using TKingEngine.API.Module.Shader;
using TKingEngine.Internal.Composition;

namespace TKingEngine.Modules.Shader.Contracts;

[ModuleServiceContract("Shader", "Material", "Composition")]
internal interface IShaderServices
{
    IShader Shader { get; }
}
