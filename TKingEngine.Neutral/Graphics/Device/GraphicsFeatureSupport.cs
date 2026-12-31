namespace TKingEngine.Neutral.Graphics.Device
{
    /// <summary>
    ///     Immutable record of optional GPU features that were enabled on the logical graphics device.
    /// </summary>
    /// <remarks>
    ///     Properties reflect features actually enabled during logical device creation, not merely
    ///     features supported by the physical device.  A feature that the physical device supports
    ///     but the engine did not request will remain <see langword="false"/>.
    /// </remarks>
    public sealed record class GraphicsFeatureSupport
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     Whether geometry shader stages were enabled on the logical device.
        ///     Requires <c>VkPhysicalDeviceFeatures.geometryShader</c>.
        /// </summary>
        public bool GeometryShaders    { get; init; }

        /// <summary>
        ///     Whether tessellation shader stages were enabled on the logical device.
        ///     Requires <c>VkPhysicalDeviceFeatures.tessellationShader</c>.
        /// </summary>
        public bool TessellationShader { get; init; }

        /// <summary>
        ///     Whether multi-draw indirect commands were enabled on the logical device.
        ///     Requires <c>VkPhysicalDeviceFeatures.multiDrawIndirect</c>.
        /// </summary>
        public bool MultiDrawIndirect  { get; init; }

        /// <summary>
        ///     Whether sampler anisotropic filtering was enabled on the logical device.
        ///     Requires <c>VkPhysicalDeviceFeatures.samplerAnisotropy</c>.
        /// </summary>
        public bool SamplerAnisotropy  { get; init; }

        /// <summary>
        ///     Whether non-solid polygon fill modes (Line, Point) were enabled on the logical device.
        ///     Requires <c>VkPhysicalDeviceFeatures.fillModeNonSolid</c>.
        /// </summary>
        public bool FillModeNonSolid   { get; init; }
    }
}
