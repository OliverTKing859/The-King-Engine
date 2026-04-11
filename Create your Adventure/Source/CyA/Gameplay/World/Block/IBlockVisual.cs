using Create_your_Adventure.Source.KingsEngine.Core.Resources;

namespace Create_your_Adventure.Source.CyA.GameLogic.World.Block
{
    /// <summary>
    /// Defines the contract for a block's visual representation.
    /// Separates visual data (textures, render type) from gameplay logic (BlockDefinition).
    /// Allows different visual styles for the same block type (texture packs, shader variations).
    /// Used by mesh builders to determine which textures to apply to each face.
    /// </summary>
    public interface IBlockVisual
    {
        // ════════════════════════════════════════════════════════════
        // BLOCK VISUAL
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the resource identifier of the block this visual represents.
        /// Must match a registered BlockDefinition's ID.
        /// Example: "cya:dirt", "mymod:ruby_block".
        /// </summary>
        ResourceId BlockId { get; }

        /// <summary>
        /// Gets the render type that determines how this block is drawn.
        /// Opaque = solid blocks (dirt, stone) with backface culling.
        /// Transparent = glass, water with special sorting and blending.
        /// Cutout = leaves, flowers with alpha testing (no blending).
        /// </summary>
        BlockRenderType RenderType { get; }

        /// <summary>
        /// Retrieves the texture name for a specific face of the block.
        /// Texture names are looked up in the texture atlas.
        /// Allows different textures per face (grass top vs sides).
        /// </summary>
        /// <param name="face">The block face to get the texture for.</param>
        /// <returns>The texture name (e.g., "dirt", "grass_top", "stone").</returns>
        string GetTexture(BlockFace face);

        /// <summary>
        /// Gets whether adjacent faces should be culled (hidden) during mesh generation.
        /// True for opaque blocks (dirt, stone) - adjacent faces are hidden.
        /// False for transparent blocks (glass, water) - all faces render.
        /// Reduces polygon count by ~50% for opaque blocks.
        /// </summary>
        bool CullFace { get; }
    }
}
