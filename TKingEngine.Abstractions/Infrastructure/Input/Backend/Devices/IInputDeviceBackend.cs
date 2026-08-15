using TKingEngine.Abstractions.Module.Input.State;

namespace TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices
{
    /// <summary>
    ///     🤝 Generic abstraction interface for all input hardware devices within the engine.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Defines the foundational contract for hardware input devices independent of the underlying backend implementation.
    ///         It enables uniform device initialization, lifecycle management, and event forwarding into an <see cref="IInputSink"/>.
    ///     </para>
    ///     <para>
    ///         The execution sequence for an input device lifecycle follows a structured progression:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="Initialize"/></term>
    ///                 <description>🟢 <i>Prepares internal hardware bindings and backend device states.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="RegisterEvents"/></term>
    ///                 <description>🔌 <i>Connects hardware event callbacks to the active input sink.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Poll"/></term>
    ///                 <description>🔄 <i>Performs device-specific polling when required and forwards the collected input state into the active input sink.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="UnregisterEvents"/></term>
    ///                 <description>🧹 <i>Detaches active callbacks from the sink to prevent dangling handlers.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="IDisposable.Dispose"/></term>
    ///                 <description>🧹 <i>Releases unmanaged backend handles and device resources.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IInputSink"/>
    ///         <seealso cref="IDisposable"/>
    ///     </para>
    /// </remarks>
    public interface IInputDeviceBackend : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📄 Human-readable identifier of the hardware device.</summary>
        string Name { get; }

        /// <summary>🚩 Indicates whether the underlying physical or virtual device is currently connected.</summary>
        bool IsConnected { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🟢 Prepares internal backend handles and allocates required device resources.</summary>
        void Initialize();
        /// <summary>
        ///     🔌 Attaches hardware event callbacks to the specified target input sink.
        /// </summary>
        /// <param name="sink">🧩 <i>Target input sink receiving forwarded raw input events.</i></param>
        void RegisterEvents(IInputSink sink);
        /// <summary>🧹 Detaches all registered event callbacks from the currently attached input sink.</summary>
        void UnregisterEvents();
        /// <summary>
        ///     🔄 Queries current hardware state snapshots and pushes polled updates into the given sink.
        /// </summary>
        /// <param name="sink">🧩 <i>Target input sink receiving polled state data.</i></param>
        void Poll(IInputSink sink);
    }
}
