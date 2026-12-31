namespace TKingEngine.Neutral.Graphics.Device
{
    /// <summary>
    ///     Immutable hardware limits queried from the selected physical device.
    /// </summary>
    /// <remarks>
    ///     All values are populated from <c>VkPhysicalDeviceLimits</c> during physical device selection.
    ///     Values are fixed for the lifetime of the device and never change after logical device creation.
    /// </remarks>
    public sealed record class GraphicsDeviceLimits
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     Maximum width or height for a 2D image.
        ///     Maps to <c>VkPhysicalDeviceLimits.maxImageDimension2D</c>.
        /// </summary>
        public uint  MaxTextureDimension2D { get; init; }

        /// <summary>
        ///     Maximum width, height, or depth for a 3D image.
        ///     Maps to <c>VkPhysicalDeviceLimits.maxImageDimension3D</c>.
        /// </summary>
        public uint  MaxTextureDimension3D { get; init; }

        /// <summary>
        ///     Maximum byte range that can be bound for a single uniform buffer descriptor.
        ///     Maps to <c>VkPhysicalDeviceLimits.maxUniformBufferRange</c>.
        /// </summary>
        public uint  MaxUniformBufferRange { get; init; }

        /// <summary>
        ///     Maximum byte range that can be bound for a single storage buffer descriptor.
        ///     Maps to <c>VkPhysicalDeviceLimits.maxStorageBufferRange</c>.
        /// </summary>
        public uint  MaxStorageBufferRange { get; init; }

        /// <summary>
        ///     Maximum MSAA sample count supported for color framebuffer attachments.
        ///     Derived as the highest set bit in <c>VkPhysicalDeviceLimits.framebufferColorSampleCounts</c>.
        ///     Represents color attachment samples only; depth and stencil attachment limits may differ.
        /// </summary>
        public int   MaxColorSamples       { get; init; }

        /// <summary>
        ///     Maximum sampler anisotropy supported by the physical device.
        ///     Maps to <c>VkPhysicalDeviceLimits.maxSamplerAnisotropy</c>.
        /// </summary>
        public float MaxSamplerAnisotropy  { get; init; }
    }
}
