using System.Runtime.InteropServices;

using Xunit;

using TKingEngine.API.Module.Mesh.Element;
using TKingEngine.API.Module.Mesh.Element.Format;

using TKingEngine.Internal.Mesh.Data;

using TKingEngine.Modules.Renderer.Manager;

namespace TKingEngine.Tests.Modules.Renderer;

public sealed class MeshDebugGeometryTests
{
    private static readonly MeshVertexLayout PositionLayout = new(
        new MeshVertexElement(
            "POSITION",
            3,
            MeshVertexElementFormat.Float32,
            0,
            0
            )
        );

    [Fact]
    public void BuildTriangleEdgePositions_ResolvesIndexTriplesIntoThreeOrderedEdges()
    {
        MeshData mesh = CreateMesh(
            [10f, 11f, 12f, 20f, 21f, 22f, 30f, 31f, 32f],
            [2u, 0u, 1u]
            );

        float[] edges = MeshDebugGeometry.BuildTriangleEdgePositions(mesh);

        Assert.Equal(
            new float[]
            {
                30f, 31f, 32f, 10f, 11f, 12f,
                10f, 11f, 12f, 20f, 21f, 22f,
                20f, 21f, 22f, 30f, 31f, 32f
            },
            edges
            );
    }

    [Fact]
    public void BuildTriangleEdgePositions_UsesSequentialTriplesForNonIndexedMesh()
    {
        MeshData mesh = CreateMesh(
            [1f, 2f, 3f, 4f, 5f, 6f, 7f, 8f, 9f],
            indices: null
            );

        float[] edges = MeshDebugGeometry.BuildTriangleEdgePositions(mesh);

        Assert.Equal(
            new float[]
            {
                1f, 2f, 3f, 4f, 5f, 6f,
                4f, 5f, 6f, 7f, 8f, 9f,
                7f, 8f, 9f, 1f, 2f, 3f
            },
            edges
            );
    }

    [Fact]
    public void BuildIndexMarkerPositions_PreservesIndexOrderAndRepeatedReferences()
    {
        MeshData mesh = CreateMesh(
            [10f, 11f, 12f, 20f, 21f, 22f, 30f, 31f, 32f],
            [2u, 2u, 0u]
            );

        float[] markers = MeshDebugGeometry.BuildIndexMarkerPositions(mesh);

        Assert.Equal(
            new float[]
            {
                30f, 31f, 32f,
                30f, 31f, 32f,
                10f, 11f, 12f
            },
            markers
            );
    }

    [Fact]
    public void BuildTriangleEdgePositions_RejectsOutOfRangeIndices()
    {
        MeshData mesh = CreateMesh(
            [0f, 0f, 0f, 1f, 0f, 0f, 0f, 1f, 0f],
            [0u, 1u, 3u]
            );

        Assert.Throws<InvalidOperationException>(() => MeshDebugGeometry.BuildTriangleEdgePositions(mesh));
    }

    [Fact]
    public void BuildIndexMarkerPositions_RejectsOutOfRangeIndices()
    {
        MeshData mesh = CreateMesh(
            [0f, 0f, 0f, 1f, 0f, 0f, 0f, 1f, 0f],
            [3u]
            );

        Assert.Throws<InvalidOperationException>(() => MeshDebugGeometry.BuildIndexMarkerPositions(mesh));
    }

    private static MeshData CreateMesh(float[] positions, uint[]? indices)
        => new(
            "DebugGeometryTestMesh",
            MemoryMarshal.AsBytes(positions.AsSpan()).ToArray(),
            indices is null
                ? ReadOnlyMemory<byte>.Empty
                : MemoryMarshal.AsBytes(indices.AsSpan()).ToArray(),
            PositionLayout
            );
}
