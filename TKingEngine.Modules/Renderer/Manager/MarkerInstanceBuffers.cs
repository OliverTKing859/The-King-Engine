using TKingEngine.Neutral.Graphics.Buffer;

namespace TKingEngine.Modules.Renderer.Manager
{
    /// <summary>
    ///     GPU buffer state for marker instance and triangle edge debug rendering.
    /// </summary>
    internal sealed class MarkerInstanceBuffers
    {
        public GraphicsBuffer? IndexMarkers;
        public GraphicsBuffer? TriangleEdges;
        public uint            TriangleEdgeVertexCount;
        public bool            TriangleEdgesCreated;
    }
}