namespace TKingEngine.API.Module.Texture;

/// <summary>Texture-sampler limits exposed by the active graphics device.</summary>
/// <param name="AnisotropySupported">Whether sampler anisotropy is enabled on the active device.</param>
/// <param name="MaximumAnisotropy">The maximum supported anisotropy factor.</param>
public readonly record struct TextureSamplerCapabilities(bool AnisotropySupported, float MaximumAnisotropy);
