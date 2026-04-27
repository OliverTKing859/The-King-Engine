namespace TKingEngine.Abstractions.Core.Engine.Time
{
    /// <summary>
    ///     Provides the variable-step frame timing surface of the engine's time authority.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="BeginFrame"/> must be called exactly once at the start of each
    ///         platform update tick, before any system reads <see cref="DeltaTime"/> or
    ///         <see cref="FrameCount"/>.
    ///     </para>
    ///     <para>
    ///         The concrete implementation is
    ///         <see cref="TKingEngine.Core.Time.TimeManager"/>, which also implements
    ///         <see cref="IFixedTime"/> and is passed to
    ///         <see cref="TKingEngine.Core.Engine.EngineContext"/> in both roles.
    ///     </para>
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c>.
    ///         Implemented in <c>TKingEngine.Core</c>;
    ///         consumed by <c>TKingEngine.Core.Loop.EngineLoop</c> and
    ///         <c>TKingEngine.Core.Game.GameContext</c>.
    ///     </para>
    /// </remarks>
    public interface ITime
    {
        // ════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Scaled delta time in seconds for the current frame.
        ///     Reflects any active time scale; equal to <see cref="UnscaledDeltaTime"/>
        ///     until a time-scale feature is introduced.
        /// </summary>
        double DeltaTime { get; }

        /// <summary>
        ///     Raw, unscaled delta time in seconds for the current frame,
        ///     unaffected by any time-scale modifier.
        ///     Use this for UI animations, timers, or any logic that should
        ///     advance at real-world speed regardless of game time scale.
        /// </summary>
        double UnscaledDeltaTime { get; }

        /// <summary>
        ///     Total number of variable-step frames that have been started
        ///     since construction or the last reset.
        ///     Incremented by <see cref="BeginFrame"/> once per call.
        /// </summary>
        ulong FrameCount { get; }

        // ════════════════════════════════════════════════════════════
        // METHODS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Advances the frame timer with the raw elapsed time reported by the platform.
        ///     Must be called exactly once per frame, before any system reads timing data.
        /// </summary>
        /// <param name="rawDeltaTime">
        ///     Wall-clock elapsed time in seconds since the previous frame,
        ///     as provided by the platform window (e.g. Silk.NET).
        ///     The implementation clamps extreme values to prevent spiral-of-death
        ///     during debugger pauses or system stalls.
        /// </param>
        void BeginFrame(double rawDeltaTime);
    }
}
