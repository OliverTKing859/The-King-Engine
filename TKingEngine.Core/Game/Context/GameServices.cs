using TKingEngine.Abstractions.Core.Game.Context;
using TKingEngine.Abstractions.Core.Time;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Cursor.API;
using TKingEngine.Abstractions.Module.Input.API;

namespace TKingEngine.Core.Game.Context
{
    /// <summary>
    ///     🧱 <b>Concrete game-layer runtime context</b> serving as a restricted bridge to underlying engine services.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Provides a read-only implementation of <see cref="IGameServices"/> passed to gameplay systems,
    ///         deliberately hiding internal low-level engine infrastructure.
    ///     </para>
    ///     <para>
    ///         ⛔ Main-Thread <b>ONLY</b>.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IGameServices"/>
    ///     </para>
    /// </remarks>
    public sealed class GameServices :
        IGameServices
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public ILogger  Logger { get; }

        /// <inheritdoc />
        public IInput   Input  { get; }

        /// <inheritdoc />
        public ICursor? Cursor { get; }

        /// <inheritdoc />
        public ITime    Time   { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="GameServices"/> class with required game-facing services.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logging service instance for gameplay diagnostics.</i></param>
        /// <param name="input">🎮 <i>High-level input reader service.</i></param>
        /// <param name="cursor">🖱️ <i>Optional cursor control subsystem instance.</i></param>
        /// <param name="time">⌛ <i>Frame time measurement service.</i></param>
        public GameServices(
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
