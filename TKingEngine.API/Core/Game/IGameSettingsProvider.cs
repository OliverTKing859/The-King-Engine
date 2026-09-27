namespace TKingEngine.API.Core.Game
{
    /// <summary>Provides the current game-owned settings for an explicit save.</summary>
    public interface IGameSettingsProvider
    {
        IGameConfiguration GetSettings();
    }
}
