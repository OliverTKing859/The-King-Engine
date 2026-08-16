using TKingEngine.Internal.Input.Backend.Device;
using TKingEngine.Internal.Input.Sink.Mouse.Control;
using TKingEngine.Modules.Input.State;

namespace TKingEngine.Modules.Input.Device
{
    /// <summary>
    ///     🎮 <b>Input device lifecycle abstraction</b> responsible for attaching,
    ///     configuring, and managing hardware input devices within the engine input pipeline.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="IInputDeviceManager"/> defines the internal device management boundary
    ///         between the input module and concrete hardware input backends.
    ///     </para>
    ///     <para>
    ///         Implementations are responsible for integrating backend-provided devices
    ///         and optional hardware-specific controls without exposing platform-specific
    ///         implementation details to the input runtime.
    ///     </para>
    /// </remarks>
    internal interface IInputDeviceManager
    {
        void Initialize(IInputState state);

        void Poll(IInputState state);

        void Dispose();

        /// <summary>
        ///     📦 Attaches a collection of hardware input devices to the manager.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Must be invoked prior to <see cref="IInitializable.Initialize"/> to register active hardware devices into the pipeline.
        ///     </para>
        /// </remarks>
        /// <param name="deviceCycle">📚 <i>Read-only list of hardware input devices to integrate into the input loop.</i></param>
        void AttachDevices(IReadOnlyList<IInputDeviceCycle> deviceCycle);

        /// <summary>
        ///     🔌 Wires the backend mouse delta reset controller into the input facade.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Internal backend wiring is managed entirely without exposing
        ///         platform-specific reset logic to external engine modules.
        ///     </para>
        ///     <para>
        ///         If the current platform or backend does not support delta resetting, this method acts as a safe no-op.
        ///     </para>
        /// </remarks>
        /// <param name="deltaControl">🖱️ <i>Optional mouse delta control instance for resetting hardware pointer motion.</i></param>
        void AttachDeltaControl(IMouseDeltaControl control);
    }
}
