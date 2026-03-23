using Create_your_Adventure.Source.Debug;
using Create_your_Adventure.Source.Engine.Assets;

namespace Create_your_Adventure.Source.Engine.World.Block
{
    public sealed class BlockRegistry : IBlockRegistry
    {
        // ══════════════════════════════════════════════════
        // LOOKUPS
        // ══════════════════════════════════════════════════
        private readonly Dictionary<ResourceLocation, IBlockDefinition>     byLocation = [];
        private readonly Dictionary<string, IBlockDefinition>               byFullName = [];

        // ═══ Numeric IDs — assigned automatically, not manually
        private readonly Dictionary<byte, IBlockDefinition>                 byNumericId = [];
        private readonly Dictionary<ResourceLocation, byte>                 toNumericId = [];
        private byte nextId = 1; // ═══ 0 = Air, always reserved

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
            byte numericId = block.IsAir ? (byte)0 : nextId++;

            byLocation[block.Id]            = block;
            byFullName[block.Id.FullName]   = block;
            byNumericId[numericId]          = block;
            toNumericId[block.Id]           = numericId;

            Logger.Info($"[REGISTRY] Registered [{numericId}] '{block.Id}'");
        }

        // ══════════════════════════════════════════════════
        // LOOKUP
        // ══════════════════════════════════════════════════

        public IBlockDefinition? Get(byte numericId)
            => byNumericId.TryGetValue(numericId, out var b) ? b : null;

        public IBlockDefinition? Get(string fullName)
            => byFullName.TryGetValue(fullName, out var b) ? b : null;

        public IBlockDefinition? Get(ResourceLocation id)
            => byLocation.TryGetValue(id, out var b) ? b : null;

        public byte GetNumericId(ResourceLocation id)
            => toNumericId.TryGetValue(id, out var n) ? n : (byte)0;

        public byte GetNumericId(string fullName)
            => ResourceLocation.TryParse(fullName, out var loc)
                ? GetNumericId(loc) : (byte)0;

        public bool IsRegistered(ResourceLocation id) => byLocation.ContainsKey(id);
        public bool IsRegistered(string fullName) => byFullName.ContainsKey(fullName);
        public bool IsRegistered(byte numericId) => byNumericId.ContainsKey(numericId);

        public IEnumerable<IBlockDefinition> GetAll() => byLocation.Values;
    }
}
