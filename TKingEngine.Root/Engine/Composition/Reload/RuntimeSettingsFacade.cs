using System;
using TKingEngine.API.Core.Game;
using TKingEngine.Composition.Configuration.Runtime;
using TKingEngine.API.Module.Input;
using TKingEngine.Root.Engine.Modules;
using TKingEngine.Composition.Configuration.Persistence;

namespace TKingEngine.Root.Engine.Composition.Reload
{
    /// <summary>Game-facing runtime settings facade delegating changes to their owner.</summary>
    internal sealed class RuntimeSettingsFacade : IRuntimeSettings
    {
        private readonly RuntimeSettingsSnapshot snapshot;
        private readonly WindowModule? window;
        private readonly IMouseDeltaControl? mouseDeltaControl;
        private readonly string? settingsRootPath;
        private readonly SettingsWriteOriginTracker? writeOriginTracker;
        private readonly SettingsWriter writer = new();
        private RuntimePersistenceState persistenceState = RuntimePersistenceState.Clean;
        private RuntimeSettingsState persistedState;

        internal RuntimeSettingsFacade(
            RuntimeSettingsSnapshot snapshot,
            WindowModule? window,
            IMouseDeltaControl? mouseDeltaControl)
            : this(snapshot, window, mouseDeltaControl, null, null)
        {
        }

        public RuntimeSettingsFacade(
            RuntimeSettingsSnapshot snapshot,
            WindowModule? window,
            IMouseDeltaControl? mouseDeltaControl,
            string? settingsRootPath,
            SettingsWriteOriginTracker? writeOriginTracker)
        {
            this.snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
            this.window = window;
            this.mouseDeltaControl = mouseDeltaControl;
            this.settingsRootPath = settingsRootPath;
            this.writeOriginTracker = writeOriginTracker;
            persistedState = snapshot.Current;
        }

        internal RuntimePersistenceState PersistenceState => persistenceState;

        internal RuntimeSettingsState PersistedState => persistedState;

        internal void MarkExternallyPersisted(RuntimeSettingsState state)
        {
            ArgumentNullException.ThrowIfNull(state);

            persistedState = state;
            persistenceState = RuntimePersistenceState.Clean;
        }

        public RuntimeSettingsChangeResult Persist()
        {
            if (settingsRootPath is null || writeOriginTracker is null)
                return new RuntimeSettingsChangeResult(
                    RuntimeSettingsChangeStatus.PersistenceFailed,
                    "Runtime settings persistence is not configured.");

            try
            {
                return PersistCurrent();
            }
            catch (Exception exception)
            {
                return new RuntimeSettingsChangeResult(
                    RuntimeSettingsChangeStatus.Failed,
                    exception.Message);
            }
        }

        private RuntimeSettingsChangeResult PersistCurrent()
        {
            if (settingsRootPath is null || writeOriginTracker is null)
                return new RuntimeSettingsChangeResult(
                    RuntimeSettingsChangeStatus.PersistenceFailed,
                    "Runtime settings persistence is not configured.");

            try
            {
                string serialized = writer.SerializeEngineSettings(
                    settingsRootPath,
                    snapshot.Current);
                writeOriginTracker.RegisterExpectedWrite(
                    "Engine.toml",
                    SettingsWriteOriginTracker.ComputeContentHash(serialized));

                try
                {
                    writer.WriteEngineSettings(settingsRootPath, snapshot.Current);
                }
                catch
                {
                    writeOriginTracker.CancelExpectedWrite("Engine.toml");
                    throw;
                }

                persistedState = snapshot.Current;
                persistenceState = RuntimePersistenceState.Clean;
                return new RuntimeSettingsChangeResult(RuntimeSettingsChangeStatus.Applied);
            }
            catch (Exception exception)
            {
                persistenceState = RuntimePersistenceState.Failed;
                return new RuntimeSettingsChangeResult(
                    RuntimeSettingsChangeStatus.PersistenceFailed,
                    exception.Message);
            }
        }

        public RuntimeSettingsChangeResult UpdateWindow(WindowSettingsChange change)
        {
            if (!change.HasChanges)
                return new RuntimeSettingsChangeResult(
                    RuntimeSettingsChangeStatus.NoChange);

            if (change.Title is not null
                || change.Width.HasValue
                || change.Height.HasValue
                || change.Resizable.HasValue)
                return new RuntimeSettingsChangeResult(
                    RuntimeSettingsChangeStatus.Unhandled,
                    "Only Window.Mode has a runtime apply owner.");

            if (!change.Mode.HasValue)
                return new RuntimeSettingsChangeResult(
                    RuntimeSettingsChangeStatus.NoChange);

            if (window is null)
                return new RuntimeSettingsChangeResult(
                    RuntimeSettingsChangeStatus.Failed,
                    "Window settings changed but no WindowModule is active.");

            RuntimeSettingsState current = snapshot.Current;
            if (current.Window.Mode == change.Mode.Value)
                return new RuntimeSettingsChangeResult(
                    RuntimeSettingsChangeStatus.NoChange);

            bool applied;
            try
            {
                applied = window.RequestMode(change.Mode.Value);
            }
            catch (Exception exception)
            {
                return new RuntimeSettingsChangeResult(
                    RuntimeSettingsChangeStatus.Failed,
                    exception.Message);
            }

            if (!applied)
                return new RuntimeSettingsChangeResult(
                    RuntimeSettingsChangeStatus.NoChange);

            snapshot.Commit(current.WithWindow(
                current.Window with { Mode = change.Mode.Value }));
            mouseDeltaControl?.MouseDeltaControl();
            persistenceState = RuntimePersistenceState.Dirty;

            return new RuntimeSettingsChangeResult(
                RuntimeSettingsChangeStatus.Applied);
        }
    }
}
