using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Internal.Window.Config
{
    /// <summary>Minimal native creation data crossing into Window Infrastructure.</summary>
    internal sealed record WindowCreationData(
        string Title,
        Vec2I<int> Size,
        bool Resizable);
}
