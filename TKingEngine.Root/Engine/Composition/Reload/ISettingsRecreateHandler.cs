using System.Collections.Generic;
using TKingEngine.Composition.Configuration.Diff;

namespace TKingEngine.Root.Engine.Composition.Reload
{
    /// <summary>Internal owner boundary for one subsystem's recreation.</summary>
    internal interface ISettingsRecreateHandler
    {
        bool CanHandle(IReadOnlyList<SettingsChange> changes);

        SettingsApplyResult Recreate(SettingsRecreateRequest request);
    }
}
