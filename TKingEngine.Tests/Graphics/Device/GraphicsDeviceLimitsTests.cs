using TKingEngine.Neutral.Graphics.Device;

using Xunit;

namespace TKingEngine.Tests.Graphics.Device
{
    public sealed class GraphicsDeviceLimitsTests
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // DEFAULTS
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void Default_MaxTextureDimension2D_IsZero()
        {
            var limits = new GraphicsDeviceLimits();

            Assert.Equal(0u, limits.MaxTextureDimension2D);
        }

        [Fact]
        public void Default_MaxTextureDimension3D_IsZero()
        {
            var limits = new GraphicsDeviceLimits();

            Assert.Equal(0u, limits.MaxTextureDimension3D);
        }

        [Fact]
        public void Default_MaxUniformBufferRange_IsZero()
        {
            var limits = new GraphicsDeviceLimits();

            Assert.Equal(0u, limits.MaxUniformBufferRange);
        }

        [Fact]
        public void Default_MaxStorageBufferRange_IsZero()
        {
            var limits = new GraphicsDeviceLimits();

            Assert.Equal(0u, limits.MaxStorageBufferRange);
        }

        [Fact]
        public void Default_MaxColorSamples_IsZero()
        {
            var limits = new GraphicsDeviceLimits();

            Assert.Equal(0, limits.MaxColorSamples);
        }

        [Fact]
        public void Default_MaxSamplerAnisotropy_IsZero()
        {
            var limits = new GraphicsDeviceLimits();

            Assert.Equal(0f, limits.MaxSamplerAnisotropy);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // EXPLICIT ASSIGNMENT
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void MaxTextureDimension2D_ExplicitValue_IsPreserved()
        {
            var limits = new GraphicsDeviceLimits { MaxTextureDimension2D = 16384u };

            Assert.Equal(16384u, limits.MaxTextureDimension2D);
        }

        [Fact]
        public void MaxTextureDimension3D_ExplicitValue_IsPreserved()
        {
            var limits = new GraphicsDeviceLimits { MaxTextureDimension3D = 2048u };

            Assert.Equal(2048u, limits.MaxTextureDimension3D);
        }

        [Fact]
        public void MaxUniformBufferRange_ExplicitValue_IsPreserved()
        {
            var limits = new GraphicsDeviceLimits { MaxUniformBufferRange = 65536u };

            Assert.Equal(65536u, limits.MaxUniformBufferRange);
        }

        [Fact]
        public void MaxStorageBufferRange_ExplicitValue_IsPreserved()
        {
            var limits = new GraphicsDeviceLimits { MaxStorageBufferRange = 134217728u };

            Assert.Equal(134217728u, limits.MaxStorageBufferRange);
        }

        [Fact]
        public void MaxColorSamples_ExplicitValue_IsPreserved()
        {
            var limits = new GraphicsDeviceLimits { MaxColorSamples = 8 };

            Assert.Equal(8, limits.MaxColorSamples);
        }

        [Fact]
        public void AllProperties_ExplicitAssignment_ArePreserved()
        {
            var limits = new GraphicsDeviceLimits
            {
                MaxTextureDimension2D = 32768u,
                MaxTextureDimension3D = 4096u,
                MaxUniformBufferRange = 65536u,
                MaxStorageBufferRange = 134217728u,
                MaxColorSamples       = 4,
                MaxSamplerAnisotropy  = 16f
            };

            Assert.Equal(32768u,     limits.MaxTextureDimension2D);
            Assert.Equal(4096u,      limits.MaxTextureDimension3D);
            Assert.Equal(65536u,     limits.MaxUniformBufferRange);
            Assert.Equal(134217728u, limits.MaxStorageBufferRange);
            Assert.Equal(4,          limits.MaxColorSamples);
            Assert.Equal(16f,        limits.MaxSamplerAnisotropy);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // VALUE EQUALITY
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void SameProperties_TwoInstances_AreEqual()
        {
            var a = new GraphicsDeviceLimits { MaxTextureDimension2D = 16384u, MaxColorSamples = 4 };
            var b = new GraphicsDeviceLimits { MaxTextureDimension2D = 16384u, MaxColorSamples = 4 };

            Assert.Equal(a, b);
        }

        [Fact]
        public void DifferentMaxTextureDimension2D_TwoInstances_AreNotEqual()
        {
            var a = new GraphicsDeviceLimits { MaxTextureDimension2D = 8192u  };
            var b = new GraphicsDeviceLimits { MaxTextureDimension2D = 16384u };

            Assert.NotEqual(a, b);
        }

        [Fact]
        public void DifferentMaxColorSamples_TwoInstances_AreNotEqual()
        {
            var a = new GraphicsDeviceLimits { MaxColorSamples = 4 };
            var b = new GraphicsDeviceLimits { MaxColorSamples = 8 };

            Assert.NotEqual(a, b);
        }
    }
}
