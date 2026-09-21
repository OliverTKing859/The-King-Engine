using System;
using TKingEngine.Composition.Configuration.Diff;
using TKingEngine.Composition.Configuration.Runtime;
using TKingEngine.Composition.Configuration.Policy;
using TKingEngine.Root.Engine.Modules;

namespace TKingEngine.Root.Engine.Composition.Reload
{
    /// <summary>
    /// Routes typed setting changes to their owning runtime module without
    /// knowing backend implementation details.
    /// </summary>
    internal sealed class RuntimeSettingsApplyRouter
    {
        private readonly WindowModule? window;
        private readonly SettingsReloadPolicyResolver policyResolver = new();
        private readonly SettingsRecreateRouter? recreateRouter;

        public RuntimeSettingsApplyRouter(
            WindowModule? window,
            SettingsRecreateRouter? recreateRouter = null)
        {
            this.window = window;
            this.recreateRouter = recreateRouter;
        }

        public SettingsApplyResult Apply(
            RuntimeSettingsState candidate,
            SettingsDiff diff)
        {
            ArgumentNullException.ThrowIfNull(candidate);
            ArgumentNullException.ThrowIfNull(diff);

            if (!diff.HasChanges)
                return new SettingsApplyResult(SettingsApplyStatus.NoChange);

            foreach (SettingsChange change in diff.Changes)
            {
                SettingsReloadPolicy policy = policyResolver.Resolve(change);
                if (policy == SettingsReloadPolicy.RequiresRestart)
                    return new SettingsApplyResult(
                        SettingsApplyStatus.RestartRequired,
                        $"{change.Path} requires an engine restart.");
                if (policy == SettingsReloadPolicy.RequiresRecreate)
                    return recreateRouter?.Route(candidate, diff)
                        ?? new SettingsApplyResult(
                            SettingsApplyStatus.RequiresRecreate,
                            $"{change.Path} requires runtime recreation.");
                if (policy == SettingsReloadPolicy.ReadOnly)
                    return new SettingsApplyResult(
                        SettingsApplyStatus.Unhandled,
                        $"{change.Path} is read-only at runtime.");
            }

            bool hasWindowChanges = diff.Changes.Any(change =>
                change.Path.StartsWith("Window.", StringComparison.Ordinal));
            if (hasWindowChanges)
            {
                if (window is null)
                    return new SettingsApplyResult(
                        SettingsApplyStatus.Failed,
                        "Window settings changed but no WindowModule is active.");

                if (diff.Changes.All(change => change.Path == "Window.Mode"))
                {
                    window.RequestMode(candidate.Window.Mode);
                    return new SettingsApplyResult(SettingsApplyStatus.Applied);
                }

                return new SettingsApplyResult(
                    SettingsApplyStatus.Unhandled,
                    "Only Window.Mode is currently supported by the Window Runtime Change boundary.");
            }

            return new SettingsApplyResult(
                SettingsApplyStatus.Unhandled,
                "No runtime owner is registered for the changed settings.");
        }
    }
}
