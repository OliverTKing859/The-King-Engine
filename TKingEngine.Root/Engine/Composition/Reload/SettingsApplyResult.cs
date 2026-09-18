namespace TKingEngine.Root.Engine.Composition.Reload
{
    internal sealed record SettingsApplyResult(
        SettingsApplyStatus Status,
        string? Reason = null);
}
