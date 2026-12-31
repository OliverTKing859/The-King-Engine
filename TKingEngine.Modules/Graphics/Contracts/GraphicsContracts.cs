using TKingEngine.API.Module.Graphics;

using TKingEngine.Internal.Composition;

using TKingEngine.Neutral.Graphics.Device;

namespace TKingEngine.Modules.Graphics.Contracts;

[ModuleContractPolicy("Graphics", "Composition")]
public interface IGraphicsPlatformContract
{
    IGraphics Graphics { get; }
    void Resize(uint width, uint height);
}

[ModuleContractPolicy("Graphics", "Mesh", "Texture", "Composition")]
public interface IGraphicsDeviceProvider
{
    GraphicsDevice? TryGetDevice();
}

[ModuleContractPolicy("Graphics", "Shader", "Composition")]
public interface IGraphicsPipelineInvalidationSink
{
    void RequestPipelineInvalidation(string vertexShaderLogicalPath);
}

[ModuleContractPolicy("Graphics", "Renderer", "Composition")]
public interface IGraphicsDebugState
{
    bool VerticesEnabled { get; }
    bool IndicesEnabled { get; }
    bool TexturesEnabled { get; }
}
