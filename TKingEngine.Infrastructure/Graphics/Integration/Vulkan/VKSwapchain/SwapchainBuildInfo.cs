using Silk.NET.Vulkan;

using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VKSwapchain.VkSwapchain;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VKSwapchain
{
    /// <summary>
    ///     📋 Immutable data container holding all requirements to construct or recreate a <see cref="VulkanSwapchain"/>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Captures surface properties, frame dimensions, format preferences, and queue family indices.
    ///         Passed by-value so higher-level managers can safely capture configuration state without holding persistent GPU object references.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="VulkanSwapchain"/>
    ///     </para>
    /// </remarks>
    internal readonly struct SwapchainBuildInfo
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🪞 Target OS window surface handle for swapchain presentation.</summary>
        public SurfaceKHR             Surface        { get; init; }

        /// <summary>📦 Surface capabilities, limits, and image extent boundaries.</summary>
        public SurfaceCapabilitiesKHR Capabilities   { get; init; }

        /// <summary>🎨 Supported pixel formats and color spaces for the surface.</summary>
        public SurfaceFormatKHR[]     Formats        { get; init; }

        /// <summary>🔄️ Supported presentation modes (e.g., V-Sync, Immediate, Mailbox).</summary>
        public PresentModeKHR[]       PresentModes   { get; init; }

        /// <summary>⛓️ Previous swapchain handle reused during recreation to retire old resources.</summary>
        public SwapchainKHR           OldSwapchain   { get; init; }

        /// <summary>📋 Fallback pixel width if current surface extent is undefined.</summary>
        public uint                   FallbackWidth  { get; init; }

        /// <summary>📋 Fallback pixel height if current surface extent is undefined.</summary>
        public uint                   FallbackHeight { get; init; }

        /// <summary>🚦 Queue family index supporting graphics operations.</summary>
        public uint                   GraphicsFamily { get; init; }

        /// <summary>🎯 Queue family index supporting presentation to the surface.</summary>
        public uint                   PresentFamily  { get; init; }

        /// <summary>🔼 Whether presentation synchronizes to the display refresh.</summary>
        public bool                   VSync          { get; init; }
    }
}
