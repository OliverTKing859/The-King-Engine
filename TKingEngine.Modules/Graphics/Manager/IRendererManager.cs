using TKingEngine.Internal.Core.Lifecycle.Cycles;

namespace TKingEngine.Modules.Graphics.Manager
{
    /// <summary>
    ///     🧠 <b>Graphics render manager contract</b> defining the lifecycle operations required to coordinate rendering.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Combines initialization, per-frame rendering, and resource disposal
    ///         into a single lifecycle contract for the graphics manager.
    ///     </para>
    ///
    ///     <para>
    ///         🔄 Implementations are expected to provide the complete render lifecycle
    ///         through <see cref="IInitializable"/>, <see cref="IRenderable"/>, and
    ///         <see cref="IDisposable"/>.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related lifecycle contracts:</i>
    ///         <seealso cref="IInitializable"/>
    ///         <seealso cref="IRenderable"/>
    ///     </para>
    /// </remarks>
    internal interface IRendererManager :
        IInitializable,
        IRenderable,
        IDisposable
    { }
}
