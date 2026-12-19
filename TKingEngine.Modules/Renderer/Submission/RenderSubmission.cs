using TKingEngine.Neutral.Graphics.Pipeline;
using TKingEngine.Mathematics.Albredo;
using TKingEngine.Internal.Mesh.Data;
using TKingEngine.Internal.Texture.Data;
using TKingEngine.Internal.Shader.Binary;
using TKingEngine.Modules.Graphics.Contracts;

namespace TKingEngine.Modules.Renderer.Submission;

/// <summary>Immutable Game-owned draw intent transferred to the render callback owner.</summary>
internal sealed record RenderSubmission(
    MeshData Mesh,
    GraphicsPipelineDescription Pipeline,
    IReadOnlyDictionary<string, TextureRenderData> Textures,
    Mat4x4<float> Model)
{
    // Assigned by RendererManager immediately before the immutable submission
    // array is published to the Render thread. It is not changed afterward.
    public ulong UpdateSequence { get; internal set; }
}
