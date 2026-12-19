using TKingEngine.Neutral.Graphics.Commands.Encoder;
using TKingEngine.Neutral.Graphics.Commands.Encoder.Render;
using TKingEngine.Neutral.Graphics.Presentation;
using TKingEngine.Internal.Core.Frame;

namespace TKingEngine.Modules.Renderer.Pass.Context
{
    internal readonly record struct RenderPassContext(
        FrameContext Frame,
        GraphicsPresenter Presenter,
        GraphicsCommandEncoder Commands,
        GraphicsRenderEncoder Render);
}
