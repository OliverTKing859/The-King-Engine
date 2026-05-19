using TKingEngine.Abstractions.Cursor;
using TKingEngine.Abstractions.Engine.Core.Time;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Input;

namespace TKingEngine.Abstractions.Engine.Runtime.Game
{
    /// <summary>
    /// Scoped view of engine services that the game layer is permitted to consume.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <see cref="IGameContext"/> is intentionally narrower than the internal
    /// <c>TKingEngine.Core.Engine.EngineContext</c>: it omits the event bus,
    /// window manager, and service locator so that game code stays decoupled
    /// from engine internals and can be tested in isolation.
    /// </para>
    ///
    /// <para>
    /// The concrete implementation is <c>TKingEngine.Core.Game.GameContext</c>,
    /// constructed by the bootstrapper and passed to <see cref="IGame.Initialize"/>.
    /// </para>
    ///
    /// <para>
    /// Input is exposed via two separate interfaces:
    /// </para>
    ///
    /// <list type="bullet">
    /// <item>
    /// <description>
    /// <see cref="Input"/> – query-only. Pass this to all gameplay systems
    /// (PlayerController, CameraSystem, etc.) that need to read input state.
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// <see cref="InputRegistry"/> – registration-only. Use this exclusively
    /// inside <see cref="IGame.Initialize"/> to create maps and bind actions.
    /// Do not store or pass this to gameplay systems.
    /// </description>
    /// </item>
    /// </list>
    ///
    /// <para>
    /// Future services (renderer, world, audio) will be added here as the engine
    /// matures — see the placeholder comments below.
    /// </para>
    ///
    /// <para>
    /// Layer: <c>TKingEngine.Abstractions</c>.
    /// Implemented in <c>TKingEngine.Core</c>; consumed in the game project.
    /// </para>
    /// </remarks>
    public interface IGameContext
    {
        /// <summary>
        /// Engine logger available to game systems for info, warning, and error output.
        /// Use the <c>[GAME]</c> system tag for game-layer log entries.
        /// </summary>
        ILogger Logger { get; }

        /// <summary>
        /// Input query API – keyboard, mouse, and gamepad state
        /// as polled each pre-tick by the input module.
        /// <para>
        /// Pass this to gameplay systems that need to read input.
        /// </para>
        /// </summary>
        IInput Input { get; }

        /// <summary>
        /// Input registration API – create maps and bind actions.
        /// <para>
        /// Use this only inside <see cref="IGame.Initialize"/>.
        /// Do not store or pass this to gameplay systems.
        /// </para>
        /// </summary>
        IInputRegistry InputRegistry { get; }

        IInputContextService InputContextService { get; }

        ICursor? Cursor { get; }

        /// <summary>
        /// Variable-step frame timing: <c>DeltaTime</c>, <c>UnscaledDeltaTime</c>,
        /// and <c>FrameCount</c> for the current frame.
        /// </summary>
        ITime Time { get; }

        // ═══ Planned extensions — uncomment as the corresponding modules are implemented.
        // IRenderer Renderer { get; }
        // IWorld    World    { get; }
        // IAudio    Audio    { get; }
    }
}
