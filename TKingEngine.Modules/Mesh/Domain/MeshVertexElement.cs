namespace TKingEngine.Modules.Mesh.Domain
{
    /// <summary>
    ///     Beschreibt ein einzelnes Element innerhalb eines Mesh-Vertex-Layouts.
    /// </summary>
    internal readonly record struct MeshVertexElement(
        string Semantic,
        int ComponentCount,
        MeshVertexElementFormat Format,
        int Offset);
}
