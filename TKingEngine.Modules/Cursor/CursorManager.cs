using TKingEngine.Abstractions.Core.Lifecycle;

using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Modules.Cursor.State;

namespace TKingEngine.Modules.Cursor
{
    /// <summary>
    ///     🧠 Module-level manager responsible for integrating cursor confinement processing into the engine lifecycle.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The CursorManager executes during the PreTick phase to ensure cursor confinement is processed before downstream systems consume input.
    ///     </para>
    ///     <para>
    ///         Lifecycle pipeline processing:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="PreTick"/></term>
    ///                 <description>🔄 <i>Enforces cursor window boundary confinement ahead of main tick processing.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="CursorState"/>
    ///         <seealso cref="IPreTickable"/>
    ///     </para>
    /// </remarks>
    public sealed class CursorManager : IPreTickable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Internal cursor operational state provider.</i></summary>
        
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly CursorState state;
        /// <summary>📦 Gets the internal cursor state tracking object.</summary>
        public CursorState State => state;
        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Creates a new instance of <see cref="CursorManager"/>.
        /// </summary>
        /// <param name="state">Shared cursor state instance used during engine execution.</param>
        public CursorManager(CursorState state)
        {
            this.state = state;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PRETICK
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        /// <remarks>
        ///     <para>
        ///         The delta parameter is currently unused because confinement does not depend on elapsed frame time.
        ///     </para>
        /// </remarks>
        /// <param name="delta">⌛ <i>The elapsed frame time delta in seconds.</i></param>
        public void PreTick(double delta)
        {
            state.ApplyConfinement();
        }
    }
}
