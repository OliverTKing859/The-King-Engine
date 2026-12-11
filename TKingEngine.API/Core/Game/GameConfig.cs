using TKingEngine.API.Module.Camera;

namespace TKingEngine.API.Core.Game
{
    /// <summary>
    /// Immutable configuration owned by one game instance.
    /// </summary>
    /// <remarks>
    /// This is composition input for a game runtime, not a runtime service and not part
    /// of <see cref="IGameContext"/>. Engine and backend settings remain outside this type.
    /// Configuration folders are resolved by the engine, so a game never supplies paths here.
    /// </remarks>
    public sealed record GameConfig
    {
        /// <summary>Game-owned title supplied to the initial game window composition.</summary>
        public string WindowTitle { get; init; } = "Game";

        /// <summary>Capabilities that determine this instance's composed infrastructure.</summary>
        public GameRequirements Requirements { get; init; } = GameRequirements.FullRuntime;

        /// <summary>Camera input behavior for this game instance.</summary>
        public CameraInputConfiguration CameraInput { get; init; } = new();
    }
}
