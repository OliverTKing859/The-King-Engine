using TKingEngine.API.Core.Event;
using TKingEngine.API.Core.Game;
using TKingEngine.API.Module.Config;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Game;
using TKingEngine.Composition.Game.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Core.Context;
using TKingEngine.Core.Events;
using TKingEngine.Core.Game;
using TKingEngine.Core.Loop;
using TKingEngine.Core.Loop.Registry;
using TKingEngine.Core.Orchestrator;
using TKingEngine.Root.Engine.Modules;
using TKingEngine.Root.Engine.Composition.Reload;
using TKingEngine.Composition.Configuration.Registry;
using TKingEngine.Composition.Configuration.Runtime;

namespace TKingEngine.Root.Engine.Composition.Builder
{
    /// <summary>Builds the runtime shell around an already resolved module composition.</summary>
    internal sealed class GameRuntimeBuilder
    {
        private readonly ILogger logger;
        private SettingsReloadCoordinator? settingsReload;

        internal void DisposeSettingsReload() => settingsReload?.Dispose();

        public GameRuntimeBuilder(ILogger logger)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public EngineLoop Build(
            IModuleContext moduleContext,
            EngineOrchestrator orchestrator,
            IEventBus eventBus,
            IGame game,
            GameInstanceId gameInstanceId,
            GameConfig gameConfig,
            IConfig configuration,
            IGameConfiguration gameConfiguration,
            IGameConfiguration gameSettings,
            ConfigurationSourceRegistry configurationSources,
            RuntimeSettingsSnapshot settingsSnapshot)
        {
            ArgumentNullException.ThrowIfNull(moduleContext);
            ArgumentNullException.ThrowIfNull(orchestrator);
            ArgumentNullException.ThrowIfNull(eventBus);
            ArgumentNullException.ThrowIfNull(game);
            ArgumentNullException.ThrowIfNull(gameConfig);
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentNullException.ThrowIfNull(gameConfiguration);
            ArgumentNullException.ThrowIfNull(gameSettings);
            ArgumentNullException.ThrowIfNull(configurationSources);
            ArgumentNullException.ThrowIfNull(settingsSnapshot);

            if (!moduleContext.TryGet<TimeModule>(out var timeModule))
                throw new InvalidOperationException(
                    $"GameInstance '{gameInstanceId}' must require the Time capability for the current runtime loop.");

            moduleContext.TryGet<WindowModule>(out var windowModule);
            var legacyWindow = windowModule is null
                ? null
                : windowModule.Registry.Get(windowModule.WindowId);

            var engineContext = new EngineContext(
                eventBus,
                timeModule!.Manager,
                timeModule.Manager,
                timeModule.Manager
            );

            var loop = new EngineLoop(
                engineContext,
                timeModule.Manager,
                legacyWindow?.Device,
                legacyWindow?.Id ?? default,
                logger
            );

            var registry = new EngineLoopRegistry(loop.Lifecycle);

            Action initializeRuntime = () =>
            {
                orchestrator.RunActivatePhase();

                var runtimeRegistry = new RuntimeRegistry(registry);

                moduleContext.TryGet<InputModule>(out var input);
                moduleContext.TryGet<CursorModule>(out var cursor);
                moduleContext.TryGet<CameraModule>(out var camera);
                moduleContext.TryGet<AssetsModule>(out var assets);
                moduleContext.TryGet<MeshModule>(out var mesh);
                moduleContext.TryGet<TextureModule>(out var texture);
                moduleContext.TryGet<ShaderModule>(out var shader);
                moduleContext.TryGet<MaterialModule>(out var material);
                moduleContext.TryGet<RendererModule>(out var renderer);

                var writeOriginTracker = new SettingsWriteOriginTracker(
                    configurationSources.SettingsRoot);
                var runtimeSettings = new RuntimeSettingsFacade(
                    settingsSnapshot,
                    windowModule,
                    input?.Input,
                    configurationSources.SettingsRoot.Path,
                    writeOriginTracker);

                settingsReload = new SettingsReloadCoordinator(
                    logger,
                    configurationSources,
                    windowModule,
                    game,
                    input?.Input,
                    settingsSnapshot,
                    writeOriginTracker,
                    runtimeSettings.MarkExternallyPersisted);
                runtimeRegistry.RegisterPreUpdate(settingsReload);

                var gameAdapter = new GameLifecycleAdapter(
                    game,
                    new GameContext(
                        gameInstanceId,
                        logger,
                        configuration,
                        runtimeSettings,
                        timeModule.Time,
                        input?.Input,
                        cursor?.Cursor,
                        legacyWindow?.Window,
                        camera?.Camera,
                        assets?.Assets,
                        mesh?.Facade,
                        texture?.Facade,
                        shader?.Shader,
                        material?.Facade,
                        renderer?.Renderer
                    )
                );

                if (game is IGameConfigurable configurable)
                    configurable.Configure(gameConfig);
                if (game is IGameConfigurationConsumer configurationConsumer)
                    configurationConsumer.Configure(gameConfiguration);
                if (game is IGameSettingsConsumer settingsConsumer)
                    settingsConsumer.ConfigureSettings(gameSettings);

                gameAdapter.Initialize();
                orchestrator.RunRuntimePhase(runtimeRegistry);
                runtimeRegistry.RegisterUpdate(gameAdapter);
                runtimeRegistry.RegisterFixedUpdate(gameAdapter);
            };

            if (legacyWindow is not null)
            {
                Action? loadedHandler = null;
                loadedHandler = () =>
                {
                    legacyWindow.Device.Loaded -= loadedHandler;
                    initializeRuntime();
                };

                legacyWindow.Device.Loaded += loadedHandler;
            }
            else
            {
                initializeRuntime();
            }

            return loop;
        }
    }
}
