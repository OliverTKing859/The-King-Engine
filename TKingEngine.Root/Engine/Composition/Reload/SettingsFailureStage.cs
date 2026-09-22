namespace TKingEngine.Root.Engine.Composition.Reload
{
    internal enum SettingsFailureStage
    {
        Parse,
        Mapping,
        Validation,
        Policy,
        Apply,
        FileSystem,
        Unexpected
    }
}
