namespace TKingEngine.Root.Engine.Composition.Reload
{
    internal enum SettingsFailureStage
    {
        Load,
        Parse,
        Mapping,
        Validation,
        Policy,
        Apply,
        Recreate,
        FileSystem,
        Unexpected
    }
}
