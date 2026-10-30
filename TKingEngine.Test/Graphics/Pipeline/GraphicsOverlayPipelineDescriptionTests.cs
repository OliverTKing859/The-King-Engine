using TKingEngine.Graphics.Pipeline;
using Xunit;

namespace TKingEngine.Test.Graphics.Pipeline
{
    public sealed class GraphicsOverlayPipelineDescriptionTests
    {
        [Fact]
        public void Constructor_ValidPath_SetsShaderPath()
        {
            var desc = new GraphicsOverlayPipelineDescription("shaders/overlay/overlay.vert");

            Assert.Equal("shaders/overlay/overlay.vert", desc.ShaderPath);
        }

        [Fact]
        public void Constructor_NullPath_Throws()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new GraphicsOverlayPipelineDescription(null!));
        }

        [Fact]
        public void Constructor_EmptyPath_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                new GraphicsOverlayPipelineDescription(string.Empty));
        }

        [Fact]
        public void IsSubtypeOf_GraphicsPipelineDescription()
        {
            var desc = new GraphicsOverlayPipelineDescription("shaders/imgui/imgui.vert");

            Assert.IsAssignableFrom<GraphicsPipelineDescription>(desc);
        }

        [Fact]
        public void IsDistinctTypeFrom_GraphicsShaderPipelineDescription()
        {
            GraphicsPipelineDescription overlay = new GraphicsOverlayPipelineDescription("shaders/imgui/imgui.vert");
            GraphicsPipelineDescription shader  = new GraphicsShaderPipelineDescription("shaders/imgui/imgui.vert");

            // The type system differentiates them; a switch/pattern match on
            // GraphicsOverlayPipelineDescription will not match GraphicsShaderPipelineDescription.
            Assert.IsNotType<GraphicsShaderPipelineDescription>(overlay);
            Assert.IsNotType<GraphicsOverlayPipelineDescription>(shader);
        }

        [Fact]
        public void SameShaderPath_TwoInstances_AreValueEqual()
        {
            var a = new GraphicsOverlayPipelineDescription("shaders/imgui/imgui.vert");
            var b = new GraphicsOverlayPipelineDescription("shaders/imgui/imgui.vert");

            Assert.Equal(a, b);
        }

        [Fact]
        public void DifferentShaderPath_TwoInstances_AreNotEqual()
        {
            var a = new GraphicsOverlayPipelineDescription("shaders/imgui/imgui.vert");
            var b = new GraphicsOverlayPipelineDescription("shaders/other/other.vert");

            Assert.NotEqual(a, b);
        }
    }
}
