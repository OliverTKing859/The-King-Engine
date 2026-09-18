namespace TKingEngine.Infrastructure.Configuration.HotReload
{
    /// <summary>One relevant filesystem change below the settings root.</summary>
    internal sealed record SettingsFileChange(
        SettingsFileChangeType ChangeType,
        string Path,
        string? PreviousPath = null);
}
