namespace TKingEngine.API.Module.Texture;

/// <summary>Backend-neutral sampling state that can be assigned independently to material texture slots.</summary>
public sealed record TextureSamplerSettings
{
    /// <summary>Creates and validates a complete sampler configuration.</summary>
    public TextureSamplerSettings(
        TextureFilter       magnificationFilter,
        TextureFilter       minificationFilter,
        TextureMipmapFilter mipmapFilter,
        int                 maxMipLevel = int.MaxValue,
        float               anisotropy = 0f,
        TextureAddressMode  addressU = TextureAddressMode.Repeat,
        TextureAddressMode  addressV = TextureAddressMode.Repeat,
        TextureAddressMode  addressW = TextureAddressMode.Repeat
        )
    {
        if (!Enum.IsDefined(magnificationFilter))
            throw new ArgumentOutOfRangeException(nameof(magnificationFilter));

        if (!Enum.IsDefined(minificationFilter))
            throw new ArgumentOutOfRangeException(nameof(minificationFilter));

        if (!Enum.IsDefined(mipmapFilter))
            throw new ArgumentOutOfRangeException(nameof(mipmapFilter));

        if (!Enum.IsDefined(addressU))
            throw new ArgumentOutOfRangeException(nameof(addressU));

        if (!Enum.IsDefined(addressV))
            throw new ArgumentOutOfRangeException(nameof(addressV));

        if (!Enum.IsDefined(addressW))
            throw new ArgumentOutOfRangeException(nameof(addressW));

        if (maxMipLevel < 0)
            throw new ArgumentOutOfRangeException(
                nameof(maxMipLevel),
                "Maximum mip level cannot be negative."
                );

        if (!float.IsFinite(anisotropy) || anisotropy < 0f || (anisotropy > 0f && anisotropy < 1f))
            throw new ArgumentOutOfRangeException(
                nameof(anisotropy),
                "Anisotropy must be zero (disabled) or a finite factor of at least 1.0."
                );

        MagnificationFilter = magnificationFilter;
        MinificationFilter  = minificationFilter;
        MipmapFilter        = mipmapFilter;
        MaxMipLevel         = maxMipLevel;
        Anisotropy          = anisotropy;
        AddressU            = addressU;
        AddressV            = addressV;
        AddressW            = addressW;
    }

    /// <summary>Texture filtering when the sampled image is enlarged.</summary>
    public TextureFilter MagnificationFilter { get; }

    /// <summary>Texture filtering within the selected mip level when the image is reduced.</summary>
    public TextureFilter MinificationFilter { get; }

    /// <summary>Filtering between mip levels.</summary>
    public TextureMipmapFilter MipmapFilter { get; }

    /// <summary>Maximum sampler mip LOD index, inclusive. The effective value is clamped by the image view.</summary>
    public int MaxMipLevel { get; }

    /// <summary>Requested anisotropy; zero disables it.</summary>
    public float Anisotropy { get; }

    /// <summary>Addressing for the U coordinate.</summary>
    public TextureAddressMode AddressU { get; }

    /// <summary>Addressing for the V coordinate.</summary>
    public TextureAddressMode AddressV { get; }

    /// <summary>Addressing for the W coordinate.</summary>
    public TextureAddressMode AddressW { get; }

    /// <summary>Default linear profile with mip blending, unrestricted available LOD, and anisotropy disabled.</summary>
    public static TextureSamplerSettings Linear { get; } = new(
        TextureFilter.Linear, TextureFilter.Linear, TextureMipmapFilter.Linear, int.MaxValue
        );

    /// <summary>Nearest profile appropriate for pixel-art assets.</summary>
    public static TextureSamplerSettings Nearest { get; } = new(TextureFilter.Nearest, TextureFilter.Nearest, TextureMipmapFilter.Nearest, 0);

    /// <summary>Creates a legacy profile where one filter controls magnification, minification, and mip selection.</summary>
    public static TextureSamplerSettings FromLegacyFilter(TextureFilter filter)
        => filter switch
        {
            TextureFilter.Nearest => Nearest,
            TextureFilter.Linear => Linear,
            _ => throw new ArgumentOutOfRangeException(nameof(filter))
        };
}
