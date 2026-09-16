namespace TKingEngine.Composition.Configuration.Registration
{
    using global::TKingEngine.Infrastructure.Configuration;
    using global::TKingEngine.Infrastructure.Configuration.Sources;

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
        ConfigurationSource Source)
    {
        public string Path => Source.Path;
        public bool Exists => File.Exists(Source.Path);
    }
}
