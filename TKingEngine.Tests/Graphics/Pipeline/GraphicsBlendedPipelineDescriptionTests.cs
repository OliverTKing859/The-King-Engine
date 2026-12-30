using Xunit;

using TKingEngine.Neutral.Graphics.Pipeline;

namespace TKingEngine.Tests.Graphics.Pipeline
{
    public sealed class GraphicsBlendedPipelineDescriptionTests
    {
        [Fact]
        public void Constructor_ValidPath_SetsShaderPath()
        {
            var desc = new GraphicsBlendedPipelineDescription("shaders/overlay/overlay.vert");

            Assert.Equal("shaders/overlay/overlay.vert", desc.ShaderPath);
        }

        [Fact]
        public void Constructor_NullPath_Throws()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new GraphicsBlendedPipelineDescription(null!)
            );
        }

        [Fact]
        public void Constructor_EmptyPath_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                new GraphicsBlendedPipelineDescription(string.Empty)
            );
        }

        [Fact]
        public void IsSubtypeOf_GraphicsPipelineDescription()
        {
            var desc = new GraphicsBlendedPipelineDescription("shaders/imgui/imgui.vert");

            Assert.IsAssignableFrom<GraphicsPipelineDescription>(desc);
        }

        [Fact]
        public void IsDistinctTypeFrom_GraphicsShaderPipelineDescription()
        {
            GraphicsPipelineDescription blended = new GraphicsBlendedPipelineDescription("shaders/imgui/imgui.vert");
            GraphicsPipelineDescription shader  = new GraphicsShaderPipelineDescription("shaders/imgui/imgui.vert");

            Assert.IsNotType<GraphicsShaderPipelineDescription>(blended);
            Assert.IsNotType<GraphicsBlendedPipelineDescription>(shader);
        }

        [Fact]
        public void SameShaderPath_TwoInstances_AreValueEqual()
        {
            var a = new GraphicsBlendedPipelineDescription("shaders/imgui/imgui.vert");
            var b = new GraphicsBlendedPipelineDescription("shaders/imgui/imgui.vert");

            Assert.Equal(a, b);
        }

        [Fact]
        public void DifferentShaderPath_TwoInstances_AreNotEqual()
        {
            var a = new GraphicsBlendedPipelineDescription("shaders/imgui/imgui.vert");
            var b = new GraphicsBlendedPipelineDescription("shaders/other/other.vert");

            Assert.NotEqual(a, b);
        }
    }
}
