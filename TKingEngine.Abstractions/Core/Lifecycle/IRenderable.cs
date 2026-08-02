namespace TKingEngine.Abstractions.Core.Lifecycle
{
    /// <summary>
    ///     🤝 <b>Lifecycle contract</b> for objects participating in visual frame rendering pipeline passes.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Invoked during the rendering phase of the engine loop, independent of fixed logic simulation ticks.
    ///     </para>
    ///     <para>
    ///         Implementations receive an interpolation factor (<c>alpha</c>) to smoothly render visual states
    ///         positioned between the previous and current fixed simulation states.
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
        ///     🔄 Renders visual state using an interpolation factor for frame smoothing.
        /// </summary>
        /// <param name="alpha">⏱️ <i>Interpolation factor between previous and current simulation state (0.0 to 1.0).</i></param>
        void Render(double alpha);
    }
}
