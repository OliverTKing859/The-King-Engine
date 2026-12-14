namespace TKingEngine.API.Module.Assets;

/// <summary>A logical file discovered below an explicitly mounted asset directory.</summary>
/// <param name="AssetPath">The mounted URI that can be passed back to the asset facade.</param>
public sealed record MountedAssetFile(string AssetPath);
