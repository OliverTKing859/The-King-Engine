using TKingEngine.API.Core.Time;
using TKingEngine.Internal.Composition;
using TKingEngine.Internal.Core.Time;

namespace TKingEngine.Modules.Time.Contracts;

[ModuleServiceContract("Time", "Composition")]
internal interface ITimeServices
{
    ITime Time { get; }
    IEngineTime EngineTime { get; }
    TKingEngine.Internal.Core.Time.Timing.ITimeUpdater TimeUpdater { get; }
}
