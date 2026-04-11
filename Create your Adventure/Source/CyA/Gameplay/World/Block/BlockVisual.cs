using Create_your_Adventure.Source.KingsEngine.Core.Resources;

namespace Create_your_Adventure.Source.CyA.GameLogic.World.Block
{
    /// <summary>
    /// Represents the visual properties of a block including per-face texture assignments.
    /// Immutable after creation - use factory methods to create instances.
    /// Supports three texture assignment patterns: uniform (all faces same), directional (top/bottom/sides),
    /// and full control (each face different).
    /// Automatically derives CullFace from RenderType (Opaque = cull, others = no cull).
    /// </summary>
    public sealed class BlockVisual : IBlockVisual
    {
        // ════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the resource identifier of the block this visual represents.
        /// Must match a BlockDefinition's ID in the block registry.
        /// </summary>
        public ResourceId BlockId { get; private init; }

        /// <summary>
        /// Gets the render type that determines rendering behavior.
        /// Opaque = solid blocks with backface culling and standard depth.
        /// Transparent = glass/water with alpha blending and deferred rendering.
        /// Cutout = leaves/flowers with alpha testing (no blending).
        /// </summary>
        public BlockRenderType RenderType { get; private init; }

        /// <summary>
        /// Gets whether adjacent faces should be culled during mesh generation.
        /// Automatically set to true for Opaque blocks, false for others.
        /// Culling adjacent faces reduces polygon count by ~50% for solid blocks.
        /// </summary>
        public bool CullFace { get; private init; }

        // ════════════════════════════════════════════════════════════
        // PER-FACE TEXTURES
        // ════════════════════════════════════════════════════════════
        // ═══ Texture names for each face (atlas lookup keys)
        private string frontTexture = string.Empty;
        private string backTexture = string.Empty;
        private string leftTexture = string.Empty;
        private string rightTexture = string.Empty;
        private string topTexture = string.Empty;
        private string bottomTexture = string.Empty;

        // ════════════════════════════════════════════════════════════
        // FACE LOOKUP
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Retrieves the texture name for a specific block face.
        /// Used by mesh builders to look up texture atlas regions during geometry generation.
        /// Falls back to top texture for invalid face values.
        /// </summary>
        /// <param name="face">The block face to get the texture for.</param>
        /// <returns>The texture name (e.g., "dirt", "grass_top", "stone").</returns>
        public string GetTexture(BlockFace face) => face switch
        {
            BlockFace.Front => frontTexture,
            BlockFace.Back => backTexture,
            BlockFace.Left => leftTexture,
            BlockFace.Right => rightTexture,
            BlockFace.Top => topTexture,
            BlockFace.Bottom => bottomTexture,
            _ => topTexture // ═══ Fallback to top texture
        };

        // ════════════════════════════════════════════════════════════
        // FACTORY — Uniform (all faces same texture)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates a block visual with the same texture on all six faces.
        /// Use for uniform blocks like stone, dirt, sand, ores.
        /// Most efficient pattern - only one texture needs to be loaded.
        /// </summary>
        /// <param name="blockId">The block identifier (e.g., "cya:stone" or "stone").</param>
        /// <param name="texture">The texture name to use for all faces (e.g., "stone").</param>
        /// <param name="renderType">Render type (default: Opaque for solid blocks).</param>
        /// <returns>A new BlockVisual with uniform texture.</returns>
        public static BlockVisual Create(
            string blockId,
            string texture,
            BlockRenderType renderType = BlockRenderType.Opaque
            )
        {

            return new BlockVisual
            {
                BlockId = ResourceId.Parse(blockId),
                RenderType = renderType,
                CullFace = renderType == BlockRenderType.Opaque,
                // ═══ Opaque blocks can cull adjacent faces, others cannot
                frontTexture = texture,
                backTexture = texture,
                leftTexture = texture,
                rightTexture = texture,
                topTexture = texture,
                bottomTexture = texture
            };
        }

        // ════════════════════════════════════════════════════════════
        // FACTORY — Directional (top/bottom/sides)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates a block visual with distinct textures for top, bottom, and sides.
        /// Use for common directional blocks: grass (green top, dirt sides/bottom),
        /// logs (rings on top/bottom, bark on sides), furnaces (front face different).
        /// Most common pattern after uniform - covers ~70% of blocks.
        /// </summary>
        /// <param name="blockId">The block identifier (e.g., "cya:grass" or "grass").</param>
        /// <param name="topTexture">Texture for top face (e.g., "grass_top").</param>
        /// <param name="bottomTexture">Texture for bottom face (e.g., "dirt").</param>
        /// <param name="sideTexture">Texture for all four side faces (e.g., "grass_side").</param>
        /// <param name="renderType">Render type (default: Opaque).</param>
        /// <returns>A new BlockVisual with directional textures.</returns>
        public static BlockVisual CreateDirectional(
            string blockId,
            string topTexture,
            string bottomTexture,
            string sideTexture,
            BlockRenderType renderType = BlockRenderType.Opaque
            )
        {

            return new BlockVisual
            {
                BlockId = ResourceId.Parse(blockId),
                RenderType = renderType,
                CullFace = renderType == BlockRenderType.Opaque,
                // ═══ All four sides use the same texture
                frontTexture = sideTexture,
                backTexture = sideTexture,
                leftTexture = sideTexture,
                rightTexture = sideTexture,
                topTexture = topTexture,
                bottomTexture = bottomTexture
            };
        }

        // ════════════════════════════════════════════════════════════
        // FACTORY — Full Control (all faces different)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates a block visual with individual texture control for each face.
        /// Use for special blocks that need unique textures per face:
        /// - Command blocks (different front/back/sides)
        /// - Furnaces (front has door, other faces different)
        /// - Jukeboxes (top has disc slot)
        /// Rarely used - only ~5% of blocks need full control.
        /// </summary>
        /// <param name="blockId">The block identifier.</param>
        /// <param name="front">Front face texture (+Z direction).</param>
        /// <param name="back">Back face texture (-Z direction).</param>
        /// <param name="left">Left face texture (-X direction).</param>
        /// <param name="right">Right face texture (+X direction).</param>
        /// <param name="top">Top face texture (+Y direction).</param>
        /// <param name="bottom">Bottom face texture (-Y direction).</param>
        /// <param name="renderType">Render type (default: Opaque).</param>
        /// <returns>A new BlockVisual with per-face texture control.</returns>
        public static BlockVisual CreateFull(
            string blockId,
            string front,
            string back,
            string left,
            string right,
            string top,
            string bottom,
            BlockRenderType renderType = BlockRenderType.Opaque
            )
        {

            return new BlockVisual
            {
                BlockId = ResourceId.Parse(blockId),
                RenderType = renderType,
                CullFace = renderType == BlockRenderType.Opaque,
                frontTexture = front,
                backTexture = back,
                leftTexture = left,
                rightTexture = right,
                topTexture = top,
                bottomTexture = bottom
            };
        }

        /// <summary>
        /// Returns a string representation showing the block ID.
        /// Format: "BlockVisual[cya:dirt]"
        /// </summary>
        public override string ToString() => $"BlockVisual[{BlockId}]";
    }
}
