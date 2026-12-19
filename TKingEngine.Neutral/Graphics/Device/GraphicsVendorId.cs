namespace TKingEngine.Neutral.Graphics.Device
{
    /// <summary>
    ///     Identifies a graphics hardware vendor by its numeric PCI vendor identifier.
    /// </summary>
    /// <remarks>
    ///     Wraps the raw PCI vendor ID without normalization, preserving the original value
    ///     for unknown or unrecognized manufacturers.
    ///     Well-known vendors are exposed as static constants; unrecognized identifiers
    ///     fall back to a hexadecimal display representation.
    /// </remarks>
    public readonly struct GraphicsVendorId : IEquatable<GraphicsVendorId>
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // WELL-KNOWN VENDOR CONSTANTS
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>Vendor ID is absent or could not be determined.</summary>
        public static readonly GraphicsVendorId Unknown   = new(0x0000);

        /// <summary>Advanced Micro Devices — PCI vendor ID 0x1002.</summary>
        public static readonly GraphicsVendorId AMD       = new(0x1002);

        /// <summary>NVIDIA Corporation — PCI vendor ID 0x10DE.</summary>
        public static readonly GraphicsVendorId NVIDIA    = new(0x10DE);

        /// <summary>Intel Corporation — PCI vendor ID 0x8086.</summary>
        public static readonly GraphicsVendorId Intel     = new(0x8086);

        /// <summary>
        ///     Microsoft Corporation — PCI vendor ID 0x1414.
        ///     Used by the WARP software rasterizer.
        /// </summary>
        public static readonly GraphicsVendorId Microsoft = new(0x1414);

        /// <summary>
        ///     Qualcomm Incorporated — PCI vendor ID 0x5143.
        ///     Reported by Adreno GPU drivers on Vulkan.
        /// </summary>
        public static readonly GraphicsVendorId Qualcomm  = new(0x5143);

        /// <summary>Apple Inc. — PCI vendor ID 0x106B.</summary>
        public static readonly GraphicsVendorId Apple     = new(0x106B);

        // ════════════════════════════════════════════════════════════════════════════════
        // BACKING VALUE
        // ════════════════════════════════════════════════════════════════════════════════

        private readonly uint _value;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════

        public GraphicsVendorId(uint value)
        {
            _value = value;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>The raw numeric PCI vendor identifier.</summary>
        public uint Value => _value;

        /// <summary>
        ///     Whether this identifier is explicitly recognized by TKingEngine.
        /// </summary>
        /// <remarks>
        ///     <see langword="false"/> does not indicate an invalid or non-existent device;
        ///     it means the vendor is not among those registered in the engine's known-vendor table.
        /// </remarks>
        public bool IsKnown
            => _value == AMD._value
            || _value == NVIDIA._value
            || _value == Intel._value
            || _value == Microsoft._value
            || _value == Qualcomm._value
            || _value == Apple._value;

        /// <summary>
        ///     A human-readable display name for this vendor.
        ///     For unrecognized identifiers, returns a hexadecimal representation of the raw value.
        /// </summary>
        public string DisplayName => _value switch
        {
            0x0000 => "Unknown",
            0x1002 => "AMD",
            0x10DE => "NVIDIA",
            0x8086 => "Intel",
            0x1414 => "Microsoft",
            0x5143 => "Qualcomm",
            0x106B => "Apple",
            _      => $"0x{_value:X4}"
        };

        // ════════════════════════════════════════════════════════════════════════════════
        // EQUALITY
        // ════════════════════════════════════════════════════════════════════════════════

        public bool Equals(GraphicsVendorId other)  => _value == other._value;
        public override bool Equals(object? obj)    => obj is GraphicsVendorId other && Equals(other);
        public override int  GetHashCode()          => _value.GetHashCode();

        public static bool operator ==(GraphicsVendorId left, GraphicsVendorId right) =>  left.Equals(right);
        public static bool operator !=(GraphicsVendorId left, GraphicsVendorId right) => !left.Equals(right);

        // ════════════════════════════════════════════════════════════════════════════════
        // STRING
        // ════════════════════════════════════════════════════════════════════════════════

        public override string ToString() => DisplayName;
    }
}
