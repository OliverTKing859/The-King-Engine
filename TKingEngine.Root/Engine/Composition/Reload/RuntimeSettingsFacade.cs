using System;
using TKingEngine.API.Core.Game;
using TKingEngine.Composition.Configuration.Diff;
using TKingEngine.Composition.Configuration.Mapping;
using TKingEngine.Composition.Configuration.Runtime;
using TKingEngine.Composition.Configuration.Validation;
using TKingEngine.API.Module.Input;
using TKingEngine.Root.Engine.Modules;
using TKingEngine.Composition.Configuration.Persistence;

namespace TKingEngine.Root.Engine.Composition.Reload
{
    /// <summary>Game-facing runtime settings facade using the common apply pipeline.</summary>
    internal sealed class RuntimeSettingsFacade : IRuntimeSettings
    {
        private readonly RuntimeSettingsSnapshot snapshot;
        private readonly RuntimeSettingsApplyRouter router;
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
            router = new RuntimeSettingsApplyRouter(window);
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

            RuntimeSettingsState current = snapshot.Current;
            var candidateWindow = current.Window with
            {
                Mode = change.Mode ?? current.Window.Mode,
                Width = change.Width ?? current.Window.Width,
                Height = change.Height ?? current.Window.Height,
                Resizable = change.Resizable ?? current.Window.Resizable,
                Title = change.Title ?? current.Window.Title
            };
            var mapped = new MappedEngineSettings(
                candidateWindow,
                current.Graphics);
            SettingsValidationResult validation = new EngineSettingsValidator().Validate(mapped);

            if (!validation.IsValid)
                return new RuntimeSettingsChangeResult(
                    RuntimeSettingsChangeStatus.Invalid,
                    string.Join(
                        Environment.NewLine,
                        validation.Errors.Select(error =>
                            $"{error.Section}.{error.Key}: {error.Reason}")));

            RuntimeSettingsState candidate = RuntimeSettingsStateFactory.Create(
                validation.ValidatedSettings!);
            SettingsDiff diff = new RuntimeSettingsDiffCalculator().Calculate(
                current,
                candidate);
            SettingsApplyResult applied = router.Apply(candidate, diff);

            RuntimeSettingsChangeStatus status = applied.Status switch
            {
                SettingsApplyStatus.Applied => RuntimeSettingsChangeStatus.Applied,
                SettingsApplyStatus.NoChange => RuntimeSettingsChangeStatus.NoChange,
                SettingsApplyStatus.RestartRequired => RuntimeSettingsChangeStatus.RestartRequired,
                SettingsApplyStatus.RequiresRecreate => RuntimeSettingsChangeStatus.RequiresRecreate,
                SettingsApplyStatus.Unhandled => RuntimeSettingsChangeStatus.Unhandled,
                _ => RuntimeSettingsChangeStatus.Failed
            };

            if (status != RuntimeSettingsChangeStatus.Applied)
                return new RuntimeSettingsChangeResult(status, applied.Reason);

            snapshot.Commit(candidate);
            mouseDeltaControl?.MouseDeltaControl();
            persistenceState = RuntimePersistenceState.Dirty;

            RuntimeSettingsChangeResult persistence = PersistCurrent();
            return persistence.Status == RuntimeSettingsChangeStatus.Applied
                ? new RuntimeSettingsChangeResult(status)
                : persistence;
        }
    }
}
