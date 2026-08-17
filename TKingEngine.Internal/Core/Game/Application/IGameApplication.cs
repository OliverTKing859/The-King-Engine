using TKingEngine.Internal.Core.Game.Services;

namespace TKingEngine.Internal.Core.Game.Application
{
    /// <summary>
    ///      🤝 Contract for the game entry point integrated into the engine runtime.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🎮 The engine uses this interface as the initial connection point between
    ///         the framework runtime and the game implementation.
    ///     </para>
    ///     <para>
    ///         During startup the engine injects resolved services through
    ///         <see cref="LoadServices"/>.
    ///         Runtime execution is handled separately via lifecycle contracts.
    ///     </para>
    ///     <para>
    ///         This interface does not define update behaviour itself.
    ///         The game participates in runtime phases only through implemented lifecycle interfaces.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="IGameServices"/>
    ///     </para>
    /// </remarks>
    public interface IGameApplication
    {
        /// <summary>
        ///     🔌 Provides resolved engine services to the game layer.
        /// </summary>
        /// <remarks>
        ///     Called once after engine modules have been initialized and before
        ///     runtime lifecycle execution begins.
        /// </remarks>
        /// <param name="gameServices">🎮 Service container exposing approved engine functionality to the game.</param>
        void LoadServices(IGameServices gameServices);
    }
}
