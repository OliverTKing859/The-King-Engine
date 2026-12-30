using Xunit;

using TKingEngine.Neutral.Graphics.Device;

namespace TKingEngine.Tests.Graphics.Device
{
    public sealed class GraphicsVendorIdTests
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // KNOWN VENDOR CONSTANTS – DISPLAY NAMES
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void AMD_DisplayName_IsAMD()
        {
            Assert.Equal("AMD", GraphicsVendorId.AMD.DisplayName);
        }

        [Fact]
        public void NVIDIA_DisplayName_IsNVIDIA()
        {
            Assert.Equal("NVIDIA", GraphicsVendorId.NVIDIA.DisplayName);
        }

        [Fact]
        public void Intel_DisplayName_IsIntel()
        {
            Assert.Equal("Intel", GraphicsVendorId.Intel.DisplayName);
        }

        [Fact]
        public void Microsoft_DisplayName_IsMicrosoft()
        {
            Assert.Equal("Microsoft", GraphicsVendorId.Microsoft.DisplayName);
        }

        [Fact]
        public void Qualcomm_DisplayName_IsQualcomm()
        {
            Assert.Equal("Qualcomm", GraphicsVendorId.Qualcomm.DisplayName);
        }

        [Fact]
        public void Apple_DisplayName_IsApple()
        {
            Assert.Equal("Apple", GraphicsVendorId.Apple.DisplayName);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // KNOWN VENDOR CONSTANTS – VALUES
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void AMD_Value_Is0x1002()
        {
            Assert.Equal(0x1002u, GraphicsVendorId.AMD.Value);
        }

        [Fact]
        public void NVIDIA_Value_Is0x10DE()
        {
            Assert.Equal(0x10DEu, GraphicsVendorId.NVIDIA.Value);
        }

        [Fact]
        public void Intel_Value_Is0x8086()
        {
            Assert.Equal(0x8086u, GraphicsVendorId.Intel.Value);
        }

        [Fact]
        public void Microsoft_Value_Is0x1414()
        {
            Assert.Equal(0x1414u, GraphicsVendorId.Microsoft.Value);
        }

        [Fact]
        public void Qualcomm_Value_Is0x5143()
        {
            Assert.Equal(0x5143u, GraphicsVendorId.Qualcomm.Value);
        }

        [Fact]
        public void Apple_Value_Is0x106B()
        {
            Assert.Equal(0x106Bu, GraphicsVendorId.Apple.Value);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // UNKNOWN CONSTANT
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void Unknown_Value_IsZero()
        {
            Assert.Equal(0x0000u, GraphicsVendorId.Unknown.Value);
        }

        [Fact]
        public void Unknown_DisplayName_IsDefinedString()
        {
            var name = GraphicsVendorId.Unknown.DisplayName;

            Assert.NotNull(name);
            Assert.NotEmpty(name);
        }

        [Fact]
        public void Unknown_IsKnown_ReturnsFalse()
        {
            Assert.False(GraphicsVendorId.Unknown.IsKnown);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ISKNOWN VENDOR RECOGNITION
        // ════════════════════════════════════════════════════════════════════════════════

        [Theory]
        [InlineData(0x1002u)] // AMD
        [InlineData(0x10DEu)] // NVIDIA
        [InlineData(0x8086u)] // Intel
        [InlineData(0x1414u)] // Microsoft
        [InlineData(0x5143u)] // Qualcomm
        [InlineData(0x106Bu)] // Apple
        public void IsKnown_RecognizedId_ReturnsTrue(uint id)
        {
            Assert.True(new GraphicsVendorId(id).IsKnown);
        }

        [Theory]
        [InlineData(0x0000u)] // Unknown sentinel
        [InlineData(0xABCDu)] // Arbitrary unrecognized value
        [InlineData(0xFFFFu)] // Edge of 16-bit range
        public void IsKnown_UnrecognizedId_ReturnsFalse(uint id)
        {
            Assert.False(new GraphicsVendorId(id).IsKnown);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // UNRECOGNIZED IDENTIFIER – HEXADECIMAL FALLBACK
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void UnrecognizedId_DisplayName_ContainsHexRepresentation()
        {
            var id = new GraphicsVendorId(0xABCD);

            Assert.Contains(
                "ABCD",
                id.DisplayName,
                StringComparison.OrdinalIgnoreCase
                );
        }

        [Fact]
        public void UnrecognizedId_DisplayName_StartsWithHexPrefix()
        {
            var id = new GraphicsVendorId(0x1234);

            Assert.StartsWith(
                "0x",
                id.DisplayName,
                StringComparison.OrdinalIgnoreCase
                );
        }

        [Fact]
        public void UnrecognizedId_PreservesOriginalValue()
        {
            const uint raw = 0xDEAD;
            var id = new GraphicsVendorId(raw);

            Assert.Equal(raw, id.Value);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // EQUALITY
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void SameValue_TwoInstances_AreEqual()
        {
            var a = new GraphicsVendorId(0x1002);
            var b = new GraphicsVendorId(0x1002);

            Assert.Equal(a, b);
        }

        [Fact]
        public void DifferentValues_TwoInstances_AreNotEqual()
        {
            var a = new GraphicsVendorId(0x1002);
            var b = new GraphicsVendorId(0x10DE);

            Assert.NotEqual(a, b);
        }

        [Fact]
        public void EqualityOperator_SameValue_ReturnsTrue()
        {
            var a = new GraphicsVendorId(0x8086);
            var b = new GraphicsVendorId(0x8086);

            Assert.True(a == b);
        }

        [Fact]
        public void InequalityOperator_DifferentValues_ReturnsTrue()
        {
            var a = new GraphicsVendorId(0x8086);
            var b = new GraphicsVendorId(0x1002);

            Assert.True(a != b);
        }

        [Fact]
        public void AMD_Constant_EqualsManuallyConstructedEquivalent()
        {
            Assert.Equal(GraphicsVendorId.AMD, new GraphicsVendorId(0x1002));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HASH CODE
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void EqualInstances_HaveSameHashCode()
        {
            var a = new GraphicsVendorId(0x10DE);
            var b = new GraphicsVendorId(0x10DE);

            Assert.Equal(a.GetHashCode(), b.GetHashCode());
        }

        [Fact]
        public void InequalInstances_HashCodesAreTypicallyDifferent()
        {
            // ═══ This is a probabilistic check on a controlled pair of distinct values.
            var a = new GraphicsVendorId(0x1002);
            var b = new GraphicsVendorId(0x10DE);

            Assert.NotEqual(a.GetHashCode(), b.GetHashCode());
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TOSTRING
        // ════════════════════════════════════════════════════════════════════════════════

        [Fact]
        public void ToString_ReturnsDisplayName()
        {
            Assert.Equal(GraphicsVendorId.Intel.DisplayName, GraphicsVendorId.Intel.ToString());
        }
    }
}
