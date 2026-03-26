using Create_your_Adventure.Source.Engine.Core.Resources;

namespace Create_your_Adventure.Source.Engine.World.Block
{
    public interface IBlockRegistry
    {
        int Count { get; }

        void Register(IBlockDefinition block);

        // ═══ Lookup by numeric ID (Chunk-intern)
        IBlockDefinition? Get(ushort numericId);

        // ═══ Lookup by string (Modding, Serialisierung)
        IBlockDefinition? Get(string fullName);
        IBlockDefinition? Get(ResourceId id);

        // ═══ ID-Übersetzung
        ushort GetNumericId(ResourceId id);
        ushort GetNumericId(string fullName);

        // ═══ Existenz-Checks
        bool IsRegistered(ResourceId id);
        bool IsRegistered(string fullName);
        bool IsRegistered(ushort numericId);

        IEnumerable<IBlockDefinition> GetAll();
    }
}