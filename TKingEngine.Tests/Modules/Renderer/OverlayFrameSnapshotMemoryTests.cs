using System.Runtime.InteropServices;

using Xunit;

using TKingEngine.Internal.Core.Overlay;

namespace TKingEngine.Tests.Modules.Renderer
{
    /// <summary>
    ///     Verifies the new <see cref="OverlayFrameSnapshot"/> shape with
    ///     <see cref="ReadOnlyMemory{T}"/> for vertices and indices.
    /// </summary>
    public sealed class OverlayFrameSnapshotMemoryTests
    {
        [Fact]
        public void Snapshot_AcceptsEmptyArrays_AsReadOnlyMemory()
        {
            var snapshot = new OverlayFrameSnapshot(
                Width: 100,
                Height: 100,
                Vertices: Array.Empty<OverlayVertex>(),
                Indices: Array.Empty<ushort>(),
                Commands: [],
                FontAtlasRgba: Array.Empty<byte>(),
                FontAtlasWidth: 0,
                FontAtlasHeight: 0,
                FontAtlasGeneration: 0
                );

            Assert.Equal(0, snapshot.Vertices.Length);
            Assert.Equal(0, snapshot.Indices.Length);
        }

        [Fact]
        public void Snapshot_VerticesSpan_ReturnsCorrectData()
        {
            var vertices = new OverlayVertex[]
            {
                new(1f, 2f, 0.5f, 0.5f, 0xFFFFFFFF),
                new(3f, 4f, 0.1f, 0.9f, 0xFF0000FF),
            };

            var snapshot = new OverlayFrameSnapshot(
                Width: 100, Height: 100,
                Vertices: vertices,
                Indices: Array.Empty<ushort>(),
                Commands: [],
                FontAtlasRgba: Array.Empty<byte>(),
                FontAtlasWidth: 0, FontAtlasHeight: 0, FontAtlasGeneration: 0
                );

            ReadOnlySpan<OverlayVertex> span = snapshot.Vertices.Span;
            Assert.Equal(2, span.Length);
            Assert.Equal(1f, span[0].PositionX);
            Assert.Equal(3f, span[1].PositionX);
        }

        [Fact]
        public void Snapshot_IndicesSpan_CanBeReinterpretedAsBytes()
        {
            var indices = new ushort[] { 0, 1, 2, 2, 3, 0 };

            var snapshot = new OverlayFrameSnapshot(
                Width: 100, Height: 100,
                Vertices: Array.Empty<OverlayVertex>(),
                Indices: indices,
                Commands: [],
                FontAtlasRgba: Array.Empty<byte>(),
                FontAtlasWidth: 0, FontAtlasHeight: 0, FontAtlasGeneration: 0
                );

            ReadOnlySpan<byte> bytes = MemoryMarshal.AsBytes(snapshot.Indices.Span);
            Assert.Equal(indices.Length * sizeof(ushort), bytes.Length);
        }

        [Fact]
        public void Snapshot_VerticesSpan_CanBeReinterpretedAsBytes()
        {
            var vertices = new OverlayVertex[] { new(0, 0, 0, 0, 0xFFFFFFFF) };

            var snapshot = new OverlayFrameSnapshot(
                Width: 100, Height: 100,
                Vertices: vertices,
                Indices: Array.Empty<ushort>(),
                Commands: [],
                FontAtlasRgba: Array.Empty<byte>(),
                FontAtlasWidth: 0, FontAtlasHeight: 0, FontAtlasGeneration: 0
                );

            ReadOnlySpan<byte> bytes = MemoryMarshal.AsBytes(snapshot.Vertices.Span);
            Assert.Equal(vertices.Length * Marshal.SizeOf<OverlayVertex>(), bytes.Length);
        }

        [Fact]
        public void Snapshot_Commands_RemainsIReadOnlyList()
        {
            var commands = new[]
            {
                new OverlayDrawCommand(6, 0, 0, OverlayTextureHandle.FontAtlas,
                    new OverlayClipRect(
                        0,
                        0,
                        100,
                        100
                        )
                )
            };

            var snapshot = new OverlayFrameSnapshot(
                Width: 100, Height: 100,
                Vertices: Array.Empty<OverlayVertex>(),
                Indices: Array.Empty<ushort>(),
                Commands: commands,
                FontAtlasRgba: Array.Empty<byte>(),
                FontAtlasWidth: 0, FontAtlasHeight: 0, FontAtlasGeneration: 1
                );

            Assert.Single(snapshot.Commands);
            Assert.Equal(OverlayTextureHandle.FontAtlas, snapshot.Commands[0].Texture);
        }
    }
}
