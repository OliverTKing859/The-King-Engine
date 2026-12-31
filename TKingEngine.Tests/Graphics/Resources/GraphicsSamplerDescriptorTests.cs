using Xunit;

using TKingEngine.API.Module.Texture;

using TKingEngine.Neutral.Graphics.Sampler;

namespace TKingEngine.Tests.Graphics.Resources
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
                () => new GraphicsSamplerDescriptor(TextureFilter.Linear, anisotropy)
                );
        }

        [Fact]
        public void UnknownFilter_IsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new GraphicsSamplerDescriptor((TextureFilter)999)
                );
        }

        [Fact]
        public void IndependentSamplerFiltersAndLod_ArePreserved()
        {
            TextureSamplerSettings settings = new(
                TextureFilter.Nearest,
                TextureFilter.Linear,
                TextureMipmapFilter.Linear,
                maxMipLevel: 3,
                anisotropy: 8,
                addressU: TextureAddressMode.ClampToEdge
                );
            GraphicsSamplerDescriptor descriptor = new(settings, 2, 4f);

            Assert.Equal(TextureFilter.Nearest, descriptor.Settings.MagnificationFilter);
            Assert.Equal(TextureFilter.Linear, descriptor.Settings.MinificationFilter);
            Assert.Equal(TextureMipmapFilter.Linear, descriptor.Settings.MipmapFilter);
            Assert.Equal(TextureAddressMode.ClampToEdge, descriptor.Settings.AddressU);
            Assert.Equal(2, descriptor.MaxMipLevel);
            Assert.Equal(4f, descriptor.MaxAnisotropy);
        }

        [Theory]
        [InlineData(-1f)]
        [InlineData(0.5f)]
        [InlineData(float.NaN)]
        [InlineData(float.PositiveInfinity)]
        public void InvalidAnisotropyFactor_IsRejected(float anisotropy)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TextureSamplerSettings(
                TextureFilter.Linear, TextureFilter.Linear, TextureMipmapFilter.Linear, anisotropy: anisotropy
                )
            );
        }

        [Fact]
        public void GenericSamplerAcceptsMipLevelsAndAnisotropyBeyondCyAProfiles()
        {
            TextureSamplerSettings settings = new(
                TextureFilter.Linear, TextureFilter.Linear, TextureMipmapFilter.Linear,
                maxMipLevel: 16, anisotropy: 3.5f
                );

            Assert.Equal(16, settings.MaxMipLevel);
            Assert.Equal(3.5f, settings.Anisotropy);
        }
    }
}
