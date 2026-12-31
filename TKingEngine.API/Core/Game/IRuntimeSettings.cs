namespace TKingEngine.API.Core.Game
{
    /// <summary>Controlled runtime settings entry point exposed to a game.</summary>
    public interface IRuntimeSettings
    {
        RuntimeSettingsChangeResult UpdateWindow(WindowSettingsChange change);

        RuntimeSettingsChangeResult Persist();
    }
}
