using TKingEngine.API.Module.Renderer;
using TKingEngine.Internal.Composition;

namespace TKingEngine.Modules.Renderer.Contracts;

[ModuleServiceContract("Renderer", "Composition")]
internal interface IRendererServices
{
    IRenderer Renderer { get; }
    double RenderRateHz { get; }
}
