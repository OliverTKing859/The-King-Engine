using TKingEngine.Neutral.Graphics.Device;

using Xunit;

namespace TKingEngine.Tests.Graphics.Device
{
    public sealed class GraphicsFeatureSupportTests
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // DEFAULTS
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void Default_GeometryShaders_IsFalse()
        {
            var features = new GraphicsFeatureSupport();

            Assert.False(features.GeometryShaders);
        }

        [Fact]
        public void Default_TessellationShader_IsFalse()
        {
            var features = new GraphicsFeatureSupport();

            Assert.False(features.TessellationShader);
        }

        [Fact]
        public void Default_MultiDrawIndirect_IsFalse()
        {
            var features = new GraphicsFeatureSupport();

            Assert.False(features.MultiDrawIndirect);
        }

        [Fact]
        public void Default_SamplerAnisotropy_IsFalse()
        {
            var features = new GraphicsFeatureSupport();

            Assert.False(features.SamplerAnisotropy);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // EXPLICIT ASSIGNMENT
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void GeometryShaders_True_IsPreserved()
        {
            var features = new GraphicsFeatureSupport { GeometryShaders = true };

            Assert.True(features.GeometryShaders);
        }

        [Fact]
        public void TessellationShader_True_IsPreserved()
        {
            var features = new GraphicsFeatureSupport { TessellationShader = true };

            Assert.True(features.TessellationShader);
        }

        [Fact]
        public void MultiDrawIndirect_True_IsPreserved()
        {
            var features = new GraphicsFeatureSupport { MultiDrawIndirect = true };

            Assert.True(features.MultiDrawIndirect);
        }

        [Fact]
        public void SamplerAnisotropy_True_IsPreserved()
        {
            var features = new GraphicsFeatureSupport { SamplerAnisotropy = true };

            Assert.True(features.SamplerAnisotropy);
        }

        [Fact]
        public void AllProperties_AllTrue_ArePreserved()
        {
            var features = new GraphicsFeatureSupport
            {
                GeometryShaders    = true,
                TessellationShader = true,
                MultiDrawIndirect  = true,
                SamplerAnisotropy  = true
            };

            Assert.True(features.GeometryShaders);
            Assert.True(features.TessellationShader);
            Assert.True(features.MultiDrawIndirect);
            Assert.True(features.SamplerAnisotropy);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // VALUE EQUALITY
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void SameProperties_TwoInstances_AreEqual()
        {
            var a = new GraphicsFeatureSupport { GeometryShaders = true, SamplerAnisotropy = false };
            var b = new GraphicsFeatureSupport { GeometryShaders = true, SamplerAnisotropy = false };

            Assert.Equal(a, b);
        }

        [Fact]
        public void DifferentGeometryShaders_TwoInstances_AreNotEqual()
        {
            var a = new GraphicsFeatureSupport { GeometryShaders = true  };
            var b = new GraphicsFeatureSupport { GeometryShaders = false };

            Assert.NotEqual(a, b);
        }

        [Fact]
        public void DifferentSamplerAnisotropy_TwoInstances_AreNotEqual()
        {
            var a = new GraphicsFeatureSupport { SamplerAnisotropy = true  };
            var b = new GraphicsFeatureSupport { SamplerAnisotropy = false };

            Assert.NotEqual(a, b);
        }
    }
}
