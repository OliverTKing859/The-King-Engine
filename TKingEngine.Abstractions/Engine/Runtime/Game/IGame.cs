namespace TKingEngine.Abstractions.Engine.Runtime.Game
{
    /// <summary>
    ///     Contract that every game entry point must fulfil to integrate with the
    ///     TKingEngine runtime.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The engine calls <see cref="Initialize"/> once during the bootstrap phase,
    ///         before the native window opens, and <see cref="Update"/> once per variable-step
    ///         frame from within <see cref="TKingEngine.Core.Loop.EngineLoop"/>.
    ///     </para>
    ///     <para>
    ///         Implementations receive an <see cref="IGameContext"/> on initialisation that
    ///         provides access to all engine services the game layer is permitted to consume.
    ///         The context reference should be retained for use in <see cref="Update"/>.
    ///     </para>
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c>.
    ///         Consumed by <c>TKingEngine.Core</c> (<see cref="TKingEngine.Core.Loop.EngineLoop"/>)
    ///         and implemented in the game project.
    ///     </para>
    /// </remarks>
    public interface IGame
    {
        /// <summary>
        ///     Called once by the bootstrapper after all engine systems have been wired
        ///     but before the main loop starts.
        ///     Use this method to load assets, register event handlers, and set up initial game state.
        /// </summary>
        /// <param name="context">
        ///     The engine context scoped to the game layer, providing access to
        ///     <see cref="IGameContext.Input"/>, <see cref="IGameContext.Time"/>,
        ///     and <see cref="IGameContext.Logger"/>.
        ///     Retain this reference for use in subsequent <see cref="Update"/> calls.
        /// </param>
        void Initialize(IGameContext context);

        /// <summary>
        ///     Called once per variable-step frame by <see cref="TKingEngine.Core.Loop.EngineLoop"/>
        ///     after the pre-tick phase and before the fixed simulation ticks.
        /// </summary>
        /// <param name="deltaTime">
        ///     Elapsed time in seconds since the previous frame, already clamped
        ///     by <see cref="TKingEngine.Core.Time.TimeManager"/> to prevent spiral-of-death.
        /// </param>
        void Update(float deltaTime);
    }
}
