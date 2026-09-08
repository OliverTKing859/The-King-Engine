using System.Reflection;

using TKingEngine.API.Module.Shader;
using TKingEngine.API.Module.Shader.Stage;
using TKingEngine.Internal.Graphics.Shader;

namespace TKingEngine.Assets
{
    /// <summary>
    ///     📂 Loads embedded resource assets from a game assembly by manifest resource name.
    /// </summary>
    /// <remarks>
    ///     Follows the same Assembly.GetManifestResourceStream pattern already established
    ///     in the CyA project. The game passes its own assembly so Assets never assumes
    ///     a fixed project or <c>bin/</c> path.
    /// </remarks>
    public static class AssetLoader
    {
        /// <summary>
        ///     Loads a compiled SPIR-V shader from an embedded resource in the given assembly.
        /// </summary>
        /// <param name="gameAssembly">
        ///     The assembly that owns the embedded resource (typically
        ///     <c>typeof(YourGame).Assembly</c>).
        /// </param>
        /// <param name="manifestResourceName">
        ///     Full manifest resource name, e.g.
        ///     <c>"CyA.assets.base.shaders.triangle.triangle.vert.spv"</c>.
        /// </param>
        /// <param name="stage">The shader stage this binary belongs to.</param>
        /// <param name="entryPoint">SPIR-V entry point (default: <c>"main"</c>).</param>
        /// <returns>
        ///     A <see cref="ShaderAsset"/> ready to be submitted via <c>IGraphics.SubmitShader</c>.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the resource cannot be found in the given assembly.
        /// </exception>
        public static ShaderAsset LoadShader(
            Assembly    gameAssembly,
            string      manifestResourceName,
            ShaderStage stage,
            string      entryPoint = "main"
            )
        {
            using Stream stream = gameAssembly.GetManifestResourceStream(manifestResourceName)
                ?? throw new InvalidOperationException(
                    $"[AssetLoader] Embedded shader not found: '{manifestResourceName}' " +
                    $"in assembly '{gameAssembly.GetName().Name}'. " +
                    $"Ensure the file is marked as EmbeddedResource in the project.");

            byte[] bytes = new byte[stream.Length];
            stream.ReadExactly(bytes);

            return new ShaderAsset(bytes, stage, manifestResourceName, entryPoint);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INTERNAL – converts public ShaderAsset → TKE-internal ShaderModule
        // Only accessible to TKingEngine.Graphics via InternalsVisibleTo on Internal
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     Converts a <see cref="ShaderAsset"/> into a
        ///     <see cref="TKingEngine.Internal.Module.Shader.ShaderModule"/>.
        ///     Called by the engine – not by game code.
        /// </summary>
        public static ShaderBinary ToShaderModule(ShaderAsset asset)
            => new(
                asset.Stage,
                asset.Spirv,
                asset.Name,
                asset.EntryPoint
            );
    }
}
