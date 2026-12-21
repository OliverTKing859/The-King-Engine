using TKingEngine.API.Module.Shader;

using TKingEngine.Internal.Composition;

namespace TKingEngine.Modules.Shader.Contracts;

[ModuleContractPolicy("Shader", "Material", "Composition")]
public interface IShaderContract
{
    IShader Shader { get; }
}
