namespace TKingEngine.Infrastructure.Configuration.HotReload
{
    /// <summary>One filesystem change that passed debounce and stabilization.</summary>
    internal sealed record StableSettingsChange(
        SettingsFileChangeType ChangeType,
        string Path,
        string? PreviousPath = null);
}
