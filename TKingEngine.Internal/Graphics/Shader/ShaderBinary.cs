using TKingEngine.API.Module.Shader.Stage;

namespace TKingEngine.Internal.Graphics.Shader
{
    /// <summary>
    ///     🧩 TKE-internal shader binary.
    ///     Holds compiled SPIR-V bytes and stage metadata.
    ///     This is NOT <c>VkShaderModule</c> – Vulkan details stay exclusively in the backend.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Created by <c>TKingEngine.Assets</c> from a <see cref="TKingEngine.API.Module.Shader.ShaderAsset"/>.
    ///         Consumed by <c>TKingEngine.Graphics</c> via <c>InternalsVisibleTo</c> to create
    ///         the backend-specific <c>VkShaderModule</c>.
    ///     </para>
    ///     <para>
    ///         The constructor and <see cref="SpirvBytes"/> are <c>internal</c>.
    ///         Only <c>TKingEngine.Assets</c> and <c>TKingEngine.Graphics</c> can access them.
    ///     </para>
    /// </remarks>
    public sealed class ShaderBinary
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PUBLIC – game-visible metadata (read-only, no Vulkan)
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>Shader stage (Vertex / Fragment / Compute).</summary>
        public ShaderStage Stage { get; }

        /// <summary>Entry point function name.</summary>
        public string EntryPoint { get; }

        /// <summary>Logical asset name for diagnostics.</summary>
        public string Name { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // INTERNAL – backend access via InternalsVisibleTo
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     🔒 Raw SPIR-V bytes. Accessible only by <c>TKingEngine.Graphics</c> backend.
        /// </summary>
        internal ReadOnlyMemory<byte> SpirvBytes { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR – internal: only TKingEngine.Assets creates ShaderBinaries
        // ════════════════════════════════════════════════════════════════════════════════

        internal ShaderBinary(
            ShaderStage          stage,
            ReadOnlyMemory<byte> spirvBytes,
            string               name,
            string               entryPoint = "main")
        {
            Stage      = stage;
            SpirvBytes = spirvBytes;
            Name       = name;
            EntryPoint = entryPoint;
        }
    }
}
