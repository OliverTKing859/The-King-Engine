using TKingEngine.API.Module.Graphics;
using TKingEngine.Graphics.Device;
using TKingEngine.Graphics.Primitives;
using TKingEngine.Internal.Composition;

namespace TKingEngine.Modules.Graphics.Contracts;

[ModuleContractPolicy("Graphics", "Composition")]
internal interface IGraphicsPlatformContract
{
    IGraphics Graphics { get; }
    void Resize(GraphicsExtent2D extent);
}

[ModuleContractPolicy("Graphics", "Mesh", "Texture", "Composition")]
internal interface IGraphicsDeviceProvider
{
    GraphicsDevice? TryGetDevice();
}

[ModuleContractPolicy("Graphics", "Shader", "Composition")]
internal interface IGraphicsPipelineInvalidationSink
{
    void RequestPipelineInvalidation(string vertexShaderLogicalPath);
}

[ModuleContractPolicy("Graphics", "Renderer", "Composition")]
internal interface IGraphicsDebugState
{
    bool VerticesEnabled { get; }
    bool IndicesEnabled { get; }
    bool TexturesEnabled { get; }
}
