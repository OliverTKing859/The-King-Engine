using TKingEngine.API.Module.Graphics;
using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Primitives;
using TKingEngine.Internal.Composition;

namespace TKingEngine.Modules.Graphics.Contracts;

[ModuleServiceContract("Graphics", "Composition")]
internal interface IGraphicsPlatformServices
{
    IGraphics Graphics { get; }
    void Resize(GraphicsExtent2D extent);
}

[ModuleServiceContract("Graphics", "Mesh", "Texture", "Composition")]
internal interface IGraphicsDeviceProvider
{
    GraphicsDevice? TryGetDevice();
}

[ModuleServiceContract("Graphics", "Shader", "Composition")]
internal interface IGraphicsPipelineInvalidationSink
{
    void RequestPipelineInvalidation(string vertexShaderLogicalPath);
}

[ModuleServiceContract("Graphics", "Renderer", "Composition")]
internal interface IGraphicsDebugState
{
    bool VerticesEnabled { get; }
    bool IndicesEnabled { get; }
    bool TexturesEnabled { get; }
}
