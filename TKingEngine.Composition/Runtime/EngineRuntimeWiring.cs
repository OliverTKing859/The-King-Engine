using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;

using TKingEngine.Internal.Core.Time;

using TKingEngine.Composition.Registration;

using TKingEngine.Core.Game.Context;
using TKingEngine.Core.Runtime.Contracts;

namespace TKingEngine.Composition.Runtime;

/// <summary>Loop and window adapter wired for one composition.</summary>
internal sealed record EngineRuntimeWiringResult(
    IEngineLoopContract       Loop,
    IEngineLoopWindowContract WindowAdapter
    );

/// <summary>
///     Context Creation and Loop Configuration responsibility: creates the engine loop and
///     game context through the runtime factory and binds game/render thread configuration,
///     window callbacks and the game lifecycle adapter. The original wiring order is preserved.
/// </summary>
internal static class EngineRuntimeWiring
{
    public static EngineRuntimeWiringResult Wire(
        IEngineRuntimeFactory factory,
        EngineRuntimeCore     runtime,
        EngineModules         modules,
        IGame                 game,
        ILogger               logger
        )
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(runtime);
        ArgumentNullException.ThrowIfNull(modules);
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(logger);

        IEngineTime engineTime = modules.Time.EngineTime;

        IEngineLoopWindowContract windowAdapter = factory.CreateLoopWindow(modules.Window.Device);
        windowAdapter.SetPlatformCommandPump(modules.Window.ProcessPlatformCommands);
        windowAdapter.SetCloseRequest(() => modules.Window.RequestPlatformClose(modules.Window.WindowId));

        IEngineLoopContract loop = factory.CreateLoop(new EngineLoopCreationData(
            runtime.EventBus,
            engineTime,
            modules.Time.TimeUpdater,
            windowAdapter,
            modules.Window.WindowId,
            runtime.Threading,
            runtime.WorkerPool,
            logger,
            runtime.Diagnostics
            )
        );

        runtime.GameThreadServices.Bind(
            loop.PostGameAction,
            loop.PostWindowConfiguration,
            loop.PostPlatformInputEvent,
            loop.WakeGameThread
            );
        modules.Configuration.BindRuntime(
            runtime.Threading,
            runtime.WorkerPool,
            loop.WakeGameThread
            );
        modules.Input.BindPlatformInputDispatcher(loop.PostPlatformInputEvent);
        modules.WindowConfiguration.BindGameThreadDispatcher(loop.PostWindowConfiguration);
        loop.ConfigureRenderRate(modules.Renderer.RenderRateHz);

        GameContext gameContext = new(
            new GameInstanceId(1),
            logger,
            modules.Configuration.Configuration,
            factory.CreateRuntimeSettingsAdapter(
                change => modules.WindowConfiguration.ApplyRuntimeSettings(change),
                () => modules.Configuration.PersistGameSettings(game)
                ),
            modules.Time.Time,
            modules.Input.Input,
            modules.Cursor.Cursor,
            modules.Window.Window,
            modules.Camera.Camera,
            modules.Graphics.Graphics,
            modules.Assets.Assets,
            modules.Mesh.Mesh,
            modules.Texture.Texture,
            modules.Shader.Shader,
            modules.Material.Material,
            modules.Renderer.Renderer,
            modules.UI.UI
            );

        loop.ConfigureGameThread(
            () =>
            {
                if (game is IGameSettingsConsumer settingsConsumer
                    && modules.Configuration.Configuration.TryGet<IGameConfiguration>(out IGameConfiguration? gameSettings))
                    settingsConsumer.ConfigureSettings(gameSettings!);
                game.Initialize(gameContext);
            },
            modules.Input.ApplyPlatformInputEvent,
            change => modules.WindowConfiguration.ApplyExternalConfigurationOnGameThread(change),
            modules.Configuration.ApplyPendingGameChanges
            );
        loop.ConfigureRenderThread(
            change => modules.Graphics.Resize(
                (uint)Math.Max(0, change.Extent.X),
                (uint)Math.Max(0, change.Extent.Y)
                ),
            runtime.Orchestrator.RunRenderDisposedPhase
            );
        windowAdapter.SetPlatformInputPoller(modules.Input.PollPlatformDevices);

        IGameLifecycleAdapterContract gameAdapter = factory.CreateGameAdapter(game, gameContext);
        loop.Lifecycle.RegisterUpdate(gameAdapter);
        loop.Lifecycle.RegisterFixedUpdate(gameAdapter);

        return new EngineRuntimeWiringResult(loop, windowAdapter);
    }
}