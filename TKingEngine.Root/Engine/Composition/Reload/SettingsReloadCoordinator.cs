using System;
using System.Threading;
using TKingEngine.API.Core.Game;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Input;
using TKingEngine.Composition.Configuration.Registry;
using TKingEngine.Composition.Configuration.Registration;
using TKingEngine.Infrastructure.Configuration.HotReload;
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
        private readonly IMouseDeltaControl mouseDeltaControl;
        private readonly SettingsFileWatcher engineWatcher;
        private readonly SettingsFileWatcher gameWatcher;
        private int enginePending;
        private int gamePending;
        private int disposed;

        public SettingsReloadCoordinator(
            ILogger logger,
            ConfigurationSourceRegistry sources,
            WindowModule? window,
            IGame game,
            IMouseDeltaControl mouseDeltaControl)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.sources = sources ?? throw new ArgumentNullException(nameof(sources));
            this.window = window;
            this.game = game ?? throw new ArgumentNullException(nameof(game));
            this.mouseDeltaControl = mouseDeltaControl
                ?? throw new ArgumentNullException(nameof(mouseDeltaControl));

            engineWatcher = new SettingsFileWatcher(
                sources.GetSettingsPath(ConfigurationOwner.Engine),
                () => Interlocked.Exchange(ref enginePending, 1));
            gameWatcher = new SettingsFileWatcher(
                sources.GetSettingsPath(ConfigurationOwner.Game),
                () => Interlocked.Exchange(ref gamePending, 1));
        }

        public void PreTick(double preDeltaTime)
        {
            if (Interlocked.Exchange(ref enginePending, 0) != 0)
                ReloadEngineSettings();

            if (Interlocked.Exchange(ref gamePending, 0) != 0)
                ReloadGameSettings();
        }

        private void ReloadEngineSettings()
        {
            try
            {
                var settings = sources.LoadSettings(ConfigurationOwner.Engine);
                if (settings is null)
                    return;

                if (window?.ReloadSettings(settings) == true)
                    mouseDeltaControl.MouseDeltaControl();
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

        private void ReloadGameSettings()
        {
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
            gameWatcher.Dispose();
        }
    }
}
