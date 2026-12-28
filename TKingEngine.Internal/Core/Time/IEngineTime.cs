using TKingEngine.Internal.Core.Time.Timing;

namespace TKingEngine.Internal.Core.Time
{
    /// <summary>
    ///     ⏱️ <b>Unified engine time contract</b> combining variable frame timing,
    ///     fixed-step simulation timing, and sequential frame identification.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Provides a read-only view over the engine's active timing domains
    ///         through <see cref="IVariableTime"/>, <see cref="IFixedTime"/>, and
    ///         <see cref="IFrameTime"/>.
    ///     </para>
    ///
    ///     <para>
    ///         Mutation and advancement of the underlying timing state are
    ///         handled separately through <see cref="ITimeUpdater"/>.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IVariableTime"/>
    ///         <seealso cref="IFixedTime"/>
    ///         <seealso cref="IFrameTime"/>
    ///         <seealso cref="ITimeUpdater"/>
    ///     </para>
    /// </remarks>
    public interface IEngineTime :
        IVariableTime,
        IFixedTime,
        IFrameTime
    { }
}
