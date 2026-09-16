using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Composition.Modules.Composition;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Configuration.Adapter;
using TKingEngine.Composition.Configuration.Registry;
using TKingEngine.Composition.Configuration.Registration;
using TKingEngine.Composition.Configuration.Results;
using TKingEngine.Core.Orchestrator;
using TKingEngine.Infrastructure.Cursor.Backend.Services;
using TKingEngine.Graphics.Backend.Services;
using TKingEngine.Infrastructure.Image.Backend.Services;
using TKingEngine.Infrastructure.Input.Backend.Services;
using TKingEngine.Infrastructure.Window.Backend.Services;
using TKingEngine.Internal.Cursor.Backend;
using TKingEngine.Root.Engine.Config;
using TKingEngine.Root.Engine.Modules;

namespace TKingEngine.Root.Engine.Composition.Builder
{
    /// <summary>
    /// Builds the concrete module graph selected by the capability composition.
    /// </summary>
    internal sealed class GameCompositionBuilder
    {
        private readonly ILogger logger;
        private readonly EngineConfig engineConfig;
        private readonly ConfigurationSourceRegistry configurationSources;
        private readonly ConfigurationLoadResult loadedConfiguration;
        private readonly ModuleCompositionPlan plan;
        private readonly EngineOrchestrator orchestrator;

        public ModuleCompositionPlan Plan => plan;
        public EngineOrchestrator Orchestrator => orchestrator;
        public IModuleContext Context => orchestrator.Context;
        internal ConfigurationSourceRegistry ConfigurationSources => configurationSources;

        public GameCompositionBuilder(
            ILogger logger,
            EngineConfig engineConfig,
            GameConfig gameConfig,
            ConfigurationSourceRegistry configurationSources,
            ConfigurationLoadResult loadedConfiguration)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.engineConfig = engineConfig ?? throw new ArgumentNullException(nameof(engineConfig));
            ArgumentNullException.ThrowIfNull(gameConfig);
            this.configurationSources = configurationSources
                ?? throw new ArgumentNullException(nameof(configurationSources));
            this.loadedConfiguration = loadedConfiguration
                ?? throw new ArgumentNullException(nameof(loadedConfiguration));

            plan = ModuleCompositionResolver.Resolve(gameConfig.Requirements);
            orchestrator = EngineOrchestrator.Create(logger);
        }

        public void Prepare()
        {
            RegisterModules();
            RegisterServices();

            orchestrator.RunBuildPhase();
            orchestrator.RunConfigPhase();
            orchestrator.RunWirePhase();
            orchestrator.RunValidatePhase();
        }

        private void RegisterModules()
        {
            foreach (var capability in plan.Capabilities)
            {
                switch (capability)
                {
                    case GameCapability.Window:
                        orchestrator.Register(new WindowModule(
                            logger,
                            engineConfig.WindowSettings,
                            engineConfig.WindowConfig,
                            engineConfig.GraphicsSettings,
                            engineConfig.GraphicsConfig,
                            ConfigurationDataAdapter.Convert(loadedConfiguration.Get(ConfigurationOwner.Engine, ConfigurationKind.Config)),
                            ConfigurationDataAdapter.Convert(loadedConfiguration.Get(ConfigurationOwner.Engine, ConfigurationKind.Settings))));
                        break;
                    case GameCapability.Input:
                        orchestrator.Register(new InputModule(
                            logger,
                            engineConfig.InputSettings,
                            engineConfig.InputConfig,
                            ConfigurationDataAdapter.Convert(loadedConfiguration.Get(ConfigurationOwner.Engine, ConfigurationKind.Config)),
                            ConfigurationDataAdapter.Convert(loadedConfiguration.Get(ConfigurationOwner.Engine, ConfigurationKind.Settings))));
                        break;
                    case GameCapability.Cursor:
                        orchestrator.Register(new CursorModule(
                            logger,
                            engineConfig.CursorSettings,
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
                            engineConfig.GraphicsSettings,
                            engineConfig.GraphicsConfig,
                            ConfigurationDataAdapter.Convert(loadedConfiguration.Get(ConfigurationOwner.Engine, ConfigurationKind.Config)),
                            ConfigurationDataAdapter.Convert(loadedConfiguration.Get(ConfigurationOwner.Engine, ConfigurationKind.Settings))));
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

        private void RegisterServices()
        {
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
