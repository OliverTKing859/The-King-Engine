namespace TKingEngine.Composition.Configuration.Diff
{
    /// <summary>Describes one semantic change between two valid settings states.</summary>
    internal sealed record SettingsChange(
        string Path,
        object? PreviousValue,
        object? CurrentValue);
}
