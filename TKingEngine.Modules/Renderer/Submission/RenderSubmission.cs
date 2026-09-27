using TKingEngine.Mathematics.Albredo;
using TKingEngine.Modules.Mesh.Domain;
using TKingEngine.Modules.Texture.Domain;

namespace TKingEngine.Modules.Renderer.Submission;

/// <summary>Immutable Game-owned draw intent transferred to the render callback owner.</summary>
internal sealed record RenderSubmission(
    MeshData Mesh,
    string ShaderPath,
    IReadOnlyDictionary<string, TextureRenderData> Textures,
    Mat4x4<float> Model,
    ulong UpdateSequence = 0);
