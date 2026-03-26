using Create_your_Adventure.Source.Debug;
using Create_your_Adventure.Source.Engine.Core.Resources;

namespace Create_your_Adventure.Source.Engine.World.Block
{
    public sealed class BlockRegistry : IBlockRegistry
    {
        // ══════════════════════════════════════════════════
        // LOOKUPS
        // ══════════════════════════════════════════════════
        private readonly Dictionary<ResourceId, IBlockDefinition> byLocation = [];
        private readonly Dictionary<string, IBlockDefinition> byFullName = [];

        // ═══ Numeric IDs — assigned automatically, not manually
        private readonly Dictionary<ushort, IBlockDefinition> byNumericId = [];
        private readonly Dictionary<ResourceId, ushort> toNumericId = [];
        private ushort nextId = 1; // ═══ 0 = Air, always reserved

        // ══════════════════════════════════════════════════
        // PROPERTIES
        // ══════════════════════════════════════════════════
        public int Count => byNumericId.Count;

        // ══════════════════════════════════════════════════
        // REGISTER
        // ══════════════════════════════════════════════════
        public void Register(IBlockDefinition block)
        {
            if (byLocation.ContainsKey(block.Id))
                throw new InvalidOperationException(
                    $"[REGISTRY] '{block.Id}' already registered");

            // ═══ Air is always assigned ID 0
            ushort numericId = block.IsAir ? (ushort)0 : nextId++;

            byLocation[block.Id] = block;
            byFullName[block.Id.FullName] = block;
            byNumericId[numericId] = block;
            toNumericId[block.Id] = numericId;

            Logger.Info($"[REGISTRY] Registered [{numericId}] '{block.Id}'");
        }

        // ══════════════════════════════════════════════════
        // LOOKUP
        // ══════════════════════════════════════════════════

        public IBlockDefinition? Get(ushort numericId)
            => byNumericId.TryGetValue(numericId, out var b) ? b : null;

        public IBlockDefinition? Get(string fullName)
            => byFullName.TryGetValue(fullName, out var b) ? b : null;

        public IBlockDefinition? Get(ResourceId id)
            => byLocation.TryGetValue(id, out var b) ? b : null;

        public ushort GetNumericId(ResourceId id)
            => toNumericId.TryGetValue(id, out var n) ? n : (ushort)0;

        public ushort GetNumericId(string fullName)
            => ResourceId.TryParse(fullName, out var loc)
                ? GetNumericId(loc) : (ushort)0;

        public bool IsRegistered(ResourceId id) => byLocation.ContainsKey(id);
        public bool IsRegistered(string fullName) => byFullName.ContainsKey(fullName);
        public bool IsRegistered(ushort numericId) => byNumericId.ContainsKey(numericId);

        public IEnumerable<IBlockDefinition> GetAll() => byLocation.Values;
    }
}