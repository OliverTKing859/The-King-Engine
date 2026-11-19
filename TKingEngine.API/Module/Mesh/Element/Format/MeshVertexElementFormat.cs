namespace TKingEngine.API.Module.Mesh.Element.Format
{
    /// <summary>
    ///     Neutral scalar format for one component of a mesh vertex element.
    /// </summary>
    /// <remarks>
    ///     The format determines the in-memory size per component and how the
    ///     GPU interprets the raw bytes in a vertex buffer:
    ///     <list type="bullet">
    ///       <item>Plain integer formats (e.g. <see cref="UInt8"/>, <see cref="Int16"/>, <see cref="UInt32"/>)
    ///         are delivered to shaders as-is, as integer values.</item>
    ///       <item>Normalized formats (e.g. <see cref="UInt8Normalized"/>, <see cref="Int16Normalized"/>)
    ///         map the integer range to [0, 1] or [−1, 1] in floating-point shader inputs.</item>
    ///       <item><see cref="Float16"/> and <see cref="Float32"/> are IEEE floating-point formats.</item>
    ///     </list>
    ///     Choose the smallest format that meets precision requirements to reduce vertex buffer
    ///     bandwidth — particularly important for high-frequency geometry such as voxel meshes.
    /// </remarks>
    public enum MeshVertexElementFormat
    {
        // ── 32-bit ──────────────────────────────────────────────────────────────
        /// <summary>32-bit IEEE 754 single-precision float (4 bytes/component).</summary>
        Float32,
        /// <summary>32-bit unsigned integer (4 bytes/component).</summary>
        UInt32,
        /// <summary>32-bit signed integer (4 bytes/component).</summary>
        Int32,

        // ── 16-bit ──────────────────────────────────────────────────────────────
        /// <summary>16-bit IEEE 754 half-precision float (2 bytes/component).</summary>
        Float16,
        /// <summary>16-bit unsigned integer (2 bytes/component).</summary>
        UInt16,
        /// <summary>16-bit signed integer (2 bytes/component).</summary>
        Int16,
        /// <summary>16-bit unsigned integer normalized to [0, 1] in shader (2 bytes/component).</summary>
        UInt16Normalized,
        /// <summary>16-bit signed integer normalized to [−1, 1] in shader (2 bytes/component).</summary>
        Int16Normalized,

        // ── 8-bit ───────────────────────────────────────────────────────────────
        /// <summary>8-bit unsigned integer (1 byte/component).</summary>
        UInt8,
        /// <summary>8-bit signed integer (1 byte/component).</summary>
        Int8,
        /// <summary>8-bit unsigned integer normalized to [0, 1] in shader (1 byte/component).</summary>
        UInt8Normalized,
        /// <summary>8-bit signed integer normalized to [−1, 1] in shader (1 byte/component).</summary>
        Int8Normalized,
    }
}
