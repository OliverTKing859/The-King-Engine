namespace TKingEngine.API.Core.Game
{
    /// <summary>Optional hook for a game to interpret its own runtime settings.</summary>
    public interface IGameSettingsConsumer
    {
        void ConfigureSettings(IGameConfiguration settings);
    }
}
