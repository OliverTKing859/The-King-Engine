using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Window.State
{
    /// <summary>Engine-owned reversible windowed baseline for future transitions.</summary>
    /// <remarks>
    ///     This intentionally contains only neutral logical geometry. Native styles,
    ///     monitor handles and platform snapshots belong to infrastructure adapters.
    /// </remarks>
    internal sealed record WindowBaseline(Vec2I<int> Size);
}
