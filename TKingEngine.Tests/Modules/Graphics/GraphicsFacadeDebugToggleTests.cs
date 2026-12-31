using Xunit;

using TKingEngine.Modules.Graphics.Facade;

namespace TKingEngine.Tests.Modules.Graphics;

public sealed class GraphicsFacadeDebugToggleTests
{
    [Fact]
    public void VertexAndIndexToggles_AreIndependentAndCanBothBeEnabled()
    {
        var graphics = new GraphicsFacade();

        Assert.False(graphics.VerticesEnabled);
        Assert.False(graphics.IndicesEnabled);

        graphics.ToggleVertices();
        Assert.True(graphics.VerticesEnabled);
        Assert.False(graphics.IndicesEnabled);

        graphics.ToggleIndices();
        Assert.True(graphics.VerticesEnabled);
        Assert.True(graphics.IndicesEnabled);

        graphics.ToggleVertices();
        Assert.False(graphics.VerticesEnabled);
        Assert.True(graphics.IndicesEnabled);

        graphics.ToggleIndices();
        Assert.False(graphics.VerticesEnabled);
        Assert.False(graphics.IndicesEnabled);
    }

    [Fact]
    public void VertexAndIndexToggles_DoNotChangeTextureToggle()
    {
        var graphics = new GraphicsFacade { TexturesEnabled = false };

        graphics.ToggleVertices();
        graphics.ToggleIndices();

        Assert.False(graphics.TexturesEnabled);
        Assert.True(graphics.VerticesEnabled);
        Assert.True(graphics.IndicesEnabled);
    }
}
