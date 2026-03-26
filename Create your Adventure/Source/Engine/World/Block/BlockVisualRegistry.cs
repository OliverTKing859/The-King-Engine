using Create_your_Adventure.Source.Debug;
using Create_your_Adventure.Source.Engine.Core.Resources;

namespace Create_your_Adventure.Source.Engine.World.Block
{
    public sealed class BlockVisualRegistry : IBlockVisualRegistry
    {
        // ══════════════════════════════════════════════════
        // FALLBACK — Debug Visual
        // ══════════════════════════════════════════════════
        private static readonly IBlockVisual MissingVisual = BlockVisual.Create(
            "cya:missing",
            texture: "debug_block",
            renderType: BlockRenderType.Opaque
            );

        // ══════════════════════════════════════════════════
        // LOOKUP
        // ══════════════════════════════════════════════════
        private readonly Dictionary<ResourceId, IBlockVisual> byLocation = [];

        // ══════════════════════════════════════════════════
        // PROPERTIES
        // ══════════════════════════════════════════════════
        public int Count => byLocation.Count;

        // ══════════════════════════════════════════════════
        // REGISTER
        // ══════════════════════════════════════════════════
        public void Register(IBlockVisual visual)
        {
            if (byLocation.ContainsKey(visual.BlockId))
            {
                Logger.Warn($"[VISUAL] Visual for '{visual.BlockId}' already registered — skipping");
                return;
            }

            byLocation[visual.BlockId] = visual;
            Logger.Info($"[VISUAL] Registered visual for '{visual.BlockId}'");
        }

        // ══════════════════════════════════════════════════
        // LOOKUP
        // ══════════════════════════════════════════════════
        public IBlockVisual Get(ResourceId blockId)
        {
            if (byLocation.TryGetValue(blockId, out var visual))
                return visual;

            Logger.Warn($"[VISUAL] No visual found for '{blockId}' — using debug visual");
            return MissingVisual;
        }

        public IBlockVisual Get(string fullName)
        {
            if (!ResourceId.TryParse(fullName, out var loc))
            {
                Logger.Warn($"[VISUAL] Invalid ResourceLocation '{fullName}' — using debug visual");
                return MissingVisual;
            }

            return Get(loc);
        }

        public bool HasVisual(ResourceId blockId)
            => byLocation.ContainsKey(blockId);
    }
}
