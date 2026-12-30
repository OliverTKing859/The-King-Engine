using System.Runtime.InteropServices;

using TKingEngine.API.Module.Mesh.Element;
using TKingEngine.API.Module.Mesh.Element.Format;

using TKingEngine.Internal.Mesh.Data;

namespace TKingEngine.Modules.Renderer.Manager;

/// <summary>Builds CPU-side positions for the renderer's mesh debug visualizations.</summary>
internal static class MeshDebugGeometry
{
    // ════════════════════════════════════════════════════════════════════════════════
    // DEBUG GEOMETRY
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>
    /// Resolves each index entry to its vertex position, preserving order and duplicates.
    /// </summary>
    internal static float[] BuildIndexMarkerPositions(MeshData mesh)
    {
        ArgumentNullException.ThrowIfNull(mesh);

        (int offset, int components) = FindPositionElement(mesh);

        int stride = mesh.LayoutDefinition.Stride;

        ReadOnlySpan<byte> vertexData = mesh.VertexData.Span;
        ReadOnlySpan<uint> indexData = MemoryMarshal.Cast<byte, uint>(mesh.IndexData.Span);

        int indexCount = checked((int)mesh.IndexCount);
        if (indexData.Length < indexCount)
            throw new InvalidOperationException(
                $"Mesh '{mesh.Name}' declares {mesh.IndexCount} indices but contains only {indexData.Length} index entries."
                );

        var positions = new float[checked(indexCount * 3)];
        for (int i = 0; i < indexCount; i++)
        {
            uint vertexIndex = indexData[i];
            WritePosition(
                vertexData,
                ResolveVertexIndex(vertexIndex, mesh),
                stride,
                offset,
                components,
                positions,
                i * 3
                );
        }

        return positions;
    }

    /// <summary>
    /// Builds three line segments for every triangle, using index triples when present
    /// and sequential vertex triples for non-indexed meshes.
    /// </summary>
    internal static float[] BuildTriangleEdgePositions(MeshData mesh)
    {
        ArgumentNullException.ThrowIfNull(mesh);

        (int offset, int components) = FindPositionElement(mesh);
        int stride = mesh.LayoutDefinition.Stride;

        ReadOnlySpan<byte> vertexData = mesh.VertexData.Span;
        ReadOnlySpan<uint> indexData = MemoryMarshal.Cast<byte, uint>(mesh.IndexData.Span);

        bool indexed = mesh.IndexCount > 0;

        int elementCount = checked((int)(indexed ? mesh.IndexCount : mesh.VertexCount));
        if (indexed && indexData.Length < elementCount)
            throw new InvalidOperationException(
                $"Mesh '{mesh.Name}' declares {mesh.IndexCount} indices but contains only {indexData.Length} index entries."
                );

        int triangleCount = elementCount / 3;

        var positions = new float[checked(triangleCount * 18)];

        int destination = 0;

        for (int triangle = 0; triangle < triangleCount; triangle++)
        {
            int first = triangle * 3;
            uint a = indexed ? indexData[first] : checked((uint)first);
            uint b = indexed ? indexData[first + 1] : checked((uint)(first + 1));
            uint c = indexed ? indexData[first + 2] : checked((uint)(first + 2));

            WriteEdge(
                vertexData,
                stride,
                offset,
                components,
                mesh,
                a,
                b,
                positions,
                ref destination
                );
            WriteEdge(
                vertexData,
                stride,
                offset,
                components,
                mesh,
                b,
                c,
                positions,
                ref destination
                );
            WriteEdge(
                vertexData,
                stride,
                offset,
                components,
                mesh,
                c,
                a,
                positions,
                ref destination
                );
        }

        return positions;
    }

    // ════════════════════════════════════════════════════════════════════════════════
    // HELPER METHODS
    // ════════════════════════════════════════════════════════════════════════════════
    private static void WriteEdge(
        ReadOnlySpan<byte> vertexData,
        int                stride,
        int                offset,
        int                components,
        MeshData           mesh,
        uint               from,
        uint               to,
        float[]            destination,
        ref int            destinationOffset
        )
    {
        WritePosition(
            vertexData,
            ResolveVertexIndex(from, mesh),
            stride,
            offset,
            components,
            destination,
            destinationOffset
            );
        destinationOffset += 3;
        WritePosition(
            vertexData,
            ResolveVertexIndex(to, mesh),
            stride,
            offset,
            components,
            destination,
            destinationOffset
            );
        destinationOffset += 3;
    }

    private static int ResolveVertexIndex(uint index, MeshData mesh)
    {
        if (index >= mesh.VertexCount)
            throw new InvalidOperationException(
                $"Mesh '{mesh.Name}' index {index} is outside the vertex range {mesh.VertexCount}."
                );

        return checked((int)index);
    }

    private static (int Offset, int Components) FindPositionElement(MeshData mesh)
    {
        MeshVertexLayout layout = mesh.LayoutDefinition;

        foreach (MeshVertexElement element in layout.Elements)
        {
            if (string.Equals(
                element.Semantic,
                "POSITION",
                StringComparison.OrdinalIgnoreCase
                ))
                return Validate(element, mesh);

            if (element.Location == 0)
                return Validate(element, mesh);
        }

        return Validate(layout.Elements[0], mesh);
    }

    private static (int Offset, int Components) Validate(MeshVertexElement element, MeshData mesh)
    {
        if (element.Format != MeshVertexElementFormat.Float32)
            throw new NotSupportedException(
                $"Debug geometry requires a Float32 position attribute; mesh '{mesh.Name}' uses {element.Format}."
                );

        return (element.Offset, element.ComponentCount);
    }

    private static void WritePosition(
        ReadOnlySpan<byte> vertexData,
        int                vertexIndex,
        int                stride,
        int                offset,
        int                components,
        float[]            destination,
        int                destinationIndex
        )
    {
        ReadOnlySpan<byte> vertex = vertexData.Slice(vertexIndex * stride + offset);
        destination[destinationIndex] = MemoryMarshal.Read<float>(vertex);
        destination[destinationIndex + 1] = components > 1 ? MemoryMarshal.Read<float>(vertex.Slice(4)) : 0f;
        destination[destinationIndex + 2] = components > 2 ? MemoryMarshal.Read<float>(vertex.Slice(8)) : 0f;
    }
}
