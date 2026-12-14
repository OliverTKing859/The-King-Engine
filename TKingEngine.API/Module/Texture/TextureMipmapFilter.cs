namespace TKingEngine.API.Module.Texture;

/// <summary>Filtering used to select and interpolate between mip levels.</summary>
public enum TextureMipmapFilter
{
    /// <summary>Selects the nearest mip level without interpolating between levels.</summary>
    Nearest,
    /// <summary>Linearly blends samples from adjacent mip levels.</summary>
    Linear
}
