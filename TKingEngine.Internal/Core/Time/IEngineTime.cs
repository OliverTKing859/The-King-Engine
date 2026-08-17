using TKingEngine.Core.Time.Timing;

namespace TKingEngine.Internal.Core.Time
{
    /// <summary>
    ///     ⏱️ Unified read-only engine time contract exposing all runtime timing domains.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Combines variable frame timing, fixed-step simulation timing,
    ///         and monotonically increasing frame identification into a single
    ///         read-only time abstraction.
    ///     </para>
    ///
    ///     <para>
    ///         Mutation and frame advancement remain exclusively exposed through
    ///         <see cref="ITimeUpdater"/> and are therefore separated from consumers
    ///         that only require access to the current engine time state.
    ///     </para>
    /// </remarks>
    public interface IEngineTime :
        ITime,
        IFixedTime,
        IFrameTime
    {
    }
}
