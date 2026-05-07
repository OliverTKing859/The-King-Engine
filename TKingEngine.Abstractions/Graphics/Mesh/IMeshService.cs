namespace TKingEngine.Abstractions.Graphics.Mesh
{
    /// <summary>
    /// Service interface for mesh creation, retrieval, and removal.
    /// Consumed by game-layer systems that need to manage GPU meshes
    /// without depending on the concrete MeshManager.
    /// </summary>
    public interface IMeshService
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates a new empty mesh with the given name.
        /// </summary>
        IMesh CreateMesh(string name);

        /// <summary>
        /// Returns the mesh with the given name, or null if not found.
        /// </summary>
        IMesh? GetMesh(string name);

        /// <summary>
        /// Returns true if a mesh with the given name exists.
        /// </summary>
        bool HasMesh(string name);

        /// <summary>
        /// Removes and disposes the mesh with the given name.
        /// </summary>
        void RemoveMesh(string name);
    }
}
