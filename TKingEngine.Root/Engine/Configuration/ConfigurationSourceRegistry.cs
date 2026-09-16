namespace TKingEngine.Root.Engine.Configuration
{
    using global::TKingEngine.Infrastructure.Configuration;

    /// <summary>
    /// Registers the configuration sources belonging to one game runtime.
    /// </summary>
    /// <remarks>
    /// This is deliberately a per-runtime source list, not a loader, manager,
    /// service locator, or global configuration store.
    /// </remarks>
    internal sealed class ConfigurationSourceRegistry
    {
        private readonly IReadOnlyList<ConfigurationFileRegistration> sources;

        private ConfigurationSourceRegistry(
            IReadOnlyList<ConfigurationFileRegistration> sources)
        {
            this.sources = sources;
        }

        public IReadOnlyList<ConfigurationFileRegistration> Sources => sources;

        public static ConfigurationSourceRegistry Register(string projectRootPath)
        {
            if (string.IsNullOrWhiteSpace(projectRootPath))
                throw new ArgumentException(
                    "The game project root path cannot be empty.",
                    nameof(projectRootPath));

            string root = Path.GetFullPath(projectRootPath);
            string configRoot = Path.Combine(root, "Config");

            return new ConfigurationSourceRegistry(
                new ConfigurationFileRegistration[]
                {
                    new(ConfigurationOwner.Engine, ConfigurationKind.Config,
                        new ConfigurationSource(Path.Combine(configRoot, "Engine.toml"))),
                    new(ConfigurationOwner.Game, ConfigurationKind.Config,
                        new ConfigurationSource(Path.Combine(configRoot, "Game.toml"))),
                    new(ConfigurationOwner.Engine, ConfigurationKind.Settings,
                        new ConfigurationSource(Path.Combine(configRoot, "Settings", "Engine.toml"))),
                    new(ConfigurationOwner.Game, ConfigurationKind.Settings,
                        new ConfigurationSource(Path.Combine(configRoot, "Settings", "Game.toml")))
                });
        }
    }
}
