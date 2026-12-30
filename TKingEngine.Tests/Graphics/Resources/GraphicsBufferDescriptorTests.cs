using Xunit;

using TKingEngine.Neutral.Graphics.Buffer;

namespace TKingEngine.Tests.Graphics.Resources
{
    public sealed class GraphicsBufferDescriptorTests
    {
        [Fact]
        public void Usage_IsCombinable()
        {
            GraphicsBufferDescriptor descriptor = new(
                128,
                GraphicsBufferUsage.Storage | GraphicsBufferUsage.Indirect
                );

            Assert.Equal(GraphicsBufferUsage.Storage | GraphicsBufferUsage.Indirect, descriptor.Usage);
        }

        [Fact]
        public void CpuAccess_ExposesReadAndWriteCapabilities()
        {
            GraphicsBufferDescriptor descriptor = new(
                128,
                GraphicsBufferUsage.Storage,
                GraphicsBufferCpuAccess.ReadWrite
                );

            Assert.True(descriptor.AllowsCpuRead);
            Assert.True(descriptor.AllowsCpuWrite);
        }

        [Fact]
        public void Defaults_AreBackendNeutralPreferences()
        {
            GraphicsBufferDescriptor descriptor = new(128, GraphicsBufferUsage.Vertex);

            Assert.Equal(GraphicsBufferCpuAccess.None, descriptor.CPUAccess);
            Assert.Equal(GraphicsBufferUpdateMode.Static, descriptor.UpdateMode);
            Assert.Equal(GraphicsBufferMemoryPreference.Auto, descriptor.MemoryPreference);
        }

        [Fact]
        public void ZeroSize_IsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new GraphicsBufferDescriptor(0, GraphicsBufferUsage.Vertex)
                );
        }

        [Fact]
        public void EmptyUsage_IsRejected()
        {
            Assert.Throws<ArgumentException>(
                () => new GraphicsBufferDescriptor(128, GraphicsBufferUsage.None)
                );
        }

        [Fact]
        public void UnknownUsageBits_AreRejected()
        {
            Assert.Throws<ArgumentException>(
                () => new GraphicsBufferDescriptor(128, (GraphicsBufferUsage)(1 << 20))
                );
        }
    }
}
