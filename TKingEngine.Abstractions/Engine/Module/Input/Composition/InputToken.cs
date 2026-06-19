using TKingEngine.Abstractions.Engine.Module.Input.Devices.Type;

namespace TKingEngine.Abstractions.Engine.Module.Input.Composition
{
    /// <summary>
    /// Represents a single atomic input unit coming from a specific device.
    /// </summary>
    /// <remarks>
    /// An <see cref="InputToken"/> abstracts raw device input into a unified format,
    /// allowing the engine to process keyboard, mouse, and gamepad input consistently.
    ///
    /// This structure is immutable and designed for high-performance comparisons.
    /// Part of the Abstraction Layer (<see cref="Abstractions"/>).
    /// </remarks>
    public readonly record struct InputToken
    {
        /// <summary>
        /// Gets the type of the input device.
        /// </summary>
        public InputDeviceType Device { get; }

        /// <summary>
        /// Gets the device-specific input code.
        /// </summary>
        public int Code { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of the <see cref="InputToken"/> struct.
        /// </summary>
        /// <param name="device">The source input device.</param>
        /// <param name="code">The device-specific input code.</param>
        public InputToken(InputDeviceType device, int code)
        {
            Device = device;
            Code = code;
        }
    }
}
