namespace TKingEngine.Abstractions.Core.Engine.Time
{
    /// <summary>
    ///     Provides the fixed-step simulation timing surface of the engine's time authority.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The fixed-step model decouples simulation rate from render rate.
    ///         Each variable frame, <see cref="ConsumeFixedTicks"/> drains an internal
    ///         accumulator and returns the count of deterministic ticks to execute.
    ///         After all ticks are consumed, <see cref="GetInterpolationAlpha"/> provides
    ///         the fractional remainder for smooth visual interpolation.
    ///     </para>
    ///     <para>
    ///         The concrete implementation is
    ///         <see cref="TKingEngine.Core.Time.TimeManager"/>, which also implements
    ///         <see cref="ITime"/> and is passed to
    ///         <see cref="TKingEngine.Core.Engine.EngineContext"/> in both roles.
    ///     </para>
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c>.
    ///         Implemented in <c>TKingEngine.Core</c>;
    ///         consumed by <c>TKingEngine.Core.Loop.EngineLoop</c>.
    ///     </para>
    /// </remarks>
    public interface IFixedTime
    {
        // ════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Duration of a single fixed simulation tick in seconds.
        ///     Immutable after construction; defaults to <c>1/60</c> s (60 Hz).
        /// </summary>
        double FixedDeltaTime { get; }

        // ════════════════════════════════════════════════════════════
        // METHODS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Drains the internal time accumulator and returns the number of fixed-step
        ///     simulation ticks that should execute this frame.
        /// </summary>
        /// <returns>
        ///     The number of ticks to run, clamped to the implementation-defined maximum
        ///     (typically <c>5</c>) to prevent unbounded catch-up work when the frame rate
        ///     drops below the simulation rate.
        ///     Returns <c>0</c> when insufficient time has accumulated for a full tick.
        /// </returns>
        int ConsumeFixedTicks();

        /// <summary>
        ///     Returns the normalised accumulator remainder after ticks have been consumed,
        ///     for use as the interpolation alpha in render calls.
        /// </summary>
        /// <returns>
        ///     A value in <c>[0, 1)</c> representing how far the current moment lies between
        ///     the last completed simulation tick and the next scheduled tick.
        ///     Pass this to <see cref="TKingEngine.Abstractions.Engine.Core.Tick.IRenderable.Render"/>
        ///     to achieve sub-step–smooth visual output.
        /// </returns>
        double GetInterpolationAlpha();
    }
}
