using TKingEngine.API.Module.Mesh.Element.Format;

namespace TKingEngine.API.Module.Mesh.Element
{
    /// <summary>
    /// Describes one attribute in a packed vertex.
    /// </summary>
    public readonly record struct MeshVertexElement(
        string                  Semantic,
        int                     ComponentCount,
        MeshVertexElementFormat Format,
        int                     Offset,
        uint                    Location
    );
}
