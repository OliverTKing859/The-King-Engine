namespace Create_your_Adventure.Source.Engine.World.Block
{
    public enum BlockRenderType : byte
    {
        Invisible,          // ═══ Air — not rendered at all
        Opaque,             // ═══ Dirt, Stone — no transparency
        Transparent,        // ═══ Glass — blending
        Cutout,             // ═══ Leaves, Grass — sharp alpha edges
        TransparentCutout,  // ═══ Missing block fallback  (Extension of Cutout, additional blending)
        Liquid,             // ═══ Water, Lava — transparency + distortion
        Custom              // ═══ Modding — fully custom pipeline
    }
}
