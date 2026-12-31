using TKingEngine.API.Module.Mesh.Element.Format;

namespace TKingEngine.API.Module.Mesh.Element
{
    /// <summary>
    ///     Describes one attribute in a packed vertex.
    /// </summary>
    public readonly record struct MeshVertexElement(
        string                  Semantic,
        int                     ComponentCount,
        MeshVertexElementFormat Format,
        int                     Offset,
        uint                    Location
        )
    {
        /// <summary>
        ///     Returns the total byte size of this element
        ///     (<see cref="ComponentCount"/> × scalar size of <see cref="Format"/>).
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">
        ///     Thrown when <see cref="Format"/> is not a supported value.
        /// </exception>
        public int GetSizeInBytes()
        {
            int scalarBytes = Format switch
            {
                MeshVertexElementFormat.Float32
                or MeshVertexElementFormat.UInt32
                or MeshVertexElementFormat.Int32            => 4,

                MeshVertexElementFormat.Float16
                or MeshVertexElementFormat.UInt16
                or MeshVertexElementFormat.Int16
                or MeshVertexElementFormat.UInt16Normalized
                or MeshVertexElementFormat.Int16Normalized  => 2,

                MeshVertexElementFormat.UInt8
                or MeshVertexElementFormat.Int8
                or MeshVertexElementFormat.UInt8Normalized
                or MeshVertexElementFormat.Int8Normalized   => 1,

                _ => throw new ArgumentOutOfRangeException(
                    nameof(Format), Format, "Unsupported vertex element format."
                    )
            };

            return checked(ComponentCount * scalarBytes);
        }
    }
}
