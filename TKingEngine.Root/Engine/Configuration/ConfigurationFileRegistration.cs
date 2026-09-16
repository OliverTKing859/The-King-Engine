namespace TKingEngine.Root.Engine.Configuration
{
    internal enum ConfigurationOwner
    {
        Engine,
        Game
    }

    internal enum ConfigurationKind
    {
        Config,
        Settings
    }

    /// <summary>
    /// Describes one external configuration source without interpreting its contents.
    /// </summary>
    internal sealed record ConfigurationFileRegistration(
        ConfigurationOwner Owner,
        ConfigurationKind Kind,
        string Path)
    {
        public bool Exists => File.Exists(Path);
    }
}
