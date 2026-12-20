using TKingEngine.Internal.Core.Diagnostics;
using TKingEngine.Internal.Core.Lifecycle.Cycles;
using TKingEngine.Internal.Core.Overlay;
using TKingEngine.Internal.Core.Threading;

namespace TKingEngine.Modules.UserInterface.Manager;

/// <summary>Internal contract for the UI subsystem manager.</summary>
internal interface IUIManager : IOverlayFrameSource, IRenderable
{
    bool RequiresRenderDisposal { get; }
    bool  IsEnabled { get; }
    void  SetEnabled(bool enabled);
    float Scale     { get; set; }

    void SetGamePanel(IReadOnlyList<(string Label, string Value)> rows);

    void BindThreadingContext(IEngineThreadingContext threading);

    /// <summary>
    ///     Binds the diagnostics sink whose snapshots are consumed during UI rendering.
    ///     Must be called before the first <see cref="IRenderable.Render"/> call.
    /// </summary>
    void BindDiagnosticsSink(IEngineDiagnosticsSink sink);

    void BindOverlayBackendFactory(IOverlayBackendFactory factory);

    /// <summary>Disposes render-thread-owned resources. Must be called on the render thread.</summary>
    void DisposeRenderResources();
}
