using TKingEngine.API.Module.Shader.Stage;

namespace TKingEngine.API.Module.Shader
{
    /// <summary>
    ///     📦 Immutable public-facing representation of a compiled shader asset.
    /// </summary>
    /// <remarks>
    ///     Produced by <c>TKingEngine.Assets.AssetLoader</c> and submitted to the engine
    ///     via <c>IGraphics</c>. Contains only engine-agnostic data – no Vulkan types.
    /// </remarks>
    public sealed class ShaderAsset
    {
        /// <summary>SPIR-V binary bytes.</summary>
        public ReadOnlyMemory<byte> Spirv { get; }

        /// <summary>Shader stage this binary belongs to.</summary>
        public ShaderStage Stage { get; }

        /// <summary>Shader entry point function name.</summary>
        public string EntryPoint { get; }

        /// <summary>Logical asset name used for diagnostics.</summary>
        public string Name { get; }

        public ShaderAsset(
            ReadOnlyMemory<byte> spirv,
            ShaderStage stage,
            string name,
            string entryPoint = "main"
            )
        {
            Spirv = spirv;
            Stage = stage;
            Name = name;
            EntryPoint = entryPoint;
        }
    }
}
