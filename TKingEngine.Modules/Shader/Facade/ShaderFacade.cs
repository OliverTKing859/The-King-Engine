using TKingEngine.API.Module.Shader;

using TKingEngine.Modules.Shader.Asset;

namespace TKingEngine.Modules.Shader.Facade
{
    internal sealed class ShaderFacade : IShader
    {
        private readonly ShaderData? _data;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ShaderFacade(ShaderData? data = null)
        {
            this._data = data;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SHADER ACCESS
        // ════════════════════════════════════════════════════════════════════════════════
        public string Path
            => RequireData().Path;

        public string EntryPoint
            => RequireData().EntryPoint;

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private ShaderData RequireData()
            => _data ?? throw new InvalidOperationException("This shader facade is not bound to a shader resource.");
    }
}
