namespace TKingEngine.API.Core.Game
{
    /// <summary>
    /// Optional hook for games that consume instance-local configuration before initialization.
    /// </summary>
    public interface IGameConfigurable
    {
        void Configure(GameConfig config);
    }
}
