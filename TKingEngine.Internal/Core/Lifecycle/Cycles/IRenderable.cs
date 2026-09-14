using TKingEngine.Internal.Core.Frame;

namespace TKingEngine.Internal.Core.Lifecycle.Cycles
{
    /// <summary>
    ///     🤝 <b>Lifecycle contract</b> for objects participating in visual frame rendering pipeline passes.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Invoked during the rendering phase of the engine loop, independent of fixed logic simulation ticks.
    ///     </para>
    ///     <para>
    ///         Implementations receive the shared neutral frame snapshot. Earlier render participants may
    ///         enrich that snapshot before later participants consume it.
    ///     </para>
    ///     <para>
    ///         ⚠️ Implementations should strictly avoid modifying game or simulation state inside this method.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="ITickable"/>
    ///     </para>
    /// </remarks>
    public interface IRenderable
    {
        /// <summary>
        ///     🔄 Renders the current visual frame using the provided frame state.
        /// </summary>
        /// <param name="frameContext">📋 <i>Shared neutral frame state containing timing, interpolation, framebuffer, and render data.</i></param>
        void Render(FrameContext frameContext);
    }
}
