using TKingEngine.Neutral.Graphics.Device;

using Xunit;

namespace TKingEngine.Tests.Graphics.Device
{
    public sealed class GraphicsCapabilitiesTests
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // DEFAULTS
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void Default_Limits_IsNotNull()
        {
            var capabilities = new GraphicsCapabilities();

            Assert.NotNull(capabilities.Limits);
        }

        [Fact]
        public void Default_Features_IsNotNull()
        {
            var capabilities = new GraphicsCapabilities();

            Assert.NotNull(capabilities.Features);
        }

        [Fact]
        public void Default_Limits_HasZeroMaxTextureDimension2D()
        {
            var capabilities = new GraphicsCapabilities();

            Assert.Equal(0u, capabilities.Limits.MaxTextureDimension2D);
        }

        [Fact]
        public void Default_Features_HasFalseGeometryShaders()
        {
            var capabilities = new GraphicsCapabilities();

            Assert.False(capabilities.Features.GeometryShaders);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // EXPLICIT ASSIGNMENT
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void Limits_ExplicitAssignment_IsPreserved()
        {
            var limits = new GraphicsDeviceLimits { MaxTextureDimension2D = 16384u, MaxColorSamples = 8 };

            var capabilities = new GraphicsCapabilities { Limits = limits };

            Assert.Equal(limits, capabilities.Limits);
        }

        [Fact]
        public void Features_ExplicitAssignment_IsPreserved()
        {
            var features = new GraphicsFeatureSupport { SamplerAnisotropy = true };

            var capabilities = new GraphicsCapabilities { Features = features };

            Assert.Equal(features, capabilities.Features);
        }

        [Fact]
        public void BothSubRecords_ExplicitAssignment_ArePreserved()
        {
            var limits   = new GraphicsDeviceLimits   { MaxTextureDimension2D = 32768u, MaxColorSamples = 4 };
            var features = new GraphicsFeatureSupport { TessellationShader = true };

            var capabilities = new GraphicsCapabilities { Limits = limits, Features = features };

            Assert.Equal(limits,   capabilities.Limits);
            Assert.Equal(features, capabilities.Features);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // VALUE EQUALITY
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void SameLimitsAndFeatures_TwoInstances_AreEqual()
        {
            var limits   = new GraphicsDeviceLimits   { MaxTextureDimension2D = 16384u };
            var features = new GraphicsFeatureSupport { SamplerAnisotropy = true };

            var a = new GraphicsCapabilities { Limits = limits, Features = features };
            var b = new GraphicsCapabilities { Limits = limits, Features = features };

            Assert.Equal(a, b);
        }

        [Fact]
        public void DifferentLimits_TwoInstances_AreNotEqual()
        {
            var a = new GraphicsCapabilities
            {
                Limits = new GraphicsDeviceLimits { MaxTextureDimension2D = 8192u }
            };
            var b = new GraphicsCapabilities
            {
                Limits = new GraphicsDeviceLimits { MaxTextureDimension2D = 16384u }
            };

            Assert.NotEqual(a, b);
        }

        [Fact]
        public void DifferentFeatures_TwoInstances_AreNotEqual()
        {
            var a = new GraphicsCapabilities
            {
                Features = new GraphicsFeatureSupport { GeometryShaders = true }
            };
            var b = new GraphicsCapabilities
            {
                Features = new GraphicsFeatureSupport { GeometryShaders = false }
            };

            Assert.NotEqual(a, b);
        }
    }
}
