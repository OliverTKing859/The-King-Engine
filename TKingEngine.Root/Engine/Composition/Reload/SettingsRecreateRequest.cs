using System.Collections.Generic;
using TKingEngine.Composition.Configuration.Diff;
using TKingEngine.Composition.Configuration.Runtime;

namespace TKingEngine.Root.Engine.Composition.Reload
{
    internal sealed record SettingsRecreateRequest(
        RuntimeSettingsState Candidate,
        IReadOnlyList<SettingsChange> Changes);
}
