using TKingEngine.Internal.Core.Overlay;

namespace TKingEngine.Infrastructure.ImGui;

internal sealed class ImGuiOverlayBackendFactory : IOverlayBackendFactory
{
    public IOverlayBackend Create() => new ImGuiOverlayBackend();
}
