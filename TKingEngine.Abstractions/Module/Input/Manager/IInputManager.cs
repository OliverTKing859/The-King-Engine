using TKingEngine.Abstractions.Core.Lifecycle;
using TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices;
using TKingEngine.Abstractions.Module.Input.API;

namespace TKingEngine.Abstractions.Module.Input.Manager
{
    /// <summary>
    ///     🤝 <b>Contract</b> for the lifecycle-managed input subsystem coordinator.
    ///     Defines the required integration points for attaching input devices and participating
    ///     in the engine lifecycle.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧠 <see cref="IInputManager"/> defines the primary orchestration interface for low-level device management,
    ///         frame-based polling pipelines, and high-level input action dispatching.
    ///     </para>
    ///     <para>
    ///         Implementations participate directly in the deterministic engine loop through a sequential lifecycle:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="IInitializable.Initialize"/></term>
    ///                 <description>🟢 <i>Initializes attached devices and binds input state event handlers.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="IPreTickable.PreTick"/></term>
    ///                 <description>🔄 <i>Executes input-related processing before the main engine tick. Implementation-specific processing is defined by the concrete manager.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="IPostTickable.PostTick"/></term>
    ///                 <description>🔄 <i>Finalizes state snapshot and resets transient per-frame delta buffers.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="IDisposable.Dispose"/></term>
    ///                 <description>🧹 <i>Releases hardware devices and unbinds event subscriptions during teardown.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    /// </remarks>
    public interface IInputManager :
        IInitializable,
        IPreTickable,
        IPostTickable,
        IDisposable
    {
        /// <summary>
        ///     📦 Attaches a collection of hardware input devices to the manager.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Must be invoked prior to <see cref="IInitializable.Initialize"/> to register active hardware devices into the pipeline.
        ///     </para>
        /// </remarks>
        /// <param name="devices">📚 <i>Read-only list of hardware input devices to integrate into the input loop.</i></param>
        void AttachDevices(IReadOnlyList<IInputDevice> devices);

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
        void AttachDeltaControl(
            IInputMouseDeltaResetControl? deltaControl);
    }
}
