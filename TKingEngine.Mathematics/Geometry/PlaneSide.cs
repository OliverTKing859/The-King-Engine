namespace TKingEngine.Mathematics.Geometry
{
    // ════════════════════════════════════════════════════════════════════════════════
    // PLANE SIDE
    // ════════════════════════════════════════════════════════════════════════════════
    /// <summary>🚩 Describes which orientation side of a spatial <see cref="Plane{T}"/> a given coordinate point lies on.</summary>
    public enum PlaneSide
    {
        /// <summary>🚩 The point lies on the same side as the plane's normal.</summary>
        Front,

        /// <summary>🚩 The point lies on the opposite side from the plane's normal.</summary>
        Back,

        /// <summary>🚩 The point lies on the plane, within a small tolerance.</summary>
        On
    }
}