namespace TKingEngine.API.Core.Game
{
    /// <summary>Optional hook for a game to interpret its own configuration.</summary>
    public interface IGameConfigurationConsumer
    {
        void Configure(IGameConfiguration configuration);
    }
}
