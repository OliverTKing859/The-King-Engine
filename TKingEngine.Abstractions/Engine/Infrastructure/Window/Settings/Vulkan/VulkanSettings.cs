namespace TKingEngine.Abstractions.Engine.Infrastructure.Window.Settings.Vulkan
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
        public int VulkanMinorVersion { get; init; } = 4;

        public bool EnableValidateLayers { get; init; } = true;
    }
}
