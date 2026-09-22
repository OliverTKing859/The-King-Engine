using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Core.Event;
using TKingEngine.API.Module.Config;

using TKingEngine.Composition.Modules.Composition;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Configuration.Adapter;
using TKingEngine.Composition.Configuration.Mapping;
using TKingEngine.Composition.Configuration.Persistence;
using TKingEngine.Composition.Configuration.Runtime;
using TKingEngine.Composition.Configuration.Validation;
using TKingEngine.Composition.Configuration.Registry;
using TKingEngine.Composition.Configuration.Registration;
using TKingEngine.Composition.Configuration.Results;
using TKingEngine.Infrastructure.Text.Configuration;

using TKingEngine.Core.Orchestrator;
using TKingEngine.Infrastructure.Cursor.Backend.Services;

using TKingEngine.Graphics.Backend.Services;
using TKingEngine.Graphics.API.SilkNet.Vulkan.Settings;

using TKingEngine.Infrastructure.Image.Backend.Services;
using TKingEngine.Infrastructure.Input.Backend.Services;
using TKingEngine.Infrastructure.Window.Backend.Services;
using TKingEngine.Infrastructure.Cursor.API.SilkNet.Settings;
using TKingEngine.Infrastructure.Input.API.SilkNet.Settings;
using TKingEngine.Infrastructure.Window.API.SilkNet.Settings;

using TKingEngine.Internal.Cursor.Backend;
using TKingEngine.Internal.Configuration;
using TKingEngine.Internal.Graphics.Settings;
using TKingEngine.Internal.Input.Backend.Config;


using TKingEngine.Root.Engine.Modules;
using TKingEngine.Modules.Configuration;
using ConfigurationModule = TKingEngine.Modules.Configuration.ConfigModule;

namespace TKingEngine.Root.Engine.Composition.Builder
{
    /// <summary>
    /// Builds the concrete module graph selected by the capability composition.
    /// </summary>
    internal sealed class GameCompositionBuilder
    {
        private readonly ILogger logger;
        private readonly GameConfig gameConfig;
        private readonly IEventBus eventBus;
        private readonly ConfigurationSourceRegistry configurationSources;
        private readonly ConfigurationLoadResult loadedConfiguration;
        private readonly ModuleCompositionPlan plan;
        private readonly EngineOrchestrator orchestrator;
        private readonly ConfigurationModule configModule;
        private readonly ConfigurationDocument? effectiveConfiguration;

        public ModuleCompositionPlan Plan => plan;
        public EngineOrchestrator Orchestrator => orchestrator;
        public IModuleContext Context => orchestrator.Context;
        internal IGameConfiguration GameConfiguration { get; }
        internal IGameConfiguration GameSettings { get; }
        internal RuntimeSettingsSnapshot SettingsSnapshot { get; }
        internal RuntimeSettingsState RuntimeSettings => SettingsSnapshot.Current;
        internal ConfigurationSourceRegistry ConfigurationSources => configurationSources;
        internal IConfig Configuration => configModule.Configuration;

        public GameCompositionBuilder(
            ILogger logger,
            GameConfig gameConfig,
            IEventBus eventBus,
            ConfigurationSourceRegistry configurationSources,
            ConfigurationLoadResult loadedConfiguration)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            ArgumentNullException.ThrowIfNull(gameConfig);
            this.gameConfig = gameConfig;
            this.eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
            this.configurationSources = configurationSources
                ?? throw new ArgumentNullException(nameof(configurationSources));
            this.loadedConfiguration = loadedConfiguration
                ?? throw new ArgumentNullException(nameof(loadedConfiguration));

            effectiveConfiguration = loadedConfiguration.Get(
                    ConfigurationOwner.Engine,
                    ConfigurationKind.Config);
            effectiveConfiguration = ConfigurationDocumentMerger.Merge(
                effectiveConfiguration,
                loadedConfiguration.Get(
                    ConfigurationOwner.Game,
                    ConfigurationKind.Config));
            configModule = new ConfigurationModule();

            GameConfiguration = ConfigurationDataAdapter.Convert(
                loadedConfiguration.Get(ConfigurationOwner.Game, ConfigurationKind.Config))
                ?? ConfigurationDataAdapter.Empty();
            GameSettings = ConfigurationDataAdapter.Convert(
                loadedConfiguration.Get(ConfigurationOwner.Game, ConfigurationKind.Settings))
                ?? ConfigurationDataAdapter.Empty();
            var engineSettingsDocument = loadedConfiguration.Get(
                ConfigurationOwner.Engine,
                ConfigurationKind.Settings);
            MappedEngineSettings mappedEngineSettings = new EngineSettingsMapper().Map(
                engineSettingsDocument);
            SettingsValidationResult validation = new EngineSettingsValidator().Validate(
                mappedEngineSettings,
                engineSettingsDocument?.Source.Path);

            if (!validation.IsValid)
                throw new InvalidOperationException(
                    string.Join(
                        Environment.NewLine,
                        validation.Errors.Select(error =>
                            $"{error.Section}.{error.Key}: {error.Reason}")));

            RuntimeSettingsState initialRuntimeSettings = RuntimeSettingsStateFactory.Create(
                validation.ValidatedSettings!);
            SettingsSnapshot = RuntimeSettingsSnapshot.CreateInitial(initialRuntimeSettings);

            plan = ModuleCompositionResolver.Resolve(gameConfig.Requirements);
            orchestrator = EngineOrchestrator.Create(logger);
        }

        public void Prepare()
        {
            RegisterModules();
            RegisterServices();

            orchestrator.RunBuildPhase();
            if (effectiveConfiguration is not null)
            {
                configModule.SetStartupConfiguration(effectiveConfiguration);
                ConfigurationData? publicConfiguration =
                    ConfigurationDataAdapter.Convert(effectiveConfiguration);
                if (publicConfiguration is not null)
                    configModule.SetStartupConfiguration<IGameConfiguration>(
                        publicConfiguration);
            }
            orchestrator.RunConfigPhase();
            orchestrator.RunWirePhase();
            orchestrator.RunValidatePhase();
        }

        internal void SaveEngineSettings()
        {
            new SettingsWriter().WriteEngineSettings(
                configurationSources.SettingsRoot.Path,
                RuntimeSettings);
        }

        internal void SaveGameSettings(IGameConfiguration settings)
            => configurationSources.SaveGameSettings(
                ConfigurationDataAdapter.FromGameConfiguration(settings));

        private void RegisterModules()
        {
            orchestrator.Register(configModule);

            ConfigurationData? engineConfiguration = ConfigurationDataAdapter.Convert(
                loadedConfiguration.Get(ConfigurationOwner.Engine, ConfigurationKind.Config));
            ValidateBackend(engineConfiguration, "Window", "SilkNet");
            ValidateBackend(engineConfiguration, "Input", "SilkNet");
            ValidateBackend(engineConfiguration, "Cursor", "SilkNet");
            GraphicsSettings graphicsSettings = CreateGraphicsSettings(engineConfiguration);

            foreach (var capability in plan.Capabilities)
            {
                switch (capability)
                {
                    case GameCapability.Window:
                        orchestrator.Register(new WindowModule(
                            logger,
                            new SilkNetWindowSettings(),
                            RuntimeSettings.Window));
                        break;
                    case GameCapability.Input:
                        orchestrator.Register(new InputModule(
                            logger,
                            new SilkNetInputSettings(),
                            new InputConfig { EnableGamepad = false },
                            ConfigurationDataAdapter.Convert(loadedConfiguration.Get(ConfigurationOwner.Engine, ConfigurationKind.Config))));
                        break;
                    case GameCapability.Cursor:
                        orchestrator.Register(new CursorModule(
                            logger,
                            new SilkNetCursorSettings(),
                            ConfigurationDataAdapter.Convert(loadedConfiguration.Get(ConfigurationOwner.Engine, ConfigurationKind.Config))));
                        break;
                    case GameCapability.Camera:
                        orchestrator.Register(new CameraModule(logger));
                        break;
                    case GameCapability.Time:
                        orchestrator.Register(new TimeModule(logger));
                        break;
                    case GameCapability.Graphics:
                        orchestrator.Register(new GraphicsModule(
                            logger,
                            graphicsSettings,
                            RuntimeSettings.Graphics));
                        break;
                    case GameCapability.Shader:
                        orchestrator.Register(new ShaderModule(logger));
                        break;
                    case GameCapability.Assets:
                        orchestrator.Register(new AssetsModule(logger));
                        break;
                    case GameCapability.Mesh:
                        orchestrator.Register(new MeshModule(logger));
                        break;
                    case GameCapability.Texture:
                        orchestrator.Register(new TextureModule(logger));
                        break;
                    case GameCapability.Material:
                        orchestrator.Register(new MaterialModule(logger));
                        break;
                    case GameCapability.Renderer:
                        orchestrator.Register(new RendererModule(logger));
                        break;
                    case GameCapability.World:
                        break;
                }
            }
        }

        private static GraphicsSettings CreateGraphicsSettings(ConfigurationData? configuration)
        {
            if (configuration is null
                || !configuration.TryGet("Graphics", "Backend", out string backend))
                return new VulkanSettings();

            return backend.Trim().ToUpperInvariant() switch
            {
                "VULKAN" => new VulkanSettings(),
                _ => throw new InvalidOperationException(
                    $"Unsupported graphics backend '{backend}'.")
            };
        }

        private static void ValidateBackend(
            ConfigurationData? configuration,
            string section,
            string supportedBackend)
        {
            if (configuration is null
                || !configuration.TryGet(section, "Backend", out string backend))
                return;

            if (!string.Equals(backend, supportedBackend, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(
                    $"Unsupported {section} backend '{backend}'. Only '{supportedBackend}' is available.");
        }

        private void RegisterServices()
        {
            orchestrator.ServiceRegistry.Register<IEventBus>(eventBus);

            if (plan.Requires(GameCapability.Window))
                orchestrator.ServiceRegistry.Register<IWindowBackendServices>(new WindowBackendServices());

            if (plan.Requires(GameCapability.Input))
                orchestrator.ServiceRegistry.Register<IInputBackendServices>(new InputBackendServices());

            if (plan.Requires(GameCapability.Texture))
                orchestrator.ServiceRegistry.Register<IImageBackendServices>(new ImageBackendServices());

            if (plan.Requires(GameCapability.Cursor))
                orchestrator.ServiceRegistry.Register<ICursorBackendServices>(new CursorBackendServices());

            if (plan.Requires(GameCapability.Graphics))
                orchestrator.ServiceRegistry.Register<IGraphicsBackendServices>(new GraphicsBackendServices());
        }
    }
}
