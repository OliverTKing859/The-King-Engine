using TKingEngine.Infrastructure.Window.Backend.Context;

namespace TKingEngine.Infrastructure.Window.API.SilkNet
{
    /// <summary>
    ///     🧱 Blueprint placeholder reserved for future Silk.NET-specific window runtime state.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This class serves as a structural blueprint and placeholder for future
    ///         Silk.NET-specific runtime context storage within the infrastructure layer.
    ///     </para>
    ///     <para>
    ///         Currently, window lifetime, construction, and backend concerns are decoupled and handled by:
    ///         <list type="bullet">
    ///             <item>
    ///                 <term><see cref="WindowBackendContext"/></term>
    ///                 <description>📒 <i>Deferred window construction context.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="SilkNetWindowBackend"/></term>
    ///                 <description>🛠️ <i>Backend wrapper delegating calls to the device implementation.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         <b>Design Note:</b> Unlike the renderer architecture, the windowing system does not require
    ///         a separate active context layer because window creation is synchronous and occurs during the <b>Activate</b> phase.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="WindowBackendContext"/>
    ///         <seealso cref="SilkNetWindowBackend"/>
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetWindowContext
    {
        // ════════════════════════════════════════════════════════════
        // BLUEPRINT EXAMPLE: Future Silk.NET-specific state
        // ════════════════════════════════════════════════════════════
        // /// <summary>🪟 Native Silk.NET window handle.</summary>
        // public IWindow? NativeWindow { get; set; }
        //
        // /// <summary>⌨️ Cached input context for this window.</summary>
        // public IInputContext? NativeInput { get; set; }
        //
        // /// <summary>🖥️ Monitor the window is currently displayed on.</summary>
        // public IMonitor? CurrentMonitor { get; set; }
        // Intentionally empty.
        // Reserved for future backend runtime state.
    }
}
