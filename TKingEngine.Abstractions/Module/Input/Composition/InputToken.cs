using TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices.Type;

namespace TKingEngine.Abstractions.Module.Input.Composition
{
    /// <summary>
    ///     📋 Immutable representation of a single engine input identifier.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         An <see cref="InputToken"/> unifies diverse hardware inputs (keyboard keys, mouse buttons, gamepad triggers)
    ///         into a common data structure for uniform evaluation in the input pipeline.
    ///     </para>
    ///     <para>
    ///         This structure is immutable, lightweight, and Lightweight value type optimized for fast comparisons and storage.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="InputDeviceType"/>
    ///         <seealso cref="InputChord"/>
    ///     </para>
    /// </remarks>
    public readonly record struct InputToken
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📄 Gets the originating hardware device category.</summary>
        public InputDeviceType Device { get; }

        /// <summary>📄 Gets the device-specific hardware button or key code.</summary>
        public int Code { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputToken"/> struct.
        /// </summary>
        /// <param name="device">Source input device type classification.</param>
        /// <param name="code">Device-specific integer identifier code.</param>
        public InputToken(
            InputDeviceType device,
            int             code
            )
        {
            Device = device;
            Code   = code;
        }
    }
}
