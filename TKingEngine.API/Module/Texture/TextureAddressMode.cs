namespace TKingEngine.API.Module.Texture;

/// <summary>Addressing behavior used when sampled coordinates are outside an image.</summary>
public enum TextureAddressMode
{
    /// <summary>Repeats normalized coordinates.</summary>
    Repeat,
    /// <summary>Repeats coordinates while mirroring alternating tiles.</summary>
    MirroredRepeat,
    /// <summary>Clamps coordinates to the edge texels.</summary>
    ClampToEdge,
    /// <summary>Uses the configured border color outside the image.</summary>
    ClampToBorder
}
