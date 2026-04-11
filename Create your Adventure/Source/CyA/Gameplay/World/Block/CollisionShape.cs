namespace Create_your_Adventure.Source.CyA.GameLogic.World.Block
{
    /// <summary>
    /// Defines the collision shape type for blocks.
    /// Determines how blocks interact with entities and raycasts.
    /// Used for physics, player movement, and block placement validation.
    /// </summary>
    public enum CollisionShape : byte
    {
        // ════════════════════════════════════════════════════════════
        // COLLISION SHAPE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// No collision - entities pass through freely.
        /// Used for air, flowers, tall grass, torches.
        /// Allows block placement at this position.
        /// </summary>
        None,

        /// <summary>
        /// Full 1x1x1 block collision.
        /// Used for most solid blocks: dirt, stone, ores, wood.
        /// Prevents entities from passing through and blocks placement.
        /// </summary>
        Full,

        /// <summary>
        /// Custom collision shape defined separately.
        /// Used for stairs (stepped collision), slabs (half-height),
        /// fences (thin vertical posts), or complex shapes.
        /// Shape data stored in external configuration or hardcoded logic.
        /// </summary>
        Custom
    }
}
