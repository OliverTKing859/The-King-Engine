using TKingEngine.Neutral.Graphics.Device;

using Xunit;

namespace TKingEngine.Tests.Graphics.Device
{
    public sealed class GraphicsAdapterTests
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // NAME
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void Name_IsPreserved()
        {
            var adapter = new GraphicsAdapter { Name = "Test GPU" };

            Assert.Equal("Test GPU", adapter.Name);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DEFAULTS
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void Default_VendorId_IsUnknown()
        {
            var adapter = new GraphicsAdapter { Name = "GPU" };

            Assert.Equal(GraphicsVendorId.Unknown, adapter.VendorId);
        }

        [Fact]
        public void Default_IsSoftwareAdapter_IsFalse()
        {
            var adapter = new GraphicsAdapter { Name = "GPU" };

            Assert.False(adapter.IsSoftwareAdapter);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // EXPLICIT ASSIGNMENT
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void ExplicitVendorId_IsPreserved()
        {
            var adapter = new GraphicsAdapter
            {
                Name     = "NVIDIA GPU",
                VendorId = GraphicsVendorId.NVIDIA
            };

            Assert.Equal(GraphicsVendorId.NVIDIA, adapter.VendorId);
        }

        [Fact]
        public void UnrecognizedVendorId_IsPreserved()
        {
            var customId = new GraphicsVendorId(0xBEEF);

            var adapter = new GraphicsAdapter
            {
                Name     = "Mystery GPU",
                VendorId = customId
            };

            Assert.Equal(customId, adapter.VendorId);
        }

        [Fact]
        public void IsSoftwareAdapter_True_IsPreserved()
        {
            var adapter = new GraphicsAdapter
            {
                Name              = "SwiftShader",
                IsSoftwareAdapter = true
            };

            Assert.True(adapter.IsSoftwareAdapter);
        }

        [Fact]
        public void AllPropertiesSet_ArePreserved()
        {
            var adapter = new GraphicsAdapter
            {
                Name              = "AMD GPU",
                VendorId          = GraphicsVendorId.AMD,
                IsSoftwareAdapter = false
            };

            Assert.Equal("AMD GPU",              adapter.Name);
            Assert.Equal(GraphicsVendorId.AMD,   adapter.VendorId);
            Assert.False(adapter.IsSoftwareAdapter);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // VALUE EQUALITY
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void SameProperties_TwoInstances_AreEqual()
        {
            var a = new GraphicsAdapter { Name = "GPU", VendorId = GraphicsVendorId.Intel };
            var b = new GraphicsAdapter { Name = "GPU", VendorId = GraphicsVendorId.Intel };

            Assert.Equal(a, b);
        }

        [Fact]
        public void DifferentName_TwoInstances_AreNotEqual()
        {
            var a = new GraphicsAdapter { Name = "GPU A" };
            var b = new GraphicsAdapter { Name = "GPU B" };

            Assert.NotEqual(a, b);
        }

        [Fact]
        public void DifferentVendorId_TwoInstances_AreNotEqual()
        {
            var a = new GraphicsAdapter { Name = "GPU", VendorId = GraphicsVendorId.AMD    };
            var b = new GraphicsAdapter { Name = "GPU", VendorId = GraphicsVendorId.NVIDIA };

            Assert.NotEqual(a, b);
        }

        [Fact]
        public void DifferentIsSoftwareAdapter_TwoInstances_AreNotEqual()
        {
            var a = new GraphicsAdapter { Name = "GPU", IsSoftwareAdapter = false };
            var b = new GraphicsAdapter { Name = "GPU", IsSoftwareAdapter = true  };

            Assert.NotEqual(a, b);
        }
    }
}
