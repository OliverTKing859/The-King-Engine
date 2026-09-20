using TKingEngine.API.Module.Window;

namespace TKingEngine.Internal.Window.Context.InputContext
{
    /// <summary>
    ///     🤝 Contract defining the input context bridge bound to a specific platform window instance.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Provides a backend-agnostic marker contract representing a platform-specific window input context used by the engine input subsystem.
    ///     </para>
    ///     <para>
    ///         Used during input subsystem initialization to bind low-level window events (keyboard, mouse, focus)
    ///         to high-level engine input dispatchers.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="IWindowContext"/>
    ///     </para>
    /// </remarks>
    internal interface IWindowInputContext
    {
        /// <summary>Identity of the window owning this input context.</summary>
        WindowId WindowId { get; }
    }
}
