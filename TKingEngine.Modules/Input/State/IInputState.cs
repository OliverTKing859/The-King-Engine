using TKingEngine.Internal.Input.Sink;

using TKingEngine.Modules.Input.State.Axis;
using TKingEngine.Modules.Input.State.Gamepad;
using TKingEngine.Modules.Input.State.Keyboard;
using TKingEngine.Modules.Input.State.Mouse;

namespace TKingEngine.Modules.Input.State
{
    /// <summary>
    ///     🤝 <b>Input state contract</b> providing access to the device-specific
    ///     input states and frame management operations.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📦 Exposes the individual keyboard, mouse, gamepad, and analog axis
    ///         states through read-only properties.
    ///     </para>
    ///
    ///     <para>
    ///         🧩 Inherits <see cref="IInputSink"/> to provide the complete input
    ///         event sink surface for the contained device states.
    ///     </para>
    ///
    ///     <para>
    ///         🩷 Defines the frame lifecycle operations used to advance the
    ///         contained input states.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IKeyboardState"/>
    ///         <seealso cref="IMouseState"/>
    ///         <seealso cref="IGamepadState"/>
    ///         <seealso cref="IAxisState"/>
    ///     </para>
    /// </remarks>
    internal interface IInputState : IInputSink
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>⌨️ Keyboard input state.</summary>
        IKeyboardState Keyboard { get; }

        /// <summary>🖱️ Mouse input state.</summary>
        IMouseState    Mouse    { get; }

        /// <summary>🎮 Gamepad button input state.</summary>
        IGamepadState  Gamepad  { get; }

        /// <summary>🕹️ Gamepad analog axis input state.</summary>
        IAxisState     Axis     { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Commits the current state of all contained input devices for the current frame.</summary>
        void CommitFrame();

        /// <summary>🔄 Finalizes processing for all contained input device states.</summary>
        void EndFrame();
    }
}
