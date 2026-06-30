using TKingEngine.Abstractions.Infrastructure.Input.API.SilkNet.Devices.Type;

namespace TKingEngine.Abstractions.Module.Input.Composition
{
    /// <summary>
    ///     ⚙️ Represents a single atomic input unit originating from a specific device.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         An <see cref="InputToken"/> abstracts raw device input into a unified format,
    ///         allowing the engine to process keyboard, mouse, and gamepad input consistently.
    ///     </para>
    ///
    ///     <para>
    ///         This structure is immutable and optimized for high-performance comparisons
    ///         within the input pipeline.
    ///     </para>
    ///
    ///     <para>
    ///         Part of the Abstraction Layer (<see cref="Abstractions"/>).
    ///     </para>
    /// </remarks>
    public readonly record struct InputToken
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>📦 Gets the type of the originating input device.</summary>
        public InputDeviceType Device { get; }

        /// <summary>🔢 Gets the device-specific input code.</summary>
        public int Code { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Initializes a new instance of the <see cref="InputToken"/> struct.
        /// </summary>
        /// <param name="device">The source input device type.</param>
        /// <param name="code">The device-specific input code.</param>
        public InputToken(InputDeviceType device, int code)
        {
            Device = device;
            Code = code;
        }
    }
}
