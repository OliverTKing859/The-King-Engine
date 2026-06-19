using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Backend.Settings;

namespace TKingEngine.Abstractions.Engine.Infrastructure.Graphics.API.Vulkan.Settings
{
    public sealed class VulkanSettings : GraphicsBackendSettings
    {
        // ════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the requested major Vulkan version.
        /// </summary>
        /// <example>1 for Vulkan 1.x</example>
        public int VulkanMajorVersion { get; init; } = 1;

        /// <summary>
        /// Gets the requested minor Vulkan version.
        /// </summary>
        /// <example>4 for Vulkan 1.4</example>
        public int VulkanMinorVersion { get; init; } = 3;

        public bool EnableValidateLayers { get; init; } = true;
    }
}
