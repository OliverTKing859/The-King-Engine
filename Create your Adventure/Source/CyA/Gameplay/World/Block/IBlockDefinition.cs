using Create_your_Adventure.Source.KingsEngine.Core.Resources;

namespace Create_your_Adventure.Source.CyA.GameLogic.World.Block
{
    /// <summary>
    /// Defines the contract for a block type, including its identity, localization, collision properties, and
    /// gameplay-related characteristics.
    /// Implementations represent distinct block types within the voxel world.
    /// Provides information necessary for rendering, collision detection, and gameplay logic.
    /// </summary>
    public interface IBlockDefinition
    {
        // ════════════════════════════════════════════════════════════
        // BLOCK DEFINITION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the unique resource identifier for this block type.
        /// Format: "namespace:path" (e.g., "cya:dirt", "mymod:ruby_block").
        /// Used for serialization, modding, and cross-mod compatibility.
        /// </summary>
        ResourceId Id { get; }

        /// <summary>
        /// Gets the localization key for translation lookups.
        /// Format: "block.{namespace}.{path}" (e.g., "block.cya.dirt").
        /// Used to retrieve localized display names from language files.
        /// </summary>
        string LocalizationKey { get; }

        /// <summary>
        /// Gets the collision shape that defines how this block interacts physically.
        /// Full = solid block, None = no collision (air, water), custom shapes possible.
        /// Used for player collision, entity physics, and raycasting.
        /// </summary>
        CollisionShape Collision { get; }

        // ════════════════════════════════════════════════════════════
        // GAMEPLAY HELPERS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets a value indicating whether this block is fully solid (full collision).
        /// True if Collision == CollisionShape.Full.
        /// Used for quick checks like "can player stand on this block".
        /// </summary>
        bool IsSolid { get; }

        /// <summary>
        /// Gets a value indicating whether this block has any collision at all.
        /// True if Collision != CollisionShape.None.
        /// Used to determine if block should be considered in physics calculations.
        /// </summary>
        bool IsCollidable { get; }

        /// <summary>
        /// Gets a value indicating whether this block is air (empty space).
        /// Air blocks are skipped during rendering and have no collision.
        /// ID 0 is always reserved for air blocks.
        /// </summary>
        bool IsAir { get; }

        /// <summary>
        /// Gets a value indicating whether this block can be replaced by other blocks.
        /// Replaceable blocks (air, water, tall grass) don't require breaking before placement.
        /// Non-replaceable blocks (stone, dirt) must be explicitly broken first.
        /// </summary>
        bool IsReplaceable { get; }
    }
}