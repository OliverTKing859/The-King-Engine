namespace TKingEngine.Root.Engine.Composition.Reload
{
    internal sealed record SettingsReloadOutcome(
        bool Succeeded,
        bool RuntimeStateChanged,
        SettingsFailureStage? FailureStage = null,
        string? FailureReason = null)
    {
        public static SettingsReloadOutcome Success(bool changed)
            => new(true, changed);

        public static SettingsReloadOutcome Failure(
            SettingsFailureStage stage,
            string reason)
            => new(false, false, stage, reason);
    }
}
