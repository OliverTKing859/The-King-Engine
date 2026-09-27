namespace TKingEngine.Internal.Core.ImGui;

/// <summary>API-neutral texture identity used by UI draw commands.</summary>
public readonly record struct ImGuiTextureHandle(ulong Value)
{
    public static ImGuiTextureHandle FontAtlas => new(1);
}
