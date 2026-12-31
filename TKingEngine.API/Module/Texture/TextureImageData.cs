using System.Collections.ObjectModel;

using TKingEngine.API.Module.Texture.Format;

namespace TKingEngine.API.Module.Texture;

/// <summary>CPU-side RGBA8 image data, optionally containing a complete authored mip chain.</summary>
public sealed class TextureImageData
{

    /// <summary>Pixel format shared by all levels.</summary>
    public TextureFormat Format { get; }

    /// <summary>Immutable mip levels, ordered from full resolution to smallest.</summary>
    public IReadOnlyList<TextureImageMipLevel> MipLevels { get; }

    /// <summary>Full-resolution image width.</summary>
    public uint Width => MipLevels[0].Width;

    /// <summary>Full-resolution image height.</summary>
    public uint Height => MipLevels[0].Height;

    /// <summary>Creates image data from a non-empty, dimensionally consistent mip chain.</summary>
    public TextureImageData(TextureFormat format, IReadOnlyList<TextureImageMipLevel> mipLevels)
    {
        ArgumentNullException.ThrowIfNull(mipLevels);
        if (!Enum.IsDefined(format))
            throw new ArgumentOutOfRangeException(nameof(format));

        if (mipLevels.Count == 0)
            throw new ArgumentException(
                "At least one image level is required.",
                nameof(mipLevels)
                );

        TextureImageMipLevel[] copy = mipLevels.ToArray();
        for (int index = 0; index < copy.Length; index++)
        {
            ArgumentNullException.ThrowIfNull(copy[index]);
            if (index == 0)
                continue;

            if (copy[index - 1].Width == 1 && copy[index - 1].Height == 1)
                throw new ArgumentException(
                    "Mip data cannot contain levels beyond the terminal 1x1 image.",
                    nameof(mipLevels)
                    );

            uint expectedWidth = Math.Max(1u, copy[index - 1].Width >> 1);
            uint expectedHeight = Math.Max(1u, copy[index - 1].Height >> 1);
            if (copy[index].Width != expectedWidth || copy[index].Height != expectedHeight)
                throw new ArgumentException(
                    $"Mip level {index} must be {expectedWidth}x{expectedHeight}.",
                    nameof(mipLevels)
                    );
        }

        Format    = format;
        MipLevels = new ReadOnlyCollection<TextureImageMipLevel>(copy);
    }
}

/// <summary>One tightly packed RGBA8 mip level.</summary>
public sealed class TextureImageMipLevel
{

    /// <summary>Level width in pixels.</summary>
    public uint Width { get; }

    /// <summary>Level height in pixels.</summary>
    public uint Height { get; }

    /// <summary>Immutable tightly packed RGBA8 pixel data.</summary>
    public ReadOnlyMemory<byte> Rgba8 { get; }

    /// <summary>Creates a mip level and copies its pixel payload.</summary>
    public TextureImageMipLevel(
        uint                 width,
        uint                 height,
        ReadOnlyMemory<byte> rgba8
        )
    {
        if (width == 0 || height == 0)
            throw new ArgumentOutOfRangeException(nameof(width));

        ulong required = checked((ulong)width * height * 4);
        if ((ulong)rgba8.Length != required)
            throw new ArgumentException(
                $"RGBA8 level requires {required} bytes, received {rgba8.Length}.",
                nameof(rgba8)
                );

        Width  = width;
        Height = height;
        Rgba8  = rgba8.ToArray();
    }
}
