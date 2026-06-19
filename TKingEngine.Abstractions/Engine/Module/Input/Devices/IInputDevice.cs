using TKingEngine.Abstractions.Engine.Module.Input.State;

namespace TKingEngine.Abstractions.Engine.Module.Input.Devices
{
    /// <summary>
    /// Represents a generic input device abstraction.
    /// </summary>
    /// <remarks>
    /// Implementations of <see cref="IInputDevice"/> encapsulate platform-specific input systems
    /// (e.g. keyboard, mouse, gamepad) and forward events to an <see cref="IInputSink"/>.
    /// Devices may use either event-driven input,
    /// polling-based input, or a hybrid approach.
    ///
    /// Lifecycle:
    /// - <see cref="Initialize"/> must be called before usage
    /// - <see cref="RegisterEvents"/> connects the device to an input sink
    /// - <see cref="Poll"/> is used for manual or high-frequency analog input updates
    /// - <see cref="Dispose"/> cleans up unmanaged resources
    ///
    /// Part of the Abstraction Layer (<see cref="Abstractions"/>).
    /// </remarks>
    public interface IInputDevice : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the human-readable device name.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Gets a value indicating whether the device is currently connected.
        /// </summary>
        bool IsConnected { get; }

        // ════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes the input device.
        /// </summary>
        void Initialize();

        /// <summary>
        /// Registers event callbacks to the specified input sink.
        /// </summary>
        /// <param name="sink">The target input sink.</param>
        void RegisterEvents(IInputSink sink);

        /// <summary>
        /// Unregisters all previously attached event callbacks.
        /// </summary>
        void UnregisterEvents();

        /// <summary>
        /// Polls the current input state and forwards it to the given sink.
        /// </summary>
        /// <param name="sink">The target input sink.</param>
        void Poll(IInputSink sink);
    }
}
