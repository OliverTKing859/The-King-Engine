using TKingEngine.Internal.Input;
using TKingEngine.Internal.Input.Backend.Device;
using TKingEngine.Internal.Input.Sink;

using TKingEngine.Modules.Input.State;

namespace TKingEngine.Modules.Input.Device
{
    /// <summary>
    ///     🎮 <b>Input device lifecycle boundary</b> responsible for integrating
    ///     backend-provided hardware devices into the engine input pipeline.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <b>device manager</b> coordinates the lifecycle of attached input devices
    ///         and provides the internal boundary between the input module and backend-specific
    ///         device implementations.
    ///     </para>
    ///
    ///     <para>
    ///         🧩 Implementations manage device initialization, runtime polling,
    ///         device ownership, and cleanup without exposing platform-specific
    ///         hardware details to the input runtime.
    ///     </para>
    ///
    ///     <para>
    ///         The manager may additionally receive an optional
    ///         <see cref="IMouseDeltaReset"/> implementation for backend-specific
    ///         mouse delta reset handling.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related components:</i>
    ///         <seealso cref="IInputDeviceCycle"/>
    ///         <seealso cref="IInputState"/>
    ///         <seealso cref="IMouseDeltaReset"/>
    ///     </para>
    /// </remarks>
    internal interface IInputDeviceManager
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // INITIALIZATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🟢 Initializes all attached input devices and connects their state events
        ///     to the supplied <see cref="IInputSink"/>.
        /// </summary>
        /// <param name="sink">
        ///     📦 <i>Input event sink receiving device-generated events.</i>
        /// </param>
        void Initialize(IInputSink sink);

        // ════════════════════════════════════════════════════════════════════════════════
        // POLLING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔄 Polls all attached input devices and updates the supplied
        ///     <see cref="IInputState"/> with their current input state.
        /// </summary>
        /// <param name="state">
        ///     📦 <i>Input state container receiving the current device state.</i>
        /// </param>
        void Poll();

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Releases all resources owned by the input device manager
        ///     and its attached devices.
        /// </summary>
        void Dispose();

        // ════════════════════════════════════════════════════════════════════════════════
        // DEVICE ATTACHMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📦 Attaches the backend-provided input devices to the manager.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         The supplied device collection becomes the set of devices managed
        ///         by this instance and is expected to be attached before initialization.
        ///     </para>
        /// </remarks>
        /// <param name="deviceCycle">
        ///     📚 <i>Read-only collection of input devices to manage.</i>
        /// </param>
        void AttachDevices(IReadOnlyList<IInputDeviceCycle> deviceCycle);

        // ════════════════════════════════════════════════════════════════════════════════
        // DELTA CONTROL ATTACHMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖱️ Attaches the optional backend control used to reset mouse delta state.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         The control provides an internal connection to backend-specific
        ///         mouse delta reset functionality.
        ///     </para>
        ///
        ///     <para>
        ///         A <see langword="null"/> control represents a backend or platform
        ///         without available mouse delta reset functionality.
        ///     </para>
        /// </remarks>
        /// <param name="mouseResetDelta">
        ///     🖱️ <i>Optional backend mouse delta reset control.</i>
        /// </param>
        void AttachDeltaControl(IMouseDeltaReset mouseResetDelta);
    }
}
