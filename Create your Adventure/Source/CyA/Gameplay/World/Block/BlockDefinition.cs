using Create_your_Adventure.Source.KingsEngine.Core.Resources;

namespace Create_your_Adventure.Source.CyA.Gameplay.World.Block
{
    /// <summary>
    /// Represents the immutable definition of a block type.
    /// Contains all static properties: ID, collision, gameplay flags (air, replaceable).
    /// Instances are created via the static Create() factory method.
    /// Once created, properties cannot be modified - definitions are shared globally.
    /// </summary>
    public sealed class BlockDefinition : IBlockDefinition
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the unique resource identifier for this block.
        /// Example: namespace="cya", path="dirt" → "cya:dirt".
        /// </summary>
        public ResourceId Id { get; private init; }

        /// <summary>
        /// Gets the localization key for translation lookups.
        /// Auto-generated from ID: "block.{namespace}.{path}".
        /// Example: "block.cya.dirt" for dirt block.
        /// </summary>
        public required string LocalizationKey { get; init; }

        /// <summary>
        /// Gets the collision shape that defines physical interactions.
        /// Full = solid block, None = no collision (air).
        /// </summary>
        public CollisionShape Collision { get; private init; }

        // ══════════════════════════════════════════════════
        // GAMEPLAY HELPERS (derived, no storage)
        // ══════════════════════════════════════════════════
        /// <summary>
        /// Gets whether this block is fully solid (full collision).
        /// Derived property: Collision == CollisionShape.Full.
        /// </summary>
        public bool IsSolid => Collision == CollisionShape.Full;

        /// <summary>
        /// Gets whether this block has any collision.
        /// Derived property: Collision != CollisionShape.None.
        /// </summary>
        public bool IsCollidable => Collision != CollisionShape.None;

        /// <summary>
        /// Gets whether this block is air (empty space).
        /// Air blocks are skipped during rendering and always have ID 0.
        /// </summary>
        public bool IsAir { get; private init; }

        /// <summary>
        /// Gets whether this block can be replaced without breaking.
        /// Replaceable blocks: air, water, tall grass, flowers.
        /// Non-replaceable: stone, dirt, ores (must be broken first).
        /// </summary>
        public bool IsReplaceable { get; private init; }

        // ════════════════════════════════════════════════════════════
        // FACTORY
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Creates a new block definition with the specified properties.
        /// Automatically generates localization key from ID.
        /// </summary>
        /// <param name="id">Block identifier string (e.g., "cya:dirt" or just "dirt" for default namespace).</param>
        /// <param name="collision">Collision shape (default: Full for solid blocks).</param>
        /// <param name="isAir">Whether this is an air block (default: false).</param>
        /// <param name="isReplaceable">Whether block can be replaced without breaking (default: false).</param>
        /// <returns>A new immutable BlockDefinition instance.</returns>
        public static BlockDefinition Create(
            string id,
            CollisionShape collision = CollisionShape.Full,
            bool isAir = false,
            bool isReplaceable = false
            )
        {
            // ═══ Parse ID string to ResourceId (adds default namespace if missing)
            var loc = ResourceId.Parse(id);

            return new BlockDefinition
            {
                Id = loc,
                // ═══ Generate localization key: "block.namespace.path"
                LocalizationKey = $"block.{loc.Namespace}.{loc.Path}",
                Collision = collision,
                IsAir = isAir,
                IsReplaceable = isReplaceable
            };
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Returns the full name of this block ("namespace:path").
        /// </summary>
        public override string ToString() => Id.FullName;
    }
}
