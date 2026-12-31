using Xunit;

using TKingEngine.Neutral.Graphics.Image;

namespace TKingEngine.Tests.Graphics.Resources
{
    /// <summary>
    ///     Contract tests for <see cref="GraphicsImageDescriptor"/>: the neutral image contract
    ///     must reject invalid configurations at construction time instead of letting a backend
    ///     substitute defaults.
    /// </summary>
    public sealed class GraphicsImageDescriptorTests
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // VALID CONFIGURATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        [Fact]
        public void ValidDescriptor_PreservesAllDescribedValues()
        {
            GraphicsImageDescriptor descriptor = new(64, 32, GraphicsImageFormat.Rgba8Unorm, 1);

            Assert.Equal(64u, descriptor.Width);
            Assert.Equal(32u, descriptor.Height);
            Assert.Equal(GraphicsImageFormat.Rgba8Unorm, descriptor.Format);
            Assert.Equal(1u, descriptor.MipLevels);
            Assert.True(descriptor.IsValid);
        }

        [Fact]
        public void Descriptor_KeepsRecordValueEquality()
        {
            GraphicsImageDescriptor left  = new(16, 16, GraphicsImageFormat.Rgba8Unorm, 1);
            GraphicsImageDescriptor right = new(16, 16, GraphicsImageFormat.Rgba8Unorm, 1);

            Assert.Equal(left, right);
        }

        [Fact]
        public void MultipleMipLevels_AreAcceptedByTheCurrentContract()
        {
            GraphicsImageDescriptor descriptor = new(16, 16, GraphicsImageFormat.Rgba8Unorm, 5);

            Assert.Equal(5u, descriptor.MipLevels);
            Assert.True(descriptor.IsValid);
        }

        [Theory]
        [InlineData(1u, 1u, 1u)]
        [InlineData(16u, 16u, 5u)]
        [InlineData(64u, 32u, 7u)]
        [InlineData(17u, 9u, 5u)]
        public void MaximumMipLevels_AreDerivedFromLargestDimension(
            uint width,
            uint height,
            uint expected
            )
            => Assert.Equal(expected, GraphicsImageDescriptor.GetMaximumMipLevels(width, height));

        [Fact]
        public void MipLevelsBeyondDimensionLimit_AreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new GraphicsImageDescriptor(
                    16,
                    16,
                    GraphicsImageFormat.Rgba8Unorm,
                    6
                    )
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INVALID CONFIGURATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        [Fact]
        public void ZeroWidth_IsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new GraphicsImageDescriptor(
                    0,
                    16,
                    GraphicsImageFormat.Rgba8Unorm,
                    1
                    )
                );
        }

        [Fact]
        public void ZeroHeight_IsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new GraphicsImageDescriptor(
                    16,
                    0,
                    GraphicsImageFormat.Rgba8Unorm,
                    1
                    )
                );
        }

        [Fact]
        public void ZeroMipLevels_IsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new GraphicsImageDescriptor(
                    16,
                    16,
                    GraphicsImageFormat.Rgba8Unorm,
                    0
                    )
                );
        }

        [Fact]
        public void UnknownFormatCast_IsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new GraphicsImageDescriptor(
                    16,
                    16,
                    (GraphicsImageFormat)999,
                    1
                    )
                );
        }

        [Fact]
        public void NegativeFormatCast_IsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new GraphicsImageDescriptor(
                    16,
                    16,
                    (GraphicsImageFormat)(-1),
                    1
                    )
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PIXEL DATA SIZE CONTRACT
        // ════════════════════════════════════════════════════════════════════════════════
        [Fact]
        public void Rgba8Unorm_DescribesFourBytesPerTexel()
        {
            GraphicsImageDescriptor descriptor = new(16, 16, GraphicsImageFormat.Rgba8Unorm, 1);

            Assert.Equal(4u, descriptor.BytesPerPixel);
        }

        [Fact]
        public void MipLevel0ByteCount_MatchesDimensionsAndFormat()
        {
            GraphicsImageDescriptor descriptor = new(64, 32, GraphicsImageFormat.Rgba8Unorm, 1);

            Assert.Equal(64L * 32 * 4, descriptor.GetMipLevel0ByteCount());
        }

        [Fact]
        public void MipLevel0ByteCount_ExcludesAdditionalMipLevels()
        {
            GraphicsImageDescriptor singleMip = new(64, 32, GraphicsImageFormat.Rgba8Unorm, 1);
            GraphicsImageDescriptor mipChain  = new(64, 32, GraphicsImageFormat.Rgba8Unorm, 7);

            // ═══ The current upload path fills mip level 0 only, so the required payload
            // ═══ is independent of the allocated mip-chain depth.
            Assert.Equal(singleMip.GetMipLevel0ByteCount(), mipChain.GetMipLevel0ByteCount());
        }

        [Fact]
        public void MipChainByteCount_SumsEachClampedLevel()
        {
            GraphicsImageDescriptor descriptor = new(16, 8, GraphicsImageFormat.Rgba8Unorm, 5);

            Assert.Equal(16 * 8 * 4 + 8 * 4 * 4 + 4 * 2 * 4 + 2 * 1 * 4 + 1 * 1 * 4,
                descriptor.GetTotalMipChainByteCount()
            );
            Assert.Equal(4, descriptor.GetMipLevelByteCount(4));
        }
    }
}
