using TKingEngine.Abstractions.Core.Game;
using TKingEngine.Abstractions.Core.Time;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Cursor;
using TKingEngine.Abstractions.Module.Input;

namespace TKingEngine.Abstractions.Core.Game.Context
{
    /// <summary>
    ///     Restricted engine-facing service scope exposed to the game layer.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="IGameContext"/> defines the only engine services that are accessible
    ///         to game code. It is intentionally a subset of the internal
    ///         <c>TKingEngine.Core.Engine.EngineContext</c> to enforce isolation between
    ///         engine and gameplay layers.
    ///     </para>
    ///     
    ///     <para>
    ///         This separation improves testability, prevents accidental coupling to engine internals,
    ///         and enforces a clear boundary between framework and game logic.
    ///     </para>
    ///     
    ///     <para>
    ///         The concrete implementation is provided by
    ///         <c>TKingEngine.Core.Game.GameContext</c> and injected during engine bootstrap.
    ///     </para>
    ///     
    ///     <para>
    ///         Input is intentionally split into two responsibilities:
    ///     </para>
    ///     
    ///     <list type="bullet">
    ///         <item>
    ///             <description>
    ///                 <see cref="Input"/> — read-only access to current input state.
    ///                 Used by gameplay systems such as controllers, cameras, and UI logic.
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///                 <see cref="InputRegistry"/> — configuration API for input mappings.
    ///                 Must only be used during <see cref="IGame.Initialize"/>.
    ///             </description>
    ///         </item>
    ///     </list>
    ///     
    ///     <para>
    ///         Additional subsystems (rendering, world, audio) will be added here as the engine evolves.
    ///     </para>
    ///     
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c>.
    ///     </para>
    /// </remarks>
    public interface IGameContext
    {
        /// <summary>
        ///     Logger instance for game-layer diagnostics and runtime messages.
        /// </summary>
        ILogger Logger { get; }

        /// <summary>
        ///     Read-only input state for querying keyboard, mouse, and controller data.
        /// </summary>
        IInput Input { get; }

        /// <summary>
        ///     Input mapping and binding API.
        ///     Should only be used during initialization phase.
        /// </summary>
        IInputRegistry InputRegistry { get; }

        /// <summary>
        ///     Service responsible for managing active input contexts
        ///     (e.g. gameplay, UI, inventory).
        /// </summary>
        IInputContextService InputContextService { get; }

        /// <summary>
        ///     Cursor control interface for modifying cursor state and behavior.
        /// </summary>
        ICursor? Cursor { get; }

        /// <summary>
        ///     Frame timing service providing delta time and frame counters.
        /// </summary>
        ITime Time { get; }

        // ═══ Planned extensions — engine feature modules will be added here.
        // IRenderer Renderer { get; }
        // IWorld    World    { get; }
        // IAudio    Audio    { get; }
    }
}
