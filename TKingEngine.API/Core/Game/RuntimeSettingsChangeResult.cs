namespace TKingEngine.API.Core.Game
{
    /// <summary>Result of a runtime settings change request.</summary>
    public readonly record struct RuntimeSettingsChangeResult(
        RuntimeSettingsChangeStatus Status,
        string?                     Message = null
        );
}
