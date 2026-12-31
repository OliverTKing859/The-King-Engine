using System.Reflection;

using Xunit;

using TKingEngine.Neutral.Graphics.Buffer;
using TKingEngine.Neutral.Graphics.Commands.Encoder;
using TKingEngine.Neutral.Graphics.Device;
using TKingEngine.Neutral.Graphics.Image;
using TKingEngine.Neutral.Graphics.Sampler;
using TKingEngine.Neutral.Graphics.Transfer;

namespace TKingEngine.Tests.Graphics.Resources
{
    /// <summary>
    ///     Contract tests for the <see cref="GraphicsImage"/> abstraction itself.
    ///     An image is bound to the device that created it, but the resource contract does not
    ///     expose that association; backends identify compatible resources by their backend type.
    ///     Stub implementations are used because no live graphics device is available in tests.
    /// </summary>
    public sealed class GraphicsImageContractTests
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // TEST DOUBLES
        // ════════════════════════════════════════════════════════════════════════════════
        private sealed class StubImage : GraphicsImage
        {

            public override GraphicsImageDescriptor Descriptor { get; }

            public bool IsDisposed { get; private set; }
            public StubImage(GraphicsImageDescriptor descriptor) => Descriptor = descriptor;

            public override void Dispose() => IsDisposed = true;
        }

        private sealed class StubDevice : GraphicsDevice
        {
            public override GraphicsAdapter      Adapter      => new() { Name = "Stub" };
            public override GraphicsCapabilities Capabilities => new();

            public override GraphicsBuffer CreateBuffer(GraphicsBufferDescriptor d)                        => throw new NotImplementedException();
            public override GraphicsBuffer CreateBuffer(GraphicsBufferDescriptor d, ReadOnlySpan<byte> data)=> throw new NotImplementedException();
            public override GraphicsImage  CreateImage(GraphicsImageDescriptor d)                          => new StubImage(d);
            public override GraphicsImage  CreateImage(GraphicsImageDescriptor d, ReadOnlySpan<byte> data)  => new StubImage(d);
            public override GraphicsImageView      CreateImageView(GraphicsImage image, GraphicsImageViewDescriptor d)  => throw new NotImplementedException();
            public override GraphicsSampler        CreateSampler(GraphicsSamplerDescriptor d)      => throw new NotImplementedException();
            public override GraphicsCommandEncoder CreateCommandEncoder()                          => throw new NotImplementedException();
            public override GraphicsTransferBatch  CreateTransferBatch()                           => throw new NotImplementedException();
            public override GraphicsTransferFence  CreateQueueFence()                              => throw new NotImplementedException();
            public override void WriteBuffer(GraphicsBuffer buffer, ReadOnlySpan<byte> data)
            {
            }
            public override void WaitIdle()
            {
            }
            public override void Dispose()
            {
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RESOURCE CONTRACT
        // ════════════════════════════════════════════════════════════════════════════════
        [Fact]
        public void GraphicsImage_DoesNotExposeADeviceProperty()
        {
            PropertyInfo? property = typeof(GraphicsImage).GetProperty(
                "Device", BindingFlags.Public | BindingFlags.Instance
                );

            Assert.Null(property);
        }

        [Fact]
        public void CreateImage_PreservesTheDescriptorContract()
        {
            using StubDevice device = new();
            GraphicsImageDescriptor descriptor = new(32, 16, GraphicsImageFormat.Rgba8Unorm, 1);

            GraphicsImage image = device.CreateImage(descriptor);

            Assert.NotNull(image);
            Assert.Equal(descriptor, image.Descriptor);
        }

        [Fact]
        public void CreateImageWithPayload_PreservesTheDescriptorContract()
        {
            using StubDevice device = new();
            GraphicsImageDescriptor descriptor = new(4, 4, GraphicsImageFormat.Rgba8Unorm, 1);
            byte[] payload = new byte[descriptor.GetMipLevel0ByteCount()];

            GraphicsImage image = device.CreateImage(descriptor, payload);

            Assert.Equal(descriptor, image.Descriptor);
        }

        [Fact]
        public void ImageRemainsDirectlyDisposableByItsOwner()
        {
            using StubDevice device = new();
            var image = (StubImage)device.CreateImage(
                new GraphicsImageDescriptor(
                    8,
                    8,
                    GraphicsImageFormat.Rgba8Unorm,
                    1
                    )
                );

            image.Dispose();
            image.Dispose();

            Assert.True(image.IsDisposed);
        }

        [Fact]
        public void ImageViewDescriptor_DoesNotCarryAnImageAssociation()
        {
            GraphicsImageViewDescriptor viewDescriptor = new();

            Assert.NotNull(viewDescriptor);
            Assert.Null(typeof(GraphicsImageViewDescriptor).GetProperty("Image"));
        }
    }
}
