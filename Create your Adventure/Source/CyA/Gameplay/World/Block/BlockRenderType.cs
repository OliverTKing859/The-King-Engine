namespace Create_your_Adventure.Source.CyA.GameLogic.World.Block
{
    /// <summary>
    /// Defines how a block should be rendered.
    /// Determines render pass assignment, alpha blending, depth testing, and sorting.
    /// Critical for proper rendering order and visual correctness.
    /// </summary>
    public enum BlockRenderType : byte
    {
        // ════════════════════════════════════════════════════════════
        // BLOCK RENDER TYPES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Not rendered at all - skipped during mesh generation.
        /// Used exclusively for air blocks.
        /// Saves GPU memory and rendering time by not creating geometry.
        /// </summary>
        Invisible,

        /// <summary>
        /// Solid opaque blocks with no transparency.
        /// Examples: dirt, stone, wood, ores, bricks.
        /// Render pass: Opaque (rendered first with depth writing enabled).
        /// Face culling: Enabled (adjacent faces hidden to reduce polygons by ~50%).
        /// Most common render type - fastest to render.
        /// </summary>
        Opaque,

        /// <summary>
        /// Fully transparent blocks with alpha blending.
        /// Examples: glass, stained glass, ice, slime blocks.
        /// Render pass: Transparent (rendered after opaque, depth writing disabled).
        /// Sorting: Back-to-front required for correct blending.
        /// Face culling: Disabled (need to see through all faces).
        /// Slowest render type - requires sorting and multiple draw calls.
        /// </summary>
        Transparent,

        /// <summary>
        /// Blocks with binary transparency (alpha testing, no blending).
        /// Examples: leaves, flowers, tall grass, vines, ladders.
        /// Render pass: Cutout (rendered with opaque, uses alpha discard in shader).
        /// Pixels are either fully opaque or fully transparent (threshold ~0.5).
        /// Faster than Transparent - no sorting needed, no blending.
        /// No partial transparency - good for sharp edges like leaves.
        /// </summary>
        Cutout,

        /// <summary>
        /// Combination of cutout and transparent rendering.
        /// Examples: missing block fallback (magenta checkerboard with transparency).
        /// Render pass: Special (cutout base + transparent overlay).
        /// Rare - only used for debug/fallback visuals.
        /// More expensive than Cutout, cheaper than full Transparent.
        /// </summary>
        TransparentCutout,

        /// <summary>
        /// Animated fluids with transparency and distortion effects.
        /// Examples: water, lava, flowing water, flowing lava.
        /// Render pass: Transparent (special fluid shader with wave animation).
        /// Features: UV animation, normal mapping, refraction/distortion.
        /// Face culling: Special (cull when adjacent to same liquid type).
        /// Most complex render type - custom shader pipeline.
        /// </summary>
        Liquid,

        /// <summary>
        /// Fully custom rendering pipeline for modded blocks.
        /// Allows mods to implement specialized rendering (entities, particles, etc.).
        /// Render pass: Custom (defined by mod code).
        /// Use sparingly - can break rendering optimizations.
        /// Requires custom shader and render logic implementation.
        /// </summary>
        Custom
    }
}
