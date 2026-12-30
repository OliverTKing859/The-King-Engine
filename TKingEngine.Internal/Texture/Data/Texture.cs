using TKingEngine.API.Module.Texture;
using TKingEngine.API.Module.Texture.Format;

namespace TKingEngine.Internal.Texture.Data
{
    /// <summary>
    /// Internal logical texture representation. GPU resources are owned by TextureManager.
    /// </summary>
    public sealed class Texture
    {

        public string Name { get; }

        public uint Width { get; }

        public uint Height { get; }

        public TextureFormat Format { get; }

        public uint MipLevels { get; }

        public TextureFilter Filter { get; set; }

        public ReadOnlyMemory<byte> Data { get; }
        public Texture(
            string               name,
            uint                 width,
            uint                 height,
            TextureFormat        format,
            uint                 mipLevels,
            ReadOnlyMemory<byte> data,
            TextureFilter        filter = TextureFilter.Linear
            )
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException(
                    "Texture name cannot be null or whitespace.",
                    nameof(name)
                    );

            if (width == 0)
                throw new ArgumentOutOfRangeException(nameof(width));

            if (height == 0)
                throw new ArgumentOutOfRangeException(nameof(height));

            if (mipLevels == 0)
                throw new ArgumentOutOfRangeException(nameof(mipLevels));

            if (data.IsEmpty)
                throw new ArgumentException(
                    "Texture data cannot be empty.",
                    nameof(data)
                    );

            Name      = name;
            Width     = width;
            Height    = height;
            Format    = format;
            MipLevels = mipLevels;
            Filter    = filter;
            // Retain a stable CPU payload for deferred platform/render upload.
            Data = data.ToArray();
        }
    }
}
