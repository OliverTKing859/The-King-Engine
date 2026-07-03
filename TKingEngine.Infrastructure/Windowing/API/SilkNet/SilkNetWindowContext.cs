using TKingEngine.Infrastructure.Windowing.Backend;

namespace TKingEngine.Infrastructure.Windowing.API.SilkNet
{
    /// <summary>
    ///     🚧 [BLUEPRINT] Reserved for future Silk.NET-specific window context.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This class is intentionally left empty and serves as a placeholder
    ///         for future Silk.NET-specific window state management.
    ///     </para>
    ///
    ///     <para>
    ///         Currently, all window lifetime and backend concerns are handled by:
    ///     </para>
    ///
    ///     <list type="bullet">
    ///         <item><see cref="WindowBackendContext"/> — Deferred window construction context</item>
    ///         <item><see cref="SilkNetWindowBackend"/> — Backend wrapper around <c>WindowDevice</c></item>
    ///         <item><see cref="WindowDevice"/> — Silk.NET window implementation</item>
    ///     </list>
    ///
    ///     <para>
    ///         If you need to store Silk.NET-specific runtime state (e.g. native
    ///         window handles, input context caching, or monitor info), add it here.
    ///     </para>
    ///
    ///     <para>
    ///         <strong>Design Note:</strong> Unlike the renderer architecture,
    ///         the window system does not require a separate context layer because
    ///         window creation is synchronous and happens during the Activate phase.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Infrastructure</c> (Silk.NET seam).
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetWindowContext
    {
        // ════════════════════════════════════════════════════════════
        // BLUEPRINT EXAMPLE: Future Silk.NET-specific state
        // ════════════════════════════════════════════════════════════
        // /// <summary>Native Silk.NET window handle.</summary>
        // public IWindow? NativeWindow { get; set; }
        //
        // /// <summary>Cached input context for this window.</summary>
        // public IInputContext? NativeInput { get; set; }
        //
        // /// <summary>Monitor the window is currently displayed on.</summary>
        // public IMonitor? CurrentMonitor { get; set; }
    }
}
