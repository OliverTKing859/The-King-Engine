using TKingEngine.Abstractions.Core.Engine.Logger;
using TKingEngine.Abstractions.Core.Engine.Time;
using TKingEngine.Abstractions.Input.Facade;

namespace TKingEngine.Abstractions.Core.Engine.Game
{
    /// <summary>
    ///     Scoped view of engine services that the game layer is permitted to consume.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="IGameContext"/> is intentionally narrower than the internal
    ///         <c>TKingEngine.Core.Engine.EngineContext</c>: it omits the event bus,
    ///         window manager, and service locator so that game code stays decoupled
    ///         from engine internals and can be tested in isolation.
    ///     </para>
    ///     <para>
    ///         The concrete implementation is <c>TKingEngine.Core.Game.GameContext</c>,
    ///         constructed by the bootstrapper and passed to <see cref="IGame.Initialize"/>.
    ///     </para>
    ///     <para>
    ///         Future services (renderer, world, audio) will be added here as the engine
    ///         matures — see the placeholder comments below.
    ///     </para>
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c>.
    ///         Implemented in <c>TKingEngine.Core</c>; consumed in the game project.
    ///     </para>
    /// </remarks>
    public interface IGameContext
    {
        /// <summary>
        ///     Input abstraction providing keyboard, mouse, and gamepad state
        ///     as polled each pre-tick by the input module.
        /// </summary>
        IInput Input { get; }

        /// <summary>
        ///     Variable-step frame timing: <c>DeltaTime</c>, <c>UnscaledDeltaTime</c>,
        ///     and <c>FrameCount</c> for the current frame.
        /// </summary>
        ITime Time { get; }

        /// <summary>
        ///     Engine logger available to game systems for info, warning, and error output.
        ///     Use the <c>[GAME]</c> system tag for game-layer log entries.
        /// </summary>
        ILogger Logger { get; }

        // ═══ Planned extensions — uncomment as the corresponding modules are implemented.
        // IRenderer Renderer { get; }
        // IWorld    World    { get; }
    }
}
