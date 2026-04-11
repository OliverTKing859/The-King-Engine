using Create_your_Adventure.Source.DevDebug;
using Create_your_Adventure.Source.KingsEngine.Core.Resources;

namespace Create_your_Adventure.Source.CyA.GameLogic.World.Block
{
    /// <summary>
    /// Manages the mapping between compact numeric IDs and full ResourceIds for blocks.
    /// Solves the "chunk storage problem" - chunks store ushorts (2 bytes), but need to reference
    /// potentially unlimited mod blocks (ResourceIds). Palette provides the translation layer.
    /// Automatically switches from ushort (65K blocks) to int mode when limit exceeded.
    /// Critical for save/load - preserves exact ID mappings so worlds load correctly.
    /// Not thread-safe - register blocks during initialization, then read-only during gameplay.
    /// </summary>
    public sealed class BlockPalette : IBlockPalette
    {
        // ════════════════════════════════════════════════════════════
        // CONSTANTS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Maximum value for ushort IDs (65535).
        /// When exceeded, palette switches to extended int mode.
        /// </summary>
        public const int UShortLimit = ushort.MaxValue; // ═══ 65535

        /// <summary>
        /// Warning threshold at 60000 blocks (92% of ushort limit).
        /// Logs warning when approaching limit to alert about potential overflow.
        /// </summary>
        public const int WarnThreshold = 60000;

        // ════════════════════════════════════════════════════════════
        // STATE
        // ════════════════════════════════════════════════════════════
        // ═══ Bidirectional lookup tables for fast translation
        private readonly Dictionary<int, ResourceId> byId = [];
        private readonly Dictionary<ResourceId, int> toId = [];

        // ═══ Auto-incrementing ID counter (0 reserved for air)
        private int nextId = 1;

        // ═══ Extended mode flag (switched at 65K blocks)
        private bool isExtended = false;

        // ════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the total number of registered block types.
        /// Includes air (ID 0).
        /// </summary>
        public int Count => byId.Count;

        /// <summary>
        /// Gets whether this palette has switched to extended int mode.
        /// False = ushort mode (0-65535), True = int mode (exceeded 65K).
        /// Switching is automatic and irreversible per-palette instance.
        /// </summary>
        public bool IsExtended => isExtended;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new palette with air pre-registered at ID 0.
        /// Air must always be ID 0 for chunk storage to work correctly.
        /// Empty chunks (all zeros) represent all-air chunks.
        /// </summary>
        public BlockPalette()
        {
            // ═══ Air is always ID 0 — register it immediately
            // ═══ This ensures empty chunk arrays (all zeros) represent air
            var air = ResourceId.Parse("cya:air");
            byId[0] = air;
            toId[air] = 0;
            Logger.Info("[PALETTE] BlockPalette created — Air registered at ID 0");
        }

        // ════════════════════════════════════════════════════════════
        // REGISTRATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Registers a block and returns its assigned numeric ID.
        /// Auto-increments from 1 (0 reserved for air).
        /// Returns existing ID if already registered (idempotent).
        /// Automatically switches to extended mode at 65K blocks.
        /// Logs warnings when approaching or exceeding ushort limit.
        /// </summary>
        /// <param name="id">The ResourceId to register.</param>
        /// <returns>The assigned numeric ID (or existing ID if already registered).</returns>
        public int Register(ResourceId id)
        {
            // ═══ Return existing ID if already registered (idempotent behavior)
            if (toId.TryGetValue(id, out int existing))
            {
                Logger.Warn($"[PALETTE] '{id}' already registered with ID {existing}");
                return existing;
            }

            // ═══ Check if we need to switch to extended int mode
            // ═══ This happens automatically at 65536th block
            if (!isExtended && nextId >= UShortLimit)
            {
                isExtended = true;
                Logger.Warn($"[PALETTE] ushort limit reached — switching to extended int mode");
            }

            // ═══ Warn when approaching ushort limit (at 92%)
            // ═══ Helps detect excessive mod installations before hitting limit
            if (!isExtended && nextId >= WarnThreshold)
            {
                Logger.Warn($"[PALETTE] Approaching ushort limit ({nextId}/{UShortLimit}) " +
                            $"— consider reducing registered block types");
            }

            // ═══ Assign next available ID and increment counter
            int numericId = nextId++;
            byId[numericId] = id;
            toId[id] = numericId;

            Logger.Info($"[PALETTE] Registered '{id}' → ID {numericId}" +
                        $"{(isExtended ? " (extended)" : "")}");

            return numericId;
        }

        /// <summary>
        /// Registers a block with a specific numeric ID.
        /// Used during world loading to restore saved palette mappings.
        /// Throws if ID already taken or ResourceId already registered differently.
        /// Updates next-ID counter to prevent future collisions.
        /// Automatically enables extended mode if ID exceeds ushort limit.
        /// </summary>
        /// <param name="numericId">The specific ID to assign (from save file).</param>
        /// <param name="id">The ResourceId to map to this ID.</param>
        /// <exception cref="InvalidOperationException">If ID already taken or ResourceId already registered.</exception>
        public void RegisterWithId(int numericId, ResourceId id)
        {
            // ═══ Prevent ID collision
            if (byId.ContainsKey(numericId))
                throw new InvalidOperationException(
                    $"[PALETTE] ID {numericId} already taken by '{byId[numericId]}'");

            // ═══ Prevent ResourceId collision
            if (toId.ContainsKey(id))
                throw new InvalidOperationException(
                    $"[PALETTE] '{id}' already registered with ID {toId[id]}");

            // ═══ Check if this ID requires extended mode
            // ═══ Saved worlds with >65K blocks will trigger this
            if (!isExtended && numericId >= UShortLimit)
            {
                isExtended = true;
                Logger.Warn($"[PALETTE] Extended mode activated by saved ID {numericId}");
            }

            // ═══ Register the mapping
            byId[numericId] = id;
            toId[id] = numericId;

            // ═══ Keep nextId ahead of manually registered IDs
            // ═══ Prevents auto-registration from colliding with saved IDs
            if (numericId >= nextId)
                nextId = numericId + 1;

            Logger.Info($"[PALETTE] Restored '{id}' → ID {numericId}");
        }

        // ════════════════════════════════════════════════════════════
        // LOOKUP
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Translates a numeric ID to its ResourceId.
        /// Primary lookup during chunk rendering (ID → ResourceId → BlockDefinition).
        /// Returns null if ID not found in palette.
        /// </summary>
        /// <param name="numericId">The numeric block ID from chunk storage.</param>
        /// <returns>The ResourceId, or null if not found.</returns>
        public ResourceId? GetResourceId(int numericId)
            => byId.TryGetValue(numericId, out var id) ? id : null;


        /// <summary>
        /// Translates a ResourceId to its numeric ID in this palette.
        /// Used when saving chunks (ResourceId → ID for compact storage).
        /// Returns 0 (air) if not found.
        /// </summary>
        /// <param name="id">The ResourceId to look up.</param>
        /// <returns>The numeric ID, or 0 if not registered.</returns>
        public int GetNumericId(ResourceId id)
            => toId.TryGetValue(id, out var n) ? n : 0;

        /// <summary>
        /// Translates a full name string to its numeric ID.
        /// Parses string to ResourceId first, then looks up ID.
        /// Returns 0 (air) if parsing fails or not found.
        /// Logs warning for invalid strings.
        /// </summary>
        /// <param name="fullName">The full block name (e.g., "cya:dirt").</param>
        /// <returns>The numeric ID, or 0 if invalid or not found.</returns>
        public int GetNumericId(string fullName)
        {
            // ═══ Validate and parse string
            if (!ResourceId.TryParse(fullName, out var id))
            {
                Logger.Warn($"[PALETTE] Invalid ResourceId '{fullName}' — returning 0 (Air)");
                return 0;
            }

            return GetNumericId(id);
        }

        /// <summary>
        /// Checks if a ResourceId is registered in this palette.
        /// </summary>
        public bool IsRegistered(ResourceId id) => toId.ContainsKey(id);

        /// <summary>
        /// Checks if a numeric ID is registered in this palette.
        /// </summary>
        public bool IsRegistered(int numericId) => byId.ContainsKey(numericId);

        // ════════════════════════════════════════════════════════════
        // SERIALIZATION
        // TODO: Connect to Save/Load system
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Serializes the palette to a dictionary for world saving.
        /// Maps numeric ID → full name string (e.g., 1 → "cya:dirt", 2 → "cya:stone").
        /// CRITICAL: Preserves exact ID mappings so worlds load correctly.
        /// Without this, block IDs would change between saves, corrupting worlds.
        /// </summary>
        /// <returns>Dictionary of ID to full name for persistence.</returns>
        public Dictionary<int, string> Serialize()
        {
            var result = new Dictionary<int, string>(byId.Count);
            foreach (var (id, resourceId) in byId)
                result[id] = resourceId.FullName;
            return result;
        }

        /// <summary>
        /// Deserializes a palette from saved world data.
        /// Restores exact ID mappings from save file to ensure block IDs match.
        /// Handles missing mods gracefully - registers missing blocks to preserve chunk data.
        /// CRITICAL: Must use RegisterWithId() to preserve original IDs.
        /// </summary>
        /// <param name="data">Saved palette mapping (ID → full name).</param>
        /// <param name="registry">Global block registry for validation.</param>
        /// <returns>A new BlockPalette with restored mappings.</returns>
        public static BlockPalette Deserialize(
            Dictionary<int, string> data,
            IBlockRegistry registry
            )
        {
            var palette = new BlockPalette();

            // ═══ Clear the auto-registered Air entry first
            // ═══ Saved palette has its own Air entry at ID 0
            palette.byId.Clear();
            palette.toId.Clear();

            foreach (var (numericId, fullName) in data)
            {
                // ═══ Parse saved block name to ResourceId
                if (!ResourceId.TryParse(fullName, out var resourceId))
                {
                    Logger.Warn($"[PALETTE] Cannot parse '{fullName}' — skipping");
                    continue;
                }

                // ═══ Check if block still exists in registry
                // ═══ Missing blocks (removed mods) are registered anyway to preserve chunk data
                if (!registry.IsRegistered(resourceId))
                {
                    Logger.Warn($"[PALETTE] Block '{fullName}' not in registry " +
                                $"(mod missing?) — registering as missing");

                    // ═══ Still register the ID to preserve chunk data
                    // ═══ Will resolve to MissingBlock visual at runtime (magenta checkerboard)
                }

                // ═══ Restore exact ID from save file
                // ═══ CRITICAL: Must preserve original IDs or chunks will be corrupted
                palette.RegisterWithId(numericId, resourceId);
            }

            Logger.Info($"[PALETTE] Deserialized palette with {palette.Count} entries");
            return palette;
        }

        // ════════════════════════════════════════════════════════════
        // ENUMERATION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Retrieves all ID-ResourceId mappings in this palette.
        /// Used for debugging, validation, and save file generation.
        /// </summary>
        /// <returns>Enumerable of all ID-ResourceId pairs.</returns>
        public IEnumerable<KeyValuePair<int, ResourceId>> GetAll()
            => byId.Select(kvp => new KeyValuePair<int, ResourceId>(kvp.Key, kvp.Value));

        /// <summary>
        /// Returns a string representation showing palette size and mode.
        /// Format: "BlockPalette(42 entries, ushort mode)"
        /// </summary>
        public override string ToString()
            => $"BlockPalette({Count} entries, {(IsExtended ? "int" : "ushort")} mode)";
    }
}
