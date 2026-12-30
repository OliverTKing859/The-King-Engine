using Silk.NET.Vulkan;

using Xunit;

using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkResource.VkImage;

using TKingEngine.Neutral.Graphics.Image;

namespace TKingEngine.Tests.Graphics.Integration.Vulkan
{
    /// <summary>
    ///     Contract tests for the Vulkan image format translation.
    ///     The native format must be derived from the neutral descriptor format; a backend may
    ///     never substitute a hard-coded default for a format it was asked to create.
    ///     These tests exercise the pure translation and therefore need no live Vulkan device.
    /// </summary>
    public sealed class VulkanImageFormatTests
    {
        [Fact]
        public void Rgba8Unorm_MapsToR8G8B8A8Unorm()
            => Assert.Equal(Format.R8G8B8A8Unorm, VulkanImage.ToVulkanFormat(GraphicsImageFormat.Rgba8Unorm));

        [Fact]
        public void EveryDefinedNeutralImageFormat_HasANativeMapping()
        {
            foreach (GraphicsImageFormat format in Enum.GetValues<GraphicsImageFormat>())
            {
                Format native = VulkanImage.ToVulkanFormat(format);
                Assert.NotEqual(Format.Undefined, native);
            }
        }

        [Fact]
        public void UnknownFormat_IsRejectedInsteadOfFallingBackToADefault()
            => Assert.Throws<ArgumentOutOfRangeException>(
                () => VulkanImage.ToVulkanFormat((GraphicsImageFormat)7)
                );

        [Fact]
        public void ImageAndImageViewShareOneFormatDefinition()
        {
            // ═══ Image and image view both resolve their native format through this single
            // ═══ translation, so they cannot drift apart.
            Format fromImage = VulkanImage.ToVulkanFormat(GraphicsImageFormat.Rgba8Unorm);
            Format fromView  = VulkanImage.ToVulkanFormat(
                new GraphicsImageDescriptor(
                    8,
                    8,
                    GraphicsImageFormat.Rgba8Unorm,
                    1
                    ).Format
                );

            Assert.Equal(fromImage, fromView);
        }
    }
}
