using TKingEngine.API.Core.Time;

using TKingEngine.Core.Time.Timing;
using TKingEngine.Internal.Core.Time;

using PublicTime = TKingEngine.API.Core.Time.ITime;

namespace TKingEngine.Modules.Time.Facade
{
    /// <summary>
    ///     Adapts the internal engine timing contracts to the public game time contract.
    /// </summary>
    internal sealed class TimeFacade : PublicTime
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly IEngineTime _engineTime;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public TimeFacade(IEngineTime engineTime)
        {
            ArgumentNullException.ThrowIfNull(engineTime);

            this._engineTime = engineTime;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PUBLIC TIME ACCESS
        // ════════════════════════════════════════════════════════════════════════════════
        public double DeltaTime      => _engineTime.DeltaTime;

        public double FixedDeltaTime => _engineTime.FixedDeltaTime;

        public double TotalTime      => _engineTime.TotalTime;

        public long   UpdateSequence => checked((long)_engineTime.UpdateSequence);
    }
}
