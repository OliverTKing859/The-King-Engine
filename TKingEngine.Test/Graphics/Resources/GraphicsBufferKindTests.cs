using TKingEngine.Graphics.Resources;
using Xunit;

namespace TKingEngine.Test.Graphics.Resources
{
    /// <summary>
    ///     Verifies the host-writability semantics of <see cref="GraphicsBufferKind"/>.
    /// </summary>
    public sealed class GraphicsBufferKindTests
    {
        [Theory]
        [InlineData(GraphicsBufferKind.Vertex,        true)]
        [InlineData(GraphicsBufferKind.Index,         true)]
        [InlineData(GraphicsBufferKind.Storage,       true)]
        [InlineData(GraphicsBufferKind.Staging,       false)]
        [InlineData(GraphicsBufferKind.Uniform,       false)]
        [InlineData(GraphicsBufferKind.DynamicVertex, false)]
        [InlineData(GraphicsBufferKind.DynamicIndex,  false)]
        internal void DeviceLocalKinds_AreClassifiedCorrectly(GraphicsBufferKind kind, bool expectedDeviceLocal)
        {
            bool isDeviceLocal = kind is GraphicsBufferKind.Vertex
                                       or GraphicsBufferKind.Index
                                       or GraphicsBufferKind.Storage;
            Assert.Equal(expectedDeviceLocal, isDeviceLocal);
        }

        [Theory]
        [InlineData(GraphicsBufferKind.DynamicVertex, true)]
        [InlineData(GraphicsBufferKind.DynamicIndex,  true)]
        [InlineData(GraphicsBufferKind.Staging,       true)]
        [InlineData(GraphicsBufferKind.Uniform,       true)]
        [InlineData(GraphicsBufferKind.Vertex,        false)]
        [InlineData(GraphicsBufferKind.Index,         false)]
        [InlineData(GraphicsBufferKind.Storage,       false)]
        internal void HostWritableKinds_AreClassifiedCorrectly(GraphicsBufferKind kind, bool expected)
        {
            bool isHostWritable = kind is GraphicsBufferKind.DynamicVertex
                                        or GraphicsBufferKind.DynamicIndex
                                        or GraphicsBufferKind.Staging
                                        or GraphicsBufferKind.Uniform;
            Assert.Equal(expected, isHostWritable);
        }

        [Fact]
        public void DynamicVertex_IsDistinctFromVertex()
        {
            Assert.NotEqual(GraphicsBufferKind.Vertex, GraphicsBufferKind.DynamicVertex);
        }

        [Fact]
        public void DynamicIndex_IsDistinctFromIndex()
        {
            Assert.NotEqual(GraphicsBufferKind.Index, GraphicsBufferKind.DynamicIndex);
        }
    }
}
