using Xunit;

using TKingEngine.Modules.Texture.Manager;

namespace TKingEngine.Tests.Graphics.Resources;

public sealed class TextureSamplerPreparationTests
{
    [Fact]
    public void TicketStartsPendingAndCompletesSuccessfully()
    {
        TextureSamplerPreparation ticket = new();

        Assert.False(ticket.IsCompleted);
        Assert.False(ticket.Succeeded);

        ticket.Complete();

        Assert.True(ticket.IsCompleted);
        Assert.True(ticket.Succeeded);
        Assert.Null(ticket.Error);
    }

    [Fact]
    public void FailedPreparationExposesFailureAndCannotReplaceTerminalState()
    {
        TextureSamplerPreparation ticket = new();
        ticket.Fail("device rejected sampler");

        Assert.True(ticket.IsCompleted);
        Assert.False(ticket.Succeeded);
        Assert.Equal("device rejected sampler", ticket.Error);

        ticket.Complete();
        Assert.False(ticket.Succeeded);
        Assert.Equal("device rejected sampler", ticket.Error);
    }
}
