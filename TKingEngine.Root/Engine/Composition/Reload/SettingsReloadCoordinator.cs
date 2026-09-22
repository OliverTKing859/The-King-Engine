using System;
using System.Collections.Concurrent;
using System.Threading;
using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input;
using TKingEngine.Composition.Configuration.Registry;
using TKingEngine.Composition.Configuration.Registration;
using TKingEngine.Composition.Configuration.Runtime;
using TKingEngine.Core.HotReload;
using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Root.Engine.Modules;

namespace TKingEngine.Root.Engine.Composition.Reload
{
    /// <summary>Bridges file-change signals into the existing runtime pre-update phase.</summary>
    internal sealed class SettingsReloadCoordinator : IPreTickable, IDisposable
    {
        private readonly ILogger logger;
        private readonly ConfigurationSourceRegistry sources;
        private readonly WindowModule? window;
        private readonly IGame game;
        private readonly IMouseDeltaControl? mouseDeltaControl;
        private readonly ResourceWatcher engineWatcher;
        private readonly ResourceChangeStabilizer engineStabilizer;
        private readonly ExternalSettingsReloadPipeline enginePipeline;
        private readonly SettingsWriteOriginTracker writeOriginTracker;
        private readonly ConcurrentQueue<StableResourceChange> pendingEngineChanges = new();
        private int disposed;

        public SettingsReloadCoordinator(
            ILogger logger,
            ConfigurationSourceRegistry sources,
            WindowModule? window,
            IGame game,
            IMouseDeltaControl? mouseDeltaControl,
            RuntimeSettingsSnapshot settingsSnapshot,
            SettingsWriteOriginTracker writeOriginTracker,
            Action<RuntimeSettingsState>? persisted = null)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.sources = sources ?? throw new ArgumentNullException(nameof(sources));
            this.window = window;
            this.game = game ?? throw new ArgumentNullException(nameof(game));
            this.mouseDeltaControl = mouseDeltaControl;
            this.writeOriginTracker = writeOriginTracker
                ?? throw new ArgumentNullException(nameof(writeOriginTracker));

            enginePipeline = new ExternalSettingsReloadPipeline(
                sources.SettingsRoot,
                settingsSnapshot ?? throw new ArgumentNullException(nameof(settingsSnapshot)),
                window,
                mouseDeltaControl,
                persisted);
            engineStabilizer = new ResourceChangeStabilizer(
                sources.SettingsRoot.Path,
                stabilized: pendingEngineChanges.Enqueue,
                failed: exception => LogReloadError(
                    "Engine settings stabilization failed.",
                    exception));
            engineWatcher = new ResourceWatcher(
                sources.SettingsRoot.Path,
                "*.toml",
                engineStabilizer.Observe,
                exception => LogReloadError(
                    "Settings watcher failed.",
                    exception));
            engineWatcher.Start();
        }

        public void PreTick(double preDeltaTime)
        {
            while (pendingEngineChanges.TryDequeue(out StableResourceChange? change))
            {
                if (string.Equals(change.Path, "Game.toml", StringComparison.OrdinalIgnoreCase))
                    ReloadGameSettings(change);
                else
                    ReloadEngineSettings(change);
            }
        }

        private void ReloadEngineSettings(StableResourceChange change)
        {
            try
            {
                if (writeOriginTracker.IsOwnWrite(change.Path))
                    return;

                SettingsReloadOutcome outcome = enginePipeline.Process(change);
                if (!outcome.Succeeded)
                    LogReloadError(
                        $"External settings reload failed at '{outcome.FailureStage}'. "
                        + "Runtime settings were unchanged.",
                        new InvalidOperationException(outcome.FailureReason));
            }
            catch (Exception exception)
            {
                logger.Error(
                    LogCategory.Root,
                    nameof(SettingsReloadCoordinator),
                    "Engine settings reload was rejected; runtime settings were unchanged.",
                    exception);
            }
        }

        private void LogReloadError(string message, Exception exception)
            => logger.Error(
                LogCategory.Root,
                nameof(SettingsReloadCoordinator),
                message,
                exception);

        private void ReloadGameSettings(StableResourceChange change)
        {
            if (change.ChangeType == ResourceChangeType.Deleted)
                return;

            try
            {
                var settings = sources.LoadSettings(ConfigurationOwner.Game);
                if (settings is not null && game is IGameSettingsConsumer consumer)
                    consumer.ConfigureSettings(settings);
            }
            catch (Exception exception)
            {
                logger.Error(
                    LogCategory.Root,
                    nameof(SettingsReloadCoordinator),
                    "Game settings reload was rejected; runtime settings were unchanged.",
                    exception);
            }
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref disposed, 1) != 0)
                return;

            engineWatcher.Dispose();
            engineStabilizer.Dispose();
        }
    }
}
