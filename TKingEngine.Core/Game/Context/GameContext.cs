using TKingEngine.Abstractions.Core.Game.Context;
using TKingEngine.Abstractions.Core.Time;
using TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Cursor;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.API;

namespace TKingEngine.Core.Game.Context
{
    /// <summary>
    ///     ⚙️ Immutable game-layer runtime context exposing allowed engine services.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="GameContext"/> is the restricted runtime bridge between the engine core
    ///         and the gameplay layer. It exposes only the services explicitly allowed for game code.
    ///     </para>
    ///
    ///     <para>
    ///         Compared to <see cref="Engine.Context.EngineContext"/>, this type intentionally hides
    ///         internal engine systems such as window management, event buses, and backend services.
    ///     </para>
    ///
    ///     <para>
    ///         This ensures strict separation between engine infrastructure and gameplay logic.
    ///     </para>
    ///
    ///     ⚠️ Must only be used on the main engine thread.
    /// </remarks>
    public sealed class GameContext :
        IGameContext
    {
        // ════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public ILogger  Logger { get; }

        /// <inheritdoc />
        public IInput   Input  { get; }

        /// <inheritdoc />
        public ICursor? Cursor { get; }

        /// <inheritdoc />
        public ITime    Time   { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     🚀 Initializes a new instance of the <see cref="GameContext"/> class.
        /// </summary>
        /// <param name="logger">Engine logging service for runtime diagnostics.</param>
        /// <param name="input">High-level input facade for gameplay queries.</param>
        /// <param name="cursor">Optional cursor control service.</param>
        /// <param name="time">Frame timing service for delta-time calculations.</param>
        public GameContext(
            ILogger  logger,
            IInput   input,
            ICursor? cursor,
            ITime    time
            )
        {
            Logger = logger;

            Input  = input;

            Cursor = cursor;

            Time   = time;
        }
    }
}
