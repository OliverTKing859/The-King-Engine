using Create_your_Adventure.Source.Engine.Assets;

namespace Create_your_Adventure.Source.Engine.World.Block
{
    public interface IBlockRegistry
    {
        int Count { get; }

        void Register(IBlockDefinition block);

        // ═══ Lookup by numeric ID (Chunk-intern)
        IBlockDefinition? Get(byte numericId);

        // ═══ Lookup by string (Modding, Serialisierung)
        IBlockDefinition? Get(string fullName);
        IBlockDefinition? Get(ResourceLocation id);

        // ═══ ID-Übersetzung
        byte GetNumericId(ResourceLocation id);
        byte GetNumericId(string fullName);

        // ═══ Existenz-Checks
        bool IsRegistered(ResourceLocation id);
        bool IsRegistered(string fullName);
        bool IsRegistered(byte numericId);

        IEnumerable<IBlockDefinition> GetAll();
    }
}
