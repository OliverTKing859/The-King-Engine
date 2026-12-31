using System.Numerics;

namespace TKingEngine.API.Module.Material
{
    /// <summary>
    /// Small, explicit material value used for common scalar and vector parameters.
    /// </summary>
    public readonly record struct MaterialParameter(Vector4 Value)
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // VALUE FACTORIES
        // ════════════════════════════════════════════════════════════════════════════════
        public static MaterialParameter Scalar(float value)
            => new(new Vector4(
                value,
                0,
                0,
                0
                )
            );

        public static MaterialParameter Vector(Vector4 value)
            => new(value);
    }
}
