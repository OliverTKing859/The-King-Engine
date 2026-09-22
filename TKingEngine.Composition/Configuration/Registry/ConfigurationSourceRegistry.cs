namespace TKingEngine.Composition.Configuration.Registry
{
    using global::TKingEngine.Infrastructure.Configuration;
    using global::TKingEngine.Infrastructure.Configuration.Loader;
    using global::TKingEngine.Infrastructure.Text.Formats.TOML;
    using global::TKingEngine.Infrastructure.Configuration.Discovery;
    using global::TKingEngine.Infrastructure.Configuration.Sources;
    using global::TKingEngine.Infrastructure.Text.Configuration;
    using global::TKingEngine.Internal.Configuration;
    using TKingEngine.Composition.Configuration.Adapter;
    using TKingEngine.Composition.Configuration.Registration;
    using TKingEngine.Composition.Configuration.Results;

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
        private readonly SettingsRoot settingsRoot;

        private ConfigurationSourceRegistry(
            IReadOnlyList<ConfigurationFileRegistration> sources,
            SettingsRoot settingsRoot)
        {
            this.sources = sources;
            this.settingsRoot = settingsRoot;
        }

        public IReadOnlyList<ConfigurationFileRegistration> Sources => sources;

        internal SettingsRoot SettingsRoot => settingsRoot;

        internal IReadOnlyList<SettingsFile> DiscoverSettingsFiles()
            => new SettingsFileDiscovery(settingsRoot).Discover();

        public ConfigurationLoadResult LoadAvailable()
        {
            var loader = new ConfigLoader();

            var loaded = new List<LoadedConfigurationSource>();

            foreach (ConfigurationFileRegistration source in sources)
            {
                if (!source.Exists)
                    continue;

                loaded.Add(new LoadedConfigurationSource(
                    source,
                    loader.Load(source.Source)));
            }

            return new ConfigurationLoadResult(loaded);
        }

        public ConfigurationDocument? LoadEffectiveConfiguration()
        {
            ConfigurationLoadResult loaded = LoadAvailable();
            return ConfigurationDocumentMerger.Merge(
                loaded.Get(ConfigurationOwner.Engine, ConfigurationKind.Config),
                loaded.Get(ConfigurationOwner.Game, ConfigurationKind.Config));
        }

        public void SaveGameSettings(ConfigurationData data)
            => Save(ConfigurationOwner.Game, ConfigurationKind.Settings, data);

        public string GetSettingsPath(ConfigurationOwner owner)
            => sources.Single(item =>
                item.Owner == owner && item.Kind == ConfigurationKind.Settings).Path;

        public ConfigurationData? LoadSettings(ConfigurationOwner owner)
        {
            ConfigurationFileRegistration source = sources.Single(item =>
                item.Owner == owner && item.Kind == ConfigurationKind.Settings);

            if (!source.Exists)
                return null;

            return ConfigurationDataAdapter.Convert(
                new ConfigLoader().Load(source.Source));
        }

        private void Save(
            ConfigurationOwner owner,
            ConfigurationKind kind,
            ConfigurationData data)
        {
            ArgumentNullException.ThrowIfNull(data);

            ConfigurationFileRegistration source = sources.Single(item =>
                item.Owner == owner && item.Kind == kind);
            var document = ConfigurationDataAdapter.ToDocument(source.Source, data);
            new TomlConfigurationWriter().WriteToFile(document, source.Source);
        }

        public static ConfigurationSourceRegistry Register(string projectRootPath)
        {
            if (string.IsNullOrWhiteSpace(projectRootPath))
                throw new ArgumentException(
                    "The game project root path cannot be empty.",
                    nameof(projectRootPath));

            string root = Path.GetFullPath(projectRootPath);
            string optionsRoot = Path.Combine(root, "Options");
            string configRoot = Path.Combine(optionsRoot, "config");
            var settingsRoot = new SettingsRoot(root, Path.Combine(optionsRoot, "settings"));

            return new ConfigurationSourceRegistry(
                new ConfigurationFileRegistration[]
                {
                    new(ConfigurationOwner.Engine, ConfigurationKind.Config,
                        new ConfigurationSource(Path.Combine(configRoot, "Engine.toml"))),
                    new(ConfigurationOwner.Game, ConfigurationKind.Config,
                        new ConfigurationSource(Path.Combine(configRoot, "Game.toml"))),
                    new(ConfigurationOwner.Engine, ConfigurationKind.Settings,
                        new ConfigurationSource(Path.Combine(settingsRoot.Path, "Engine.toml"))),
                    new(ConfigurationOwner.Game, ConfigurationKind.Settings,
                        new ConfigurationSource(Path.Combine(settingsRoot.Path, "Game.toml")))
                },
                settingsRoot);
        }
    }
}
