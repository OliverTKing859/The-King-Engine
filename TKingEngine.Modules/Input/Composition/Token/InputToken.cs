using TKingEngine.Modules.Input.Device.Type;

namespace TKingEngine.Modules.Input.Composition.Token
{
    /// <summary>
    ///     📋 Immutable value type representing a single engine input identifier.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📦 An <see cref="InputToken"/> combines an input device category with
    ///         its device-specific integer code into one input identifier.
    ///     </para>
    ///
    ///     <para>
    ///         The token provides a common representation for hardware inputs used
    ///         throughout the input composition and analysis pipeline.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="InputDeviceType"/>
    ///         <seealso cref="InputChord"/>
    ///     </para>
    /// </remarks>
    internal readonly record struct InputToken
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📄 Gets the originating input device category.</summary>
        public InputDeviceType Device { get; }

        /// <summary>📄 Gets the device-specific input code.</summary>
        public int Code { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputToken"/> struct.
        /// </summary>
        /// <param name="device">🧩 <i>Input device category associated with the token.</i></param>
        /// <param name="code">📦 <i>Device-specific integer code identifying the input.</i></param>
        public InputToken(InputDeviceType device, int code)
        {
            Device = device;
            Code   = code;
        }
    }
}
