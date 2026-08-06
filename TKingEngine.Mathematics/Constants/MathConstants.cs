using System.Numerics;

namespace TKingEngine.Mathematics.Constants
{    
    /// <summary>
    ///     📐 Provides engine-wide floating-point tolerance constants used by
    ///     geometric algorithms, intersection tests, and vector normalization.
    /// </summary>
    /// <typeparam name="T">🔢 Floating-point type (<see cref="float"/>, <see cref="double"/>, <see cref="Half"/>).</typeparam>
    public static class MathConstants<T>
        where T : IFloatingPointIeee754<T>
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // DEFAULT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔢 Default tolerance used for floating-point equality comparisons.
        /// </summary>
        public static readonly T Epsilon
            = T.CreateChecked(1e-6);
        
        // ════════════════════════════════════════════════════════════════════════════════
        // GEOMETRY
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📐 Small tolerance used for general geometric comparisons.
        /// </summary>
        public static readonly T GeometryEpsilon
            = T.CreateChecked(1e-5);

        // ════════════════════════════════════════════════════════════════════════════════
        // INTERSECTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎯 Small tolerance used for ray, plane, and collision intersection tests.
        /// </summary>
        public static readonly T IntersectionEpsilon
            = T.CreateChecked(1e-6);

        // ════════════════════════════════════════════════════════════════════════════════
        // NORMALIZATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧭 Small tolerance preventing normalization of nearly zero-length vectors.
        /// </summary>
        public static readonly T NormalizationEpsilon
            = T.CreateChecked(1e-8);

        /// <summary>
        ///     🧭 Small tolerance preventing normalization of nearly zero-Squared vectors.
        /// </summary>
        public static readonly T NormalizationEpsilonSquared
            = NormalizationEpsilon * NormalizationEpsilon;
    }
}
