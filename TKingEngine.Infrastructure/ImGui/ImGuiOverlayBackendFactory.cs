using TKingEngine.Internal.Core.Overlay;

namespace TKingEngine.Infrastructure.ImGui;

public sealed class ImGuiOverlayBackendFactory : IOverlayBackendFactory
{
    public IOverlayBackend Create() => new ImGuiOverlayBackend();
}
