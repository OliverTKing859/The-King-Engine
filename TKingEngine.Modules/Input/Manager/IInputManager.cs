using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Input.Sink;

namespace TKingEngine.Modules.Input.Manager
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
    internal interface IInputManager :
        IInitializable,
        IPreTickable,
        IPostTickable,
        IDisposable
    {
        void BindThreadingContext(IEngineThreadingContext threading);

        void BindPlatformInputDispatcher(Func<PlatformInputEvent, bool> postEvent);

        void PollPlatformDevices();

        void ApplyPlatformInputEvent(PlatformInputEvent inputEvent);
    }
}
