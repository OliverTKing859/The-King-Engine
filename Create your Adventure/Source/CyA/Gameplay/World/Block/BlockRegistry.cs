using Create_your_Adventure.Source.DevDebug;
using Create_your_Adventure.Source.KingsEngine.Core.Resources;

namespace Create_your_Adventure.Source.CyA.GameLogic.World.Block
{
    /// <summary>
    /// Central registry for all block definitions in the game.
    /// Manages automatic numeric ID assignment with 0 always reserved for air.
    /// Provides efficient lookup by numeric ID (chunks), string (modding), or ResourceId (core).
    /// Not thread-safe - register all blocks during initialization before concurrent access.
    /// </summary>
    public sealed class BlockRegistry : IBlockRegistry
    {
        // ════════════════════════════════════════════════════════════
        // LOOKUP TABLES
        // ════════════════════════════════════════════════════════════
        // ═══ Primary lookups by different key types
        private readonly Dictionary<ResourceId, IBlockDefinition> byLocation = [];
        private readonly Dictionary<string, IBlockDefinition> byFullName = [];

        // ═══ Numeric ID system for compact chunk storage
        // ═══ ushort = 0-65535 block types supported
        private readonly Dictionary<ushort, IBlockDefinition> byNumericId = [];
        private readonly Dictionary<ResourceId, ushort> toNumericId = [];

        // ═══ Auto-incrementing ID counter (0 reserved for air)
        private ushort nextId = 1;

        // ════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the total number of registered block types.
        /// Includes air block (ID 0).
        /// </summary>
        public int Count => byNumericId.Count;

        // ════════════════════════════════════════════════════════════
        // REGISTER
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Registers a new block definition and assigns it a unique numeric ID.
        /// Air blocks are always assigned ID 0, all others get incrementing IDs (1, 2, 3...).
        /// Throws InvalidOperationException if the block ID is already registered.
        /// </summary>
        /// <param name="block">The block definition to register.</param>
        /// <exception cref="InvalidOperationException">Thrown if block ID already registered.</exception>
        public void Register(IBlockDefinition block)
        {
            // ═══ Prevent duplicate registrations
            if (byLocation.ContainsKey(block.Id))
                throw new InvalidOperationException(
                    $"[REGISTRY] '{block.Id}' already registered");

            // ═══ Air always gets ID 0, all others get incrementing IDs
            // ═══ This ensures chunk air blocks (0) work correctly
            ushort numericId = block.IsAir ? (ushort)0 : nextId++;

            // ═══ Add to all lookup tables
            byLocation[block.Id] = block;
            byFullName[block.Id.FullName] = block;
            byNumericId[numericId] = block;
            toNumericId[block.Id] = numericId;

            Logger.Info($"[REGISTRY] Registered [{numericId}] '{block.Id}'");
        }

        // ════════════════════════════════════════════════════════════
        // LOOKUP
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Retrieves a block definition by its numeric ID.
        /// Most efficient lookup for chunk rendering (blocks stored as ushort).
        /// Returns null if ID not found.
        /// </summary>
        public IBlockDefinition? Get(ushort numericId)
            => byNumericId.TryGetValue(numericId, out var b) ? b : null;

        /// <summary>
        /// Retrieves a block definition by its full name string.
        /// Used for config files, commands, and serialization.
        /// Returns null if not found.
        /// </summary>
        public IBlockDefinition? Get(string fullName)
            => byFullName.TryGetValue(fullName, out var b) ? b : null;

        /// <summary>
        /// Retrieves a block definition by its ResourceId.
        /// Primary lookup method for core engine code.
        /// Returns null if not found.
        /// </summary>
        public IBlockDefinition? Get(ResourceId id)
            => byLocation.TryGetValue(id, out var b) ? b : null;

        /// <summary>
        /// Translates a ResourceId to its assigned numeric ID.
        /// Used when storing blocks in chunks (ResourceId → ushort).
        /// Returns 0 (air) if ResourceId not registered.
        /// </summary>
        public ushort GetNumericId(ResourceId id)
            => toNumericId.TryGetValue(id, out var n) ? n : (ushort)0;

        /// <summary>
        /// Translates a full name string to its assigned numeric ID.
        /// Parses string to ResourceId first, then looks up numeric ID.
        /// Returns 0 (air) if parsing fails or ID not found.
        /// </summary>
        public ushort GetNumericId(string fullName)
            => ResourceId.TryParse(fullName, out var loc)
                ? GetNumericId(loc) : (ushort)0;

        /// <summary>
        /// Checks if a block with the specified ResourceId is registered.
        /// </summary>
        public bool IsRegistered(ResourceId id) => byLocation.ContainsKey(id);

        /// <summary>
        /// Checks if a block with the specified full name is registered.
        /// </summary>
        public bool IsRegistered(string fullName) => byFullName.ContainsKey(fullName);

        /// <summary>
        /// Checks if a block with the specified numeric ID is registered.
        /// </summary>
        public bool IsRegistered(ushort numericId) => byNumericId.ContainsKey(numericId);

        /// <summary>
        /// Retrieves all registered block definitions.
        /// Used for iteration, debugging, mod discovery, and UI lists.
        /// </summary>
        public IEnumerable<IBlockDefinition> GetAll() => byLocation.Values;
    }
}