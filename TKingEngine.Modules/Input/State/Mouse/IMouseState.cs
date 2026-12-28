using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Internal.Input;
using TKingEngine.Internal.Input.Sink.Mouse;

namespace TKingEngine.Modules.Input.State.Mouse
{
    /// <summary>
    ///     🤝 <b>Mouse input state contract</b> defining access to mouse position,
    ///     frame deltas, button states, and frame management operations.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📦 Exposes the mouse state maintained by an implementation without
    ///         exposing setters for the tracked values.
    ///     </para>
    ///
    ///     <para>
    ///         🔄 Provides the operations required to advance and finalize the
    ///         mouse input state across frame boundaries.
    ///     </para>
    ///
    ///     <para>
    ///         🖱️ Inherits mouse input callbacks from <see cref="IMouseSink"/>
    ///         and delta reset functionality from <see cref="IMouseDeltaReset"/>.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IMouseSink"/>
    ///         <seealso cref="IMouseDeltaReset"/>
    ///     </para>
    /// </remarks>
    internal interface IMouseState : IMouseSink, IMouseDeltaReset
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Absolute mouse cursor position in display coordinates.</summary>
        Vec2F<double> MousePosition { get; }

        /// <summary>📦 Accumulated mouse movement delta for the current frame.</summary>
        Vec2F<double> MouseDelta { get; }

        /// <summary>📦 Accumulated mouse scroll delta for the current frame.</summary>
        Vec2F<double> ScrollDelta { get; }

        /// <summary>📦 Bitmask representing the mouse buttons currently pressed.</summary>
        ulong CurrentMouseButtons { get; }

        /// <summary>📦 Bitmask representing the mouse buttons pressed during the previous frame.</summary>
        ulong PreviousMouseButtons { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // FRAME MANAGEMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔄 Commits the current mouse state as the previous frame state.</summary>
        void CommitFrame();

        /// <summary>🔄 Finalizes processing for the current mouse input frame.</summary>
        void EndFrame();
    }
}
