using TKingEngine.Internal.Input.Sink.Axis;

namespace TKingEngine.Modules.Input.State.Axis
{
    /// <summary>
    ///     🤝 <b>Analog axis state contract</b> defining access to current gamepad
    ///     axis values and frame management operations.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📦 Exposes the current axis values as a read-only span indexed by
    ///         <see cref="GamepadAxis"/>.
    ///     </para>
    ///
    ///     <para>
    ///         🕹️ Inherits analog axis input callbacks from <see cref="IAxisSink"/>,
    ///         allowing incoming axis events to update the associated state.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interface:</i>
    ///         <seealso cref="IAxisSink"/>
    ///     </para>
    /// </remarks>
    internal interface IAxisState : IAxisSink
    {
        /// <summary>📦 Read-only view of the current gamepad axis values.</summary>
        ReadOnlySpan<double> Axes { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Commits the current axis state for the current input frame.</summary>
        void CommitFrame();

        /// <summary>🔄 Finalizes processing for the current axis input frame.</summary>
        void EndFrame();
    }
}
