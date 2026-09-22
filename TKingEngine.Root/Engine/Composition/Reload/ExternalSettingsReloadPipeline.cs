using System;
using System.IO;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.Composition.Configuration.Diff;
using TKingEngine.Composition.Configuration.Mapping;
using TKingEngine.Composition.Configuration.Runtime;
using TKingEngine.Composition.Configuration.Validation;
using TKingEngine.Infrastructure.Configuration.Discovery;
using TKingEngine.Core.HotReload;
using TKingEngine.Infrastructure.Configuration.Loader;
using TKingEngine.Infrastructure.Configuration.Sources;
using TKingEngine.Infrastructure.Text.Configuration;
using TKingEngine.Root.Engine.Modules;
using TKingEngine.API.Module.Input;

namespace TKingEngine.Root.Engine.Composition.Reload
{
    /// <summary>
    /// Processes one stabilized external engine-settings change through the
    /// load/map/validate/diff/apply/commit boundary.
    /// </summary>
    internal sealed class ExternalSettingsReloadPipeline
    {
        private const string EngineSettingsFileName = "Engine.toml";

        private readonly SettingsRoot root;
        private readonly RuntimeSettingsSnapshot snapshot;
        private readonly RuntimeSettingsApplyRouter applyRouter;
        private readonly IMouseDeltaControl? mouseDeltaControl;
        private readonly Action<RuntimeSettingsState>? persisted;

        public ExternalSettingsReloadPipeline(
            SettingsRoot root,
            RuntimeSettingsSnapshot snapshot,
            WindowModule? window,
            IMouseDeltaControl? mouseDeltaControl,
            Action<RuntimeSettingsState>? persisted = null)
        {
            this.root = root ?? throw new ArgumentNullException(nameof(root));
            this.snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
            applyRouter = new RuntimeSettingsApplyRouter(window);
            this.mouseDeltaControl = mouseDeltaControl;
            this.persisted = persisted;
        }

        public SettingsReloadOutcome Process(StableResourceChange change)
        {
            ArgumentNullException.ThrowIfNull(change);

            if (!string.Equals(
                    change.Path,
                    EngineSettingsFileName,
                    StringComparison.OrdinalIgnoreCase))
                return SettingsReloadOutcome.Success(changed: false);

            if (change.ChangeType == ResourceChangeType.Deleted)
                return SettingsReloadOutcome.Failure(
                    SettingsFailureStage.FileSystem,
                    "The engine settings file was deleted.");

            try
            {
                var source = new ConfigurationSource(
                    Path.Combine(root.Path, change.Path));
                ConfigurationDocument document = new ConfigLoader().Load(source);
                MappedEngineSettings mapped = new EngineSettingsMapper().Map(document);
                SettingsValidationResult validation = new EngineSettingsValidator().Validate(
                    mapped,
                    source.Path);

                if (!validation.IsValid)
                    return SettingsReloadOutcome.Failure(
                        SettingsFailureStage.Validation,
                        string.Join(
                            Environment.NewLine,
                            validation.Errors.Select(error =>
                                $"{error.Section}.{error.Key}: {error.Reason}")));

                RuntimeSettingsState candidate = RuntimeSettingsStateFactory.Create(
                    validation.ValidatedSettings!);
                SettingsDiff diff = new RuntimeSettingsDiffCalculator().Calculate(
                    snapshot.Current,
                    candidate);

                if (!diff.HasChanges)
                    return SettingsReloadOutcome.Success(changed: false);

                SettingsApplyResult apply = applyRouter.Apply(candidate, diff);
                if (apply.Status is not SettingsApplyStatus.Applied)
                {
                    SettingsFailureStage stage = apply.Status switch
                    {
                        SettingsApplyStatus.RestartRequired
                            or SettingsApplyStatus.Unhandled => SettingsFailureStage.Policy,
                        _ => SettingsFailureStage.Apply
                    };

                    return SettingsReloadOutcome.Failure(
                        stage,
                        apply.Reason ?? $"Settings apply returned '{apply.Status}'.");
                }

                snapshot.Commit(candidate);
                persisted?.Invoke(candidate);

                mouseDeltaControl?.MouseDeltaControl();

                return SettingsReloadOutcome.Success(changed: true);
            }
            catch (SettingsMappingException exception)
            {
                return SettingsReloadOutcome.Failure(
                    SettingsFailureStage.Mapping,
                    exception.Message);
            }
            catch (FormatException exception)
            {
                return SettingsReloadOutcome.Failure(
                    SettingsFailureStage.Parse,
                    exception.Message);
            }
            catch (IOException exception)
            {
                return SettingsReloadOutcome.Failure(
                    SettingsFailureStage.FileSystem,
                    exception.Message);
            }
            catch (Exception exception)
            {
                return SettingsReloadOutcome.Failure(
                    SettingsFailureStage.Unexpected,
                    exception.Message);
            }
        }
    }
}
