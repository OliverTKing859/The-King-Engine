using TKingEngine.Graphics.Commands;
using TKingEngine.Graphics.Presentation;
using TKingEngine.Internal.Core.Frame;

namespace TKingEngine.Modules.Renderer
{
    internal readonly record struct RenderPassContext(
        FrameContext Frame,
        GraphicsPresenter Presenter,
        GraphicsCommandEncoder Commands,
        GraphicsRenderEncoder Render);
}
