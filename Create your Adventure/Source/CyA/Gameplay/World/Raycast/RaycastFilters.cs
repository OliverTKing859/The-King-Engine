using Create_your_Adventure.Source.CyA.GameLogic.World.Block;

namespace Create_your_Adventure.Source.CyA.GameLogic.World.Raycast
{
    /// <summary>
    /// Predefined block filter predicates for VoxelRaycaster.
    /// Provides clear semantic separation between physical and gameplay hit types.
    /// Pass these to VoxelRaycaster.Cast() as the optional predicate parameter.
    /// </summary>
    public static class RaycastFilters
    {
        // ════════════════════════════════════════════════════════════
        // PHYSICAL FILTERS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Hits any block with any collision shape (excludes air only).
        /// Use for: physics sweep tests, movement collision.
        /// </summary>
        public static readonly Func<IBlockDefinition?, bool> Collidable
            = def => def?.IsCollidable == true;

        /// <summary>
        /// Hits only fully solid blocks (CollisionShape.Full).
        /// Use for: solid-body physics, footing checks.
        /// </summary>
        public static readonly Func<IBlockDefinition?, bool> Solid
            = def => def?.IsSolid == true;

        // ════════════════════════════════════════════════════════════
        // GAMEPLAY FILTERS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Hits any non-air block — the default for player crosshair / interaction.
        /// Includes semi-transparent or non-solid blocks (glass, slabs, etc.) in the future.
        /// This is the default predicate used by IRaycaster.Cast().
        /// </summary>
        public static readonly Func<IBlockDefinition?, bool> Targetable
            = def => def is not null && !def.IsAir;

        /// <summary>
        /// Hits only blocks that can be replaced by placement (air, water, tall grass).
        /// Use for: finding valid placement positions adjacent to a targeted block.
        /// </summary>
        public static readonly Func<IBlockDefinition?, bool> Replaceable
            = def => def?.IsReplaceable == true;

    }
}