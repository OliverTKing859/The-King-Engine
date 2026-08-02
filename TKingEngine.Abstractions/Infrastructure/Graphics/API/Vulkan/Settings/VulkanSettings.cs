using TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Settings;

namespace TKingEngine.Abstractions.Infrastructure.Graphics.API.Vulkan.Settings
{
    /// <summary>
    ///     📦 Configuration settings container for initializing the Vulkan graphics API backend.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Provides fine-grained control over Vulkan instance and device configuration, including API version targeting
    ///         and validation layer activation during initial pipeline boot.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="GraphicsBackendSettings"/>
    ///     </para>
    /// </remarks>
    public sealed class VulkanSettings : GraphicsBackendSettings
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Requested major Vulkan API version.</summary>
        public int VulkanMajorVersion { get; init; } = 1;
        /// <summary>📦 Requested minor Vulkan API version.</summary>
        public int VulkanMinorVersion { get; init; } = 3;
        
        /// <summary>🎚️ Enables or disables Vulkan Khronos validation layers for runtime debugging.</summary>
        public bool EnableValidateLayers { get; init; } = true;
    }
}
