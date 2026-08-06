namespace TKingEngine.Mathematics.Geometry.Frustum
{    
    /// <summary>🚩 Identifies one of the six planes defining a <see cref="Frustum{T}"/> bounding volume.</summary>
    public enum FrustumPlane
    {
        /// <summary>⬅️ Left Component</summary>
        Left,
        /// <summary>➡️ Right Component</summary>
        Right,
        /// <summary>⬇️ Bottom Component</summary>
        Bottom,
        /// <summary>⬆️ Top Component</summary>
        Top,
        /// <summary>↙️ Near Component</summary>
        Near,
        /// <summary>↗️ Far Component</summary>
        Far
    }
}
