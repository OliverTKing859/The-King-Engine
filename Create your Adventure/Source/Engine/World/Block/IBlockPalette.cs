using Create_your_Adventure.Source.Engine.Core.Resources;

namespace Create_your_Adventure.Source.Engine.World.Block
{
    public interface IBlockPalette
    {
        int Count { get; }

        bool IsExtended { get; }

        // ══════════════════════════════════════════════════
        // REGISTRATION
        // ══════════════════════════════════════════════════
        int Register(ResourceId id);

        void RegisterWithId(int numericId, ResourceId id);

        // ══════════════════════════════════════════════════
        // LOOKUP
        // ══════════════════════════════════════════════════
        ResourceId? GetResourceId(int numericId);

        int GetNumericId(ResourceId id);

        int GetNumericId(string fullName);

        bool IsRegistered(ResourceId id);

        bool IsRegistered(int numericId);

        // ══════════════════════════════════════════════════
        // SERIALIZATION (placeholder — Save/Load not yet implemented)
        // ══════════════════════════════════════════════════
        Dictionary<int, string> Serialize();

        IEnumerable<KeyValuePair<int, ResourceId>> GetAll();
    }
}