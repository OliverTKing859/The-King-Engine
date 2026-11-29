namespace TKingEngine.Internal.Core.Overlay;

/// <summary>API-neutral texture identity used by overlay draw commands.</summary>
public readonly record struct OverlayTextureHandle(ulong Value)
{
    public static OverlayTextureHandle FontAtlas => new(1);
}
