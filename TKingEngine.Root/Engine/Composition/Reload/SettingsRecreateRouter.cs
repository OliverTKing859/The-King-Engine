using System;
using System.Collections.Generic;
using System.Linq;
using TKingEngine.Composition.Configuration.Diff;
using TKingEngine.Composition.Configuration.Runtime;

namespace TKingEngine.Root.Engine.Composition.Reload
{
    /// <summary>Routes recreation requests to subsystem-owned handlers.</summary>
    internal sealed class SettingsRecreateRouter
    {
        private readonly IReadOnlyList<ISettingsRecreateHandler> handlers;

        public SettingsRecreateRouter(IEnumerable<ISettingsRecreateHandler> handlers)
        {
            ArgumentNullException.ThrowIfNull(handlers);
            this.handlers = handlers.ToArray();
        }

        public SettingsApplyResult Route(
            RuntimeSettingsState candidate,
            SettingsDiff diff)
        {
            ArgumentNullException.ThrowIfNull(candidate);
            ArgumentNullException.ThrowIfNull(diff);

            ISettingsRecreateHandler? handler = handlers.SingleOrDefault(
                item => item.CanHandle(diff.Changes));
            if (handler is null)
                return new SettingsApplyResult(
                    SettingsApplyStatus.RequiresRecreate,
                    "No subsystem recreation handler is registered.");

            try
            {
                return handler.Recreate(new SettingsRecreateRequest(
                    candidate,
                    diff.Changes));
            }
            catch (Exception exception)
            {
                return new SettingsApplyResult(
                    SettingsApplyStatus.Failed,
                    exception.Message);
            }
        }
    }
}
