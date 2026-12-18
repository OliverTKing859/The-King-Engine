using TKingEngine.API.Module.Renderer;
using TKingEngine.Internal.Composition;

namespace TKingEngine.Modules.Renderer.Contracts;

[ModuleContractPolicy("Renderer", "Composition")]
internal interface IRendererContract
{
    IRenderer Renderer { get; }
    double RenderRateHz { get; }
}
