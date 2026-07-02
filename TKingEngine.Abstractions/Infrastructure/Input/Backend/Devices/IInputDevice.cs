using TKingEngine.Abstractions.Module.Input.State;

namespace TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices
{
    /// <summary>
    ///     ⚙️ Generic abstraction for all input devices in the engine.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Implementations of <see cref="IInputDevice"/> encapsulate platform-specific input systems
    ///         (e.g. keyboard, mouse, gamepad) and forward events into an <see cref="IInputSink"/>.
    ///     </para>
    ///
    ///     <para>
    ///         Devices may operate in event-driven, polling-based, or hybrid mode depending on
    ///         the underlying platform capabilities.
    ///     </para>
    ///
    ///     <para>
    ///         Lifecycle:
    ///     </para>
    ///
    ///     <list type="bullet">
    ///         <item>
    ///             <description>
    ///                 <see cref="Initialize"/> — prepares the device for usage.
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///                 <see cref="RegisterEvents"/> — connects the device to an input sink.
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///                 <see cref="Poll"/> — performs high-frequency or manual state updates.
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///                 <see cref="IDisposable.Dispose"/> — releases unmanaged resources.
    ///             </description>
    ///         </item>
    ///     </list>
    ///
    ///     <para>
    ///         Part of the Abstraction Layer (<see cref="Abstractions"/>).
    ///     </para>
    /// </remarks>
    public interface IInputDevice :
        IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>📦 Gets the human-readable device name.</summary>
        string Name { get; }

        /// <summary>⚙️ Gets a value indicating whether the device is currently connected.</summary>
        bool IsConnected { get; }

        // ════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════
        /// <summary>⚙️ Initializes the input device.</summary>
        void Initialize();

        /// <summary>
        ///     🔄 Registers event callbacks to the specified input sink.
        /// </summary>
        /// <param name="sink">Target input sink receiving device events.</param>
        void RegisterEvents(
            IInputSink sink
        );

        /// <summary>🔄 Unregisters all previously attached event callbacks.</summary>
        void UnregisterEvents();

        /// <summary>
        ///     🚀 Polls the current input state and forwards it to the given sink.
        /// </summary>
        /// <param name="sink">Target input sink receiving polled input data.</param>
        void Poll(
            IInputSink sink
        );
    }
}
