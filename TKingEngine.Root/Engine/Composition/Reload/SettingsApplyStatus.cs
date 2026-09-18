namespace TKingEngine.Root.Engine.Composition.Reload
{
    internal enum SettingsApplyStatus
    {
        Applied,
        NoChange,
        RequiresRecreate,
        RestartRequired,
        Failed,
        Unhandled
    }
}
