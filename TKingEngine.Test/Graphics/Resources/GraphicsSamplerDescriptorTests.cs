using TKingEngine.API.Module.Texture;
using TKingEngine.Graphics.Resources;

using Xunit;

namespace TKingEngine.Test.Graphics.Resources
{
    public sealed class GraphicsSamplerDescriptorTests
    {
        [Fact]
        public void DefaultAnisotropy_IsDisabled()
        {
            GraphicsSamplerDescriptor descriptor = new(TextureFilter.Linear);

            Assert.Equal(1f, descriptor.MaxAnisotropy);
        }

        [Fact]
        public void RequestedAnisotropy_IsPreserved()
        {
            GraphicsSamplerDescriptor descriptor = new(TextureFilter.Linear, 8f);

            Assert.Equal(TextureFilter.Linear, descriptor.Filter);
            Assert.Equal(8f, descriptor.MaxAnisotropy);
        }

        [Theory]
        [InlineData(0f)]
        [InlineData(-1f)]
        [InlineData(float.NaN)]
        [InlineData(float.PositiveInfinity)]
        public void InvalidAnisotropy_IsRejected(float anisotropy)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new GraphicsSamplerDescriptor(TextureFilter.Linear, anisotropy));
        }

        [Fact]
        public void UnknownFilter_IsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new GraphicsSamplerDescriptor((TextureFilter)999));
        }
    }
}
