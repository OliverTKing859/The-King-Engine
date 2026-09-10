using TKingEngine.API.Module.Shader;
using TKingEngine.Modules.Shader.Asset;

namespace TKingEngine.Modules.Shader.Facade
{
    internal sealed class ShaderFacade : IShader
    {
        private readonly ShaderData? data;

        public ShaderFacade(ShaderData? data = null)
        {
            this.data = data;
        }

        public string Path => RequireData().Path;

        public string EntryPoint => RequireData().EntryPoint;

        private ShaderData RequireData()
            => data ?? throw new InvalidOperationException("This shader facade is not bound to a shader resource.");
    }
}
