namespace Create_your_Adventure.Source.Engine.World.Block
{
    public enum BlockRenderType : byte
    {
        Invisible,          // ═══ Air              (None Rendering)
        Opaque,             // ═══ Dirt, Stone      (None transparency)
        Transparent,        // ═══ Glas             (Blending)
        Cutout,             // ═══ Leaves, Gras     (Sharp edges)
        TransparentCutout,  // ═══ Example missing  (Extension of Cutout, additional blending)
        Liquid,             // ═══ Water, Lava      (Transparency + Refraction/Distortion)
        Custom              // ═══ Custom           ()
    }
}
