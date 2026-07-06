// using TKingEngine.Abstractions.Core.Mathematics;

// using S = Silk.NET.Maths;

namespace TKingEngine.Infrastructure.Old
{/*
    /// <summary>
    ///     Provides extension methods to map between the engine's abstraction math types
    ///     and Silk.NET native math structures.
    /// </summary>
    /// <remarks>
    ///     This class belongs to the <see cref="Infrastructure"/> layer and acts as a pure adapter
    ///     between <see cref="TKingEngine.Abstractions.Core.Engine.Math"/> and Silk.NET types.
    /// </remarks>
    internal static class SilkMappingExtensions
    {
        // ════════════════════════════════════════════════════════════
        // VECTOR2D
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Converts a <see cref="Vec2D&lt;int&gt;"/> to a <see cref="Silk.NET.Maths.Vector2D&lt;int&gt;"/>.
        /// </summary>
        /// <param name="v">The <see cref="Vec2D&lt;int&gt;"/> to convert.</param>
        /// <returns>The converted <see cref="Silk.NET.Maths.Vector2D&lt;int&gt;"/>.</returns>
        public static S.Vector2D<int> ToSilk(this Vec2D<int> v)
            => new S.Vector2D<int>(v.X, v.Y);

        /// <summary>
        ///     Converts a <see cref="Vec2D&lt;float&gt;"/> to a <see cref="Silk.NET.Maths.Vector2D&lt;float&gt;"/>.
        /// </summary>
        /// <param name="v">The <see cref="Vec2D&lt;float&gt;"/> to convert.</param>
        /// <returns>The converted <see cref="Silk.NET.Maths.Vector2D&lt;float&gt;"/>.</returns>
        public static S.Vector2D<float> ToSilk(this Vec2D<float> v)
            => new S.Vector2D<float>(v.X, v.Y);

        /// <summary>
        ///     Converts a <see cref="Silk.NET.Maths.Vector2D&lt;int&gt;"/> to a <see cref="Vec2D&lt;int&gt;"/>.
        /// </summary>
        /// <param name="v">The <see cref="Silk.NET.Maths.Vector2D&lt;int&gt;"/> to convert.</param>
        /// <returns>The converted <see cref="Vec2D&lt;int&gt;"/>.</returns>
        public static Vec2D<int> ToAbstraction(this S.Vector2D<int> v)
            => new Vec2D<int>(v.X, v.Y);

        /// <summary>
        ///     Converts a <see cref="Silk.NET.Maths.Vector2D&lt;float&gt;"/> to a <see cref="Vec2D&lt;float&gt;"/>.
        /// </summary>
        /// <param name="v">The <see cref="Silk.NET.Maths.Vector2D&lt;float&gt;"/> to convert.</param>
        /// <returns>The converted <see cref="Vec2D&lt;float&gt;"/>.</returns>
        public static Vec2D<float> ToAbstraction(this S.Vector2D<float> v)
            => new Vec2D<float>(v.X, v.Y);

        // ════════════════════════════════════════════════════════════
        // VECTOR3D
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Converts a <see cref="Vec3D&lt;int&gt;"/> to a <see cref="Silk.NET.Maths.Vector3D&lt;int&gt;"/>.
        /// </summary>
        /// <param name="v">The <see cref="Vec3D&lt;int&gt;"/> to convert.</param>
        /// <returns>The converted <see cref="Silk.NET.Maths.Vector3D&lt;int&gt;"/>.</returns>
        public static S.Vector3D<int> ToSilk(this Vec3D<int> v)
            => new S.Vector3D<int>(v.X, v.Y, v.Z);

        /// <summary>
        ///     Converts a <see cref="Vec3D&lt;float&gt;"/> to a <see cref="Silk.NET.Maths.Vector3D&lt;float&gt;"/>.
        /// </summary>
        /// <param name="v">The <see cref="Vec3D&lt;float&gt;"/> to convert.</param>
        /// <returns>The converted <see cref="Silk.NET.Maths.Vector3D&lt;float&gt;"/>.</returns>
        public static S.Vector3D<float> ToSilk(this Vec3D<float> v)
            => new S.Vector3D<float>(v.X, v.Y, v.Z);

        /// <summary>
        ///     Converts a <see cref="Silk.NET.Maths.Vector3D&lt;int&gt;"/> to a <see cref="Vec3D&lt;int&gt;"/>.
        /// </summary>
        /// <param name="v">The <see cref="Silk.NET.Maths.Vector3D&lt;int&gt;"/> to convert.</param>
        /// <returns>The converted <see cref="Vec3D&lt;int&gt;"/>.</returns>
        public static Vec3D<int> ToAbstraction(this S.Vector3D<int> v)
            => new Vec3D<int>(v.X, v.Y, v.Z);

        /// <summary>
        ///     Converts a <see cref="Silk.NET.Maths.Vector3D&lt;float&gt;"/> to a <see cref="Vec3D&lt;float&gt;"/>.
        /// </summary>
        /// <param name="v">The <see cref="Silk.NET.Maths.Vector3D&lt;float&gt;"/> to convert.</param>
        /// <returns>The converted <see cref="Vec3D&lt;float&gt;"/>.</returns>
        public static Vec3D<float> ToAbstraction(this S.Vector3D<float> v)
            => new Vec3D<float>(v.X, v.Y, v.Z);

        // ════════════════════════════════════════════════════════════
        // VECTOR4D
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Converts a <see cref="Vec4D&lt;int&gt;"/> to a <see cref="Silk.NET.Maths.Vector4D&lt;int&gt;"/>.
        /// </summary>
        /// <param name="v">The <see cref="Vec4D&lt;int&gt;"/> to convert.</param>
        /// <returns>The converted <see cref="Silk.NET.Maths.Vector4D&lt;int&gt;"/>.</returns>
        public static S.Vector4D<int> ToSilk(this Vec4D<int> v)
            => new S.Vector4D<int>(v.X, v.Y, v.Z, v.W);

        /// <summary>
        ///     Converts a <see cref="Vec4D&lt;float&gt;"/> to a <see cref="Silk.NET.Maths.Vector4D&lt;float&gt;"/>.
        /// </summary>
        /// <param name="v">The <see cref="Vec4D&lt;float&gt;"/> to convert.</param>
        /// <returns>The converted <see cref="Silk.NET.Maths.Vector4D&lt;float&gt;"/>.</returns>
        public static S.Vector4D<float> ToSilk(this Vec4D<float> v)
            => new S.Vector4D<float>(v.X, v.Y, v.Z, v.W);

        /// <summary>
        ///     Converts a <see cref="Silk.NET.Maths.Vector4D&lt;int&gt;"/> to a <see cref="Vec4D&lt;int&gt;"/>.
        /// </summary>
        /// <param name="v">The <see cref="Silk.NET.Maths.Vector4D&lt;int&gt;"/> to convert.</param>
        /// <returns>The converted <see cref="Vec4D&lt;int&gt;"/>.</returns>
        public static Vec4D<int> ToAbstraction(this S.Vector4D<int> v)
            => new Vec4D<int>(v.X, v.Y, v.Z, v.W);

        /// <summary>
        ///     Converts a <see cref="Silk.NET.Maths.Vector4D&lt;float&gt;"/> to a <see cref="Vec4D&lt;float&gt;"/>.
        /// </summary>
        /// <param name="v">The <see cref="Silk.NET.Maths.Vector4D&lt;float&gt;"/> to convert.</param>
        /// <returns>The converted <see cref="Vec4D&lt;float&gt;"/>.</returns>
        public static Vec4D<float> ToAbstraction(this S.Vector4D<float> v)
            => new Vec4D<float>(v.X, v.Y, v.Z, v.W);

        // ════════════════════════════════════════════════════════════
        // MATRIX4X4
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Converts a <see cref="Mat4X4"/> to a <see cref="Silk.NET.Maths.Matrix4X4&lt;float&gt;"/>.
        /// </summary>
        /// <param name="m">The <see cref="Mat4X4"/> to convert.</param>
        /// <returns>The converted <see cref="Silk.NET.Maths.Matrix4X4&lt;float&gt;"/>.</returns>
        public static S.Matrix4X4<float> ToSilk(this Mat4X4 m)
            => new S.Matrix4X4<float>(
                m.M11, m.M12, m.M13, m.M14,
                m.M21, m.M22, m.M23, m.M24,
                m.M31, m.M32, m.M33, m.M34,
                m.M41, m.M42, m.M43, m.M44
            );

        // ════════════════════════════════════════════════════════════
        // QUATERNION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Converts a <see cref="Quaternion"/> to a <see cref="Silk.NET.Maths.Quaternion&lt;float&gt;"/>.
        /// </summary>
        /// <param name="q">The <see cref="Quaternion"/> to convert.</param>
        /// <returns>The converted <see cref="Silk.NET.Maths.Quaternion&lt;float&gt;"/>.</returns>
        public static S.Quaternion<float> ToSilk(this Quaternion q)
            => new S.Quaternion<float>(q.X, q.Y, q.Z, q.W);
    
    }*/
}
