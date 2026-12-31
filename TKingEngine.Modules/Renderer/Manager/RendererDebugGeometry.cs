using System.Runtime.InteropServices;

using TKingEngine.API.Module.Mesh.Element;
using TKingEngine.API.Module.Mesh.Element.Format;

using TKingEngine.Internal.Core.Frame;
using TKingEngine.Internal.Mesh.Data;

using TKingEngine.Modules.Graphics.Contracts;
using TKingEngine.Modules.Renderer.Pass.Context;
using TKingEngine.Modules.Renderer.Queue;

using TKingEngine.Neutral.Graphics.Binding.Buffer;
using TKingEngine.Neutral.Graphics.Buffer;
using TKingEngine.Neutral.Graphics.Commands.Draw;
using TKingEngine.Neutral.Graphics.Pipeline;
using TKingEngine.Neutral.Graphics.Shader.Pipeline.State;

namespace TKingEngine.Modules.Renderer.Manager
{
    /// <summary>
    ///     Draws the F9/F10 debug geometry — triangle edges and index markers — and owns
    ///     the per-mesh GPU buffers backing both.
    /// </summary>
    internal sealed class RendererDebugGeometry
    {
        // ═══ F10 index markers share one procedural quad pipeline.
        private static readonly GraphicsShaderPipelineDescription MarkerPipeline =
            new("engine://shaders/ddebug/markers.vert");

        private static readonly GraphicsShaderPipelineDescription TriangleEdgePipeline =
            new("engine://shaders/ddebug/triangle-edges.vert");

        private static readonly GraphicsVertexLayout MarkerInstanceLayout =
            new(
                new[] { new MeshVertexElement(
                    "POSITION",
                    3,
                    MeshVertexElementFormat.Float32,
                    0,
                    0
                    ) },
                3 * sizeof(float),
                GraphicsVertexInputRate.Instance
                );

        private static readonly GraphicsVertexLayout PositionLayout =
            new(
                new[] { new MeshVertexElement(
                    "POSITION",
                    3,
                    MeshVertexElementFormat.Float32,
                    0,
                    0
                    ) },
                3 * sizeof(float)
                );

        private const uint MarkerQuadVertexCount = 6;

        // ═══ Marker instance buffers are built once per mesh and reused for every frame.
        private readonly Dictionary<MeshData, MarkerInstanceBuffers> _markerInstanceBuffers = new();

        /// <summary>Whether any per-mesh debug buffers have been created.</summary>
        public bool HasBuffers => _markerInstanceBuffers.Count > 0;

        // ════════════════════════════════════════════════════════════════════════════════
        // DEBUG DRAWING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Records instanced debug marker quads for each index entry.
        /// </summary>
        public void DrawMarkerInstances(
            RenderPassContext              pass,
            IGraphicsManager               graphics,
            RenderObject                   renderObject,
            MeshData                       mesh,
            FrameContext                   renderContext,
            uint                           markerCount
            )
        {
            if (markerCount == 0)
                return;

            GraphicsBuffer? instances = GetMarkerInstanceBuffer(graphics, mesh);
            if (instances is null)
                return;

            pass.Render.Draw(new GraphicsDrawCommand(
                MarkerQuadVertexCount,
                0,
                new GraphicsBufferBinding(
                    instances,
                    null,
                    MarkerInstanceLayout
                    ),
                null,
                MarkerPipeline,
                renderObject.Model,
                renderContext.View,
                renderContext.Projection,
                GraphicsPolygonMode.Fill,
                GraphicsPrimitiveTopology.TriangleList,
                markerCount
                )
            );
        }

        public void DrawTriangleEdges(
            RenderPassContext pass,
            IGraphicsManager  graphics,
            RenderObject      renderObject,
            MeshData          mesh,
            FrameContext      renderContext
            )
        {
            GraphicsBuffer? edgeBuffer = GetTriangleEdgeBuffer(
                graphics,
                mesh,
                out uint edgeVertexCount
                );
            if (edgeBuffer is null || edgeVertexCount == 0)
                return;

            pass.Render.Draw(new GraphicsDrawCommand(
                edgeVertexCount,
                0,
                new GraphicsBufferBinding(
                    edgeBuffer,
                    null,
                    PositionLayout
                    ),
                null,
                TriangleEdgePipeline,
                renderObject.Model,
                renderContext.View,
                renderContext.Projection,
                GraphicsPolygonMode.Fill,
                GraphicsPrimitiveTopology.LineList
                )
            );
        }

        public void DisposeBuffers()
        {
            foreach (MarkerInstanceBuffers buffers in _markerInstanceBuffers.Values)
            {
                buffers.IndexMarkers?.Dispose();
                buffers.TriangleEdges?.Dispose();
            }

            _markerInstanceBuffers.Clear();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private GraphicsBuffer? GetTriangleEdgeBuffer(
            IGraphicsManager graphics,
            MeshData         mesh,
            out uint         edgeVertexCount
            )
        {
            if (!_markerInstanceBuffers.TryGetValue(mesh, out MarkerInstanceBuffers? buffers))
            {
                buffers = new MarkerInstanceBuffers();
                _markerInstanceBuffers.Add(mesh, buffers);
            }

            if (!buffers.TriangleEdgesCreated)
            {
                buffers.TriangleEdgesCreated = true;
                float[] positions = MeshDebugGeometry.BuildTriangleEdgePositions(mesh);
                if (positions.Length > 0)
                {
                    var device = graphics.TryGetDevice()
                        ?? throw new InvalidOperationException(
                            "Triangle-edge rendering requires an initialized graphics device."
                            );

                    buffers.TriangleEdges = device.CreateBuffer(
                        new GraphicsBufferDescriptor(
                            checked((ulong)(positions.Length * sizeof(float))),
                            GraphicsBufferUsage.Vertex | GraphicsBufferUsage.TransferDestination,
                            GraphicsBufferCpuAccess.None,
                            GraphicsBufferUpdateMode.Static,
                            GraphicsBufferMemoryPreference.DeviceLocalPreferred
                            ),
                        MemoryMarshal.AsBytes(positions.AsSpan())
                        );
                    buffers.TriangleEdgeVertexCount = checked((uint)(positions.Length / 3));
                }
            }

            edgeVertexCount = buffers.TriangleEdgeVertexCount;

            return buffers.TriangleEdges;
        }

        private GraphicsBuffer? GetMarkerInstanceBuffer(
            IGraphicsManager graphics,
            MeshData         mesh
            )
        {
            if (!_markerInstanceBuffers.TryGetValue(mesh, out MarkerInstanceBuffers? buffers))
            {
                buffers = new MarkerInstanceBuffers();
                _markerInstanceBuffers.Add(mesh, buffers);
            }

            buffers.IndexMarkers ??= CreateMarkerInstanceBuffer(graphics, mesh);

            return buffers.IndexMarkers;
        }

        private static GraphicsBuffer? CreateMarkerInstanceBuffer(
            IGraphicsManager graphics,
            MeshData         mesh
            )
        {
            float[] positions = MeshDebugGeometry.BuildIndexMarkerPositions(mesh);

            if (positions.Length == 0)
                return null;

            var device = graphics.TryGetDevice()
                ?? throw new InvalidOperationException(
                    "Debug markers require an initialized graphics device."
                    );

            return device.CreateBuffer(
                new GraphicsBufferDescriptor(
                    checked((ulong)(positions.Length * sizeof(float))),
                    GraphicsBufferUsage.Vertex | GraphicsBufferUsage.TransferDestination,
                    GraphicsBufferCpuAccess.None,
                    GraphicsBufferUpdateMode.Static,
                    GraphicsBufferMemoryPreference.DeviceLocalPreferred
                    ),

                MemoryMarshal.AsBytes(positions.AsSpan())
                );
        }
    }
}