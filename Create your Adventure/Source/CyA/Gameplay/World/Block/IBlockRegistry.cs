using Create_your_Adventure.Source.KingsEngine.Core.Resources;

namespace Create_your_Adventure.Source.CyA.GameLogic.World.Block
{
    /// <summary>
    /// Defines a registry for managing and retrieving block definitions by their identifiers.
    /// Provides efficient lookup by numeric ID (chunks), string name (modding), or ResourceId (core).
    /// Assigns unique numeric IDs automatically, with 0 always reserved for air.
    /// Central data source for all block-related queries in the engine.
    /// </summary>
    public interface IBlockRegistry
    {
        // ════════════════════════════════════════════════════════════
        // BLOCK REGISTRY
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the total number of registered block types.
        /// Includes air block (always ID 0).
        /// </summary>
        int Count { get; }

        /// <summary>
        /// Registers a new block definition and assigns it a unique numeric ID.
        /// Air blocks are always assigned ID 0, all others get incrementing IDs.
        /// Throws if a block with the same ResourceId is already registered.
        /// </summary>
        /// <param name="block">The block definition to register.</param>
        void Register(IBlockDefinition block);

        // ════════════════════════════════════════════════════════════
        // LOOKUP BY NUMERIC ID (Chunk-internal storage)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Retrieves a block definition by its numeric ID.
        /// Numeric IDs are compact (ushort: 0-65535) for efficient chunk storage.
        /// Returns null if the ID is not registered.
        /// </summary>
        /// <param name="numericId">The numeric block ID (0 = air).</param>
        /// <returns>The block definition, or null if not found.</returns>
        IBlockDefinition? Get(ushort numericId);

        // ════════════════════════════════════════════════════════════
        // LOOKUP BY STRING/RESOURCEID (Modding, Serialization)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Retrieves a block definition by its full name string.
        /// Format: "namespace:path" (e.g., "cya:dirt").
        /// Used for config files, command parsing, and mod compatibility.
        /// Returns null if not found.
        /// </summary>
        /// <param name="fullName">The full block name (namespace:path).</param>
        /// <returns>The block definition, or null if not found.</returns>
        IBlockDefinition? Get(string fullName);

        /// <summary>
        /// Retrieves a block definition by its ResourceId.
        /// Primary lookup method for core engine code.
        /// Returns null if not found.
        /// </summary>
        /// <param name="id">The resource identifier.</param>
        /// <returns>The block definition, or null if not found.</returns>
        IBlockDefinition? Get(ResourceId id);

        // ════════════════════════════════════════════════════════════
        // ID TRANSLATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Translates a ResourceId to its assigned numeric ID.
        /// Used when storing blocks in chunks (convert ResourceId → ushort).
        /// Returns 0 (air) if the ResourceId is not registered.
        /// </summary>
        /// <param name="id">The resource identifier to translate.</param>
        /// <returns>The numeric ID, or 0 if not found.</returns>
        ushort GetNumericId(ResourceId id);

        /// <summary>
        /// Translates a full name string to its assigned numeric ID.
        /// Parses string to ResourceId, then looks up numeric ID.
        /// Returns 0 (air) if parsing fails or ID not found.
        /// </summary>
        /// <param name="fullName">The full block name to translate.</param>
        /// <returns>The numeric ID, or 0 if not found.</returns>
        ushort GetNumericId(string fullName);

        // ════════════════════════════════════════════════════════════
        // EXISTENCE CHECKS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Checks if a block with the specified ResourceId is registered.
        /// </summary>
        /// <param name="id">The resource identifier to check.</param>
        /// <returns>True if registered, false otherwise.</returns>
        bool IsRegistered(ResourceId id);

        /// <summary>
        /// Checks if a block with the specified full name is registered.
        /// </summary>
        /// <param name="fullName">The full block name to check.</param>
        /// <returns>True if registered, false otherwise.</returns>
        bool IsRegistered(string fullName);

        /// <summary>
        /// Checks if a block with the specified numeric ID is registered.
        /// </summary>
        /// <param name="numericId">The numeric ID to check.</param>
        /// <returns>True if registered, false otherwise.</returns>
        bool IsRegistered(ushort numericId);

        /// <summary>
        /// Retrieves all registered block definitions.
        /// Used for iteration, debugging, and mod discovery.
        /// </summary>
        /// <returns>An enumerable collection of all block definitions.</returns>
        IEnumerable<IBlockDefinition> GetAll();
    }
}