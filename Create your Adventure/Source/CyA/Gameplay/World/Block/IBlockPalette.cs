using Create_your_Adventure.Source.KingsEngine.Core.Resources;

namespace Create_your_Adventure.Source.CyA.GameLogic.World.Block
{
    /// <summary>
    /// Defines a palette that maps numeric block IDs to ResourceIds.
    /// Critical for chunk storage - translates compact chunk IDs (ushort/int) to global ResourceIds.
    /// Supports dynamic registration for mod compatibility and world save/load persistence.
    /// Automatically switches from ushort (65K blocks) to int mode when limit exceeded.
    /// Essential for resolving "what is block ID 42 in this chunk?" to "cya:stone".
    /// </summary>
    public interface IBlockPalette
    {
        // ════════════════════════════════════════════════════════════
        // BLOCK PALETTE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the total number of registered block types in this palette.
        /// Includes air (ID 0).
        /// </summary>
        int Count { get; }

        /// <summary>
        /// Gets whether this palette has switched to extended int mode.
        /// False = using ushort IDs (0-65535, normal mode).
        /// True = using full int IDs (exceeded 65K blocks, rare).
        /// </summary>
        bool IsExtended { get; }

        // ════════════════════════════════════════════════════════════
        // REGISTRATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Registers a new block type and returns its assigned numeric ID.
        /// Auto-increments ID counter starting from 1 (0 reserved for air).
        /// Returns existing ID if already registered.
        /// Automatically switches to extended mode at 65K blocks.
        /// </summary>
        /// <param name="id">The block's ResourceId to register.</param>
        /// <returns>The assigned numeric ID (or existing ID if already registered).</returns>
        int Register(ResourceId id);

        /// <summary>
        /// Registers a block with a specific numeric ID.
        /// Used during world loading to restore saved palette mappings.
        /// Throws if ID already taken or ResourceId already registered with different ID.
        /// Updates next-ID counter to stay ahead of manually registered IDs.
        /// </summary>
        /// <param name="numericId">The specific ID to assign (from save file).</param>
        /// <param name="id">The ResourceId to map to this ID.</param>
        void RegisterWithId(int numericId, ResourceId id);

        // ════════════════════════════════════════════════════════════
        // LOOKUP
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Translates a numeric ID to its ResourceId.
        /// Primary lookup during chunk rendering (ushort → ResourceId).
        /// Returns null if ID not found in palette.
        /// </summary>
        /// <param name="numericId">The numeric block ID from chunk storage.</param>
        /// <returns>The ResourceId, or null if not found.</returns>
        ResourceId? GetResourceId(int numericId);

        /// <summary>
        /// Translates a ResourceId to its numeric ID in this palette.
        /// Used when saving chunks (ResourceId → ushort).
        /// Returns 0 (air) if not found.
        /// </summary>
        /// <param name="id">The ResourceId to look up.</param>
        /// <returns>The numeric ID, or 0 if not registered.</returns>
        int GetNumericId(ResourceId id);

        /// <summary>
        /// Translates a full name string to its numeric ID.
        /// Parses string to ResourceId first, then looks up ID.
        /// Returns 0 (air) if parsing fails or not found.
        /// </summary>
        /// <param name="fullName">The full block name (e.g., "cya:dirt").</param>
        /// <returns>The numeric ID, or 0 if invalid or not found.</returns>
        int GetNumericId(string fullName);

        /// <summary>
        /// Checks if a ResourceId is registered in this palette.
        /// </summary>
        /// <param name="id">The ResourceId to check.</param>
        /// <returns>True if registered, false otherwise.</returns>
        bool IsRegistered(ResourceId id);

        /// <summary>
        /// Checks if a numeric ID is registered in this palette.
        /// </summary>
        /// <param name="numericId">The numeric ID to check.</param>
        /// <returns>True if registered, false otherwise.</returns>
        bool IsRegistered(int numericId);

        // ════════════════════════════════════════════════════════════
        // SERIALIZATION (for world save/load) (placeholder — Save/Load not yet implemented)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Serializes the palette to a dictionary for world saving.
        /// Maps numeric ID → full name string (e.g., 1 → "cya:dirt").
        /// Critical for world compatibility - preserves exact ID mappings.
        /// </summary>
        /// <returns>Dictionary of ID to full name for persistence.</returns>
        Dictionary<int, string> Serialize();

        /// <summary>
        /// Retrieves all ID-ResourceId mappings in this palette.
        /// Used for iteration, debugging, and validation.
        /// </summary>
        /// <returns>Enumerable of all ID-ResourceId pairs.</returns>
        IEnumerable<KeyValuePair<int, ResourceId>> GetAll();
    }
}