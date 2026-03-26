using Create_your_Adventure.Source.Debug;
using Create_your_Adventure.Source.Engine.Core.Resources;

namespace Create_your_Adventure.Source.Engine.World.Block
{
    public sealed class BlockPalette : IBlockPalette
    {
        // ══════════════════════════════════════════════════
        // CONSTANTS
        // ══════════════════════════════════════════════════
        public const int UShortLimit = ushort.MaxValue; // ═══ 65535

        public const int WarnThreshold = 60000;

        // ══════════════════════════════════════════════════
        // STATE
        // ══════════════════════════════════════════════════
        private readonly Dictionary<int, ResourceId> byId = [];
        private readonly Dictionary<ResourceId, int> toId = [];

        private int nextId = 1;     // ═══ 0 = Air, always reserved
        private bool isExtended = false;

        // ══════════════════════════════════════════════════
        // PROPERTIES
        // ══════════════════════════════════════════════════
        public int Count => byId.Count;
        public bool IsExtended => isExtended;

        // ══════════════════════════════════════════════════
        // CONSTRUCTOR
        // ══════════════════════════════════════════════════
        public BlockPalette()
        {
            // ═══ Air is always ID 0 — register it immediately
            var air = ResourceId.Parse("cya:air");
            byId[0] = air;
            toId[air] = 0;
            Logger.Info("[PALETTE] BlockPalette created — Air registered at ID 0");
        }

        // ══════════════════════════════════════════════════
        // REGISTRATION
        // ══════════════════════════════════════════════════
        public int Register(ResourceId id)
        {
            // ═══ Return existing ID if already registered
            if (toId.TryGetValue(id, out int existing))
            {
                Logger.Warn($"[PALETTE] '{id}' already registered with ID {existing}");
                return existing;
            }

            // ═══ Check if we need to switch to extended mode
            if (!isExtended && nextId >= UShortLimit)
            {
                isExtended = true;
                Logger.Warn($"[PALETTE] ushort limit reached — switching to extended int mode");
            }

            // ═══ Warn when approaching ushort limit
            if (!isExtended && nextId >= WarnThreshold)
            {
                Logger.Warn($"[PALETTE] Approaching ushort limit ({nextId}/{UShortLimit}) " +
                            $"— consider reducing registered block types");
            }

            int numericId = nextId++;
            byId[numericId] = id;
            toId[id] = numericId;

            Logger.Info($"[PALETTE] Registered '{id}' → ID {numericId}" +
                        $"{(isExtended ? " (extended)" : "")}");

            return numericId;
        }

        public void RegisterWithId(int numericId, ResourceId id)
        {
            if (byId.ContainsKey(numericId))
                throw new InvalidOperationException(
                    $"[PALETTE] ID {numericId} already taken by '{byId[numericId]}'");

            if (toId.ContainsKey(id))
                throw new InvalidOperationException(
                    $"[PALETTE] '{id}' already registered with ID {toId[id]}");

            // ═══ Check if this ID requires extended mode
            if (!isExtended && numericId >= UShortLimit)
            {
                isExtended = true;
                Logger.Warn($"[PALETTE] Extended mode activated by saved ID {numericId}");
            }

            byId[numericId] = id;
            toId[id] = numericId;

            // ═══ Keep nextId ahead of manually registered IDs
            if (numericId >= nextId)
                nextId = numericId + 1;

            Logger.Info($"[PALETTE] Restored '{id}' → ID {numericId}");
        }

        // ══════════════════════════════════════════════════
        // LOOKUP
        // ══════════════════════════════════════════════════
        public ResourceId? GetResourceId(int numericId)
            => byId.TryGetValue(numericId, out var id) ? id : null;

        public int GetNumericId(ResourceId id)
            => toId.TryGetValue(id, out var n) ? n : 0;

        public int GetNumericId(string fullName)
        {
            if (!ResourceId.TryParse(fullName, out var id))
            {
                Logger.Warn($"[PALETTE] Invalid ResourceId '{fullName}' — returning 0 (Air)");
                return 0;
            }

            return GetNumericId(id);
        }

        public bool IsRegistered(ResourceId id) => toId.ContainsKey(id);
        public bool IsRegistered(int numericId) => byId.ContainsKey(numericId);

        // ══════════════════════════════════════════════════
        // SERIALIZATION
        // TODO: Connect to Save/Load system
        // ══════════════════════════════════════════════════
        public Dictionary<int, string> Serialize()
        {
            var result = new Dictionary<int, string>(byId.Count);
            foreach (var (id, resourceId) in byId)
                result[id] = resourceId.FullName;
            return result;
        }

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
                if (!ResourceId.TryParse(fullName, out var resourceId))
                {
                    Logger.Warn($"[PALETTE] Cannot parse '{fullName}' — skipping");
                    continue;
                }

                // ═══ Check if block still exists in registry
                if (!registry.IsRegistered(resourceId))
                {
                    Logger.Warn($"[PALETTE] Block '{fullName}' not in registry " +
                                $"(mod missing?) — registering as missing");

                    // ═══ Still register the ID to preserve chunk data
                    // ═══ Will resolve to MissingBlock at runtime
                }

                palette.RegisterWithId(numericId, resourceId);
            }

            Logger.Info($"[PALETTE] Deserialized palette with {palette.Count} entries");
            return palette;
        }

        // ══════════════════════════════════════════════════
        // ENUMERATION
        // ══════════════════════════════════════════════════
        public IEnumerable<KeyValuePair<int, ResourceId>> GetAll()
            => byId.Select(kvp => new KeyValuePair<int, ResourceId>(kvp.Key, kvp.Value));

        public override string ToString()
            => $"BlockPalette({Count} entries, {(IsExtended ? "int" : "ushort")} mode)";
    }
}
