using TKingEngine.Abstractions.Core.Time;
using TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Cursor;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.API;

namespace TKingEngine.Abstractions.Core.Game.Context
{
    /// <summary>
    ///     ⚙️ Restricted engine-facing service scope exposed to the game layer.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="IGameContext"/> defines the only engine services that are accessible
    ///         to game code. It is intentionally a reduced projection of the internal
    ///         <c>TKingEngine.Core.Engine.EngineContext</c>.
    ///     </para>
    ///
    ///     <para>
    ///         This boundary enforces isolation between engine and gameplay layers,
    ///         improving maintainability, testability, and architectural safety.
    ///     </para>
    ///
    ///     <para>
    ///         The concrete implementation is provided by
    ///         <c>TKingEngine.Core.Game.GameContext</c> and injected during engine bootstrap.
    ///     </para>
    ///
    ///     <para>
    ///         Input is split into two responsibilities:
    ///     </para>
    ///
    ///     <list type="bullet">
    ///         <item>
    ///             <description>
    ///                 <see cref="Input"/> — 📦 runtime input state (read-only gameplay access).
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///                 <see cref="InputRegistry"/> — ⚙️ configuration API for input mappings
    ///                 (only valid during initialization phase).
    ///             </description>
    ///         </item>
    ///     </list>
    ///
    ///     <para>
    ///         Additional subsystems (rendering, world, audio) will extend this interface
    ///         as the engine evolves.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c>.
    ///     </para>
    /// </remarks>
    public interface IGameContext
    {
        /// <summary>🧠 Central logging system used for engine and gameplay diagnostics.</summary>
        ILogger Logger { get; }

        /// <summary>📦 Read-only input state used by gameplay systems.</summary>
        IInput Input { get; }

        /// <summary>⚙️ Optional cursor controller for platform-specific cursor handling.</summary>
        ICursor? Cursor { get; }

        /// <summary>⏱️ Engine time system used for frame-independent logic execution.</summary>
        ITime Time { get; }

        /// <summary>
        ///     🚀 Planned rendering interface (currently disabled / under design).
        /// </summary>
        //IRenderer Renderer { get; }

        // ════════════════════════════════════════════════════════════
        // PLANNED ENGINE EXTENSIONS
        // ════════════════════════════════════════════════════════════
        // IWorld    World    { get; }
        // IAudio    Audio    { get; }
    }
}
