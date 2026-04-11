using Create_your_Adventure.Source.DevDebug;
using Create_your_Adventure.Source.KingsEngine.Core.Resources;

namespace Create_your_Adventure.Source.CyA.GameLogic.World.Block
{
    /// <summary>
    /// Central registry for all block visual representations.
    /// Maps ResourceIds to BlockVisual instances for mesh generation.
    /// Never returns null - provides fallback debug visual for missing entries.
    /// Supports runtime registration for texture pack switching and mod visuals.
    /// Not thread-safe - register all visuals during initialization.
    /// </summary>
    public sealed class BlockVisualRegistry : IBlockVisualRegistry
    {
        // ════════════════════════════════════════════════════════════
        // FALLBACK — Debug Visual
        // ════════════════════════════════════════════════════════════
        // ═══ Magenta/black checkerboard texture for missing blocks
        // ═══ Makes missing visuals obvious during development
        private static readonly IBlockVisual MissingVisual = BlockVisual.Create(
            "cya:missing",
            texture: "debug_block",
            renderType: BlockRenderType.Opaque
            );

        // ════════════════════════════════════════════════════════════
        // LOOKUP TABLE
        // ════════════════════════════════════════════════════════════
        // ═══ Maps block ResourceIds to their visual representations
        private readonly Dictionary<ResourceId, IBlockVisual> byLocation = [];

        // ════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the total number of registered block visuals.
        /// Does not include the fallback debug visual.
        /// </summary>
        public int Count => byLocation.Count;

        // ════════════════════════════════════════════════════════════
        // REGISTER
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Registers a new block visual or replaces an existing one.
        /// Later registrations override earlier ones (texture pack switching).
        /// Logs warning if visual already exists but continues with replacement.
        /// </summary>
        /// <param name="visual">The block visual to register.</param>
        public void Register(IBlockVisual visual)
        {
            // ═══ Warn if replacing existing visual (texture pack change)
            if (byLocation.ContainsKey(visual.BlockId))
            {
                Logger.Warn($"[VISUAL] Visual for '{visual.BlockId}' already registered — skipping");
                return;
            }

            byLocation[visual.BlockId] = visual;
            Logger.Info($"[VISUAL] Registered visual for '{visual.BlockId}'");
        }

        // ════════════════════════════════════════════════════════════
        // LOOKUP
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Retrieves the visual representation for a block by its ResourceId.
        /// Never returns null - returns debug visual if not found.
        /// Logs warning when fallback is used (missing visual registration).
        /// </summary>
        /// <param name="blockId">The block's resource identifier.</param>
        /// <returns>The block visual, or debug visual if not registered.</returns>
        public IBlockVisual Get(ResourceId blockId)
        {
            if (byLocation.TryGetValue(blockId, out var visual))
                return visual;

            // ═══ Return debug visual and log warning (missing registration)
            Logger.Warn($"[VISUAL] No visual found for '{blockId}' — using debug visual");
            return MissingVisual;
        }

        /// <summary>
        /// Retrieves the visual representation for a block by its full name string.
        /// Parses string to ResourceId first, then performs lookup.
        /// Never returns null - returns debug visual if parsing fails or not found.
        /// </summary>
        /// <param name="fullName">The full block name (e.g., "cya:dirt").</param>
        /// <returns>The block visual, or debug visual if invalid or not found.</returns>
        public IBlockVisual Get(string fullName)
        {
            // ═══ Validate and parse string to ResourceId
            if (!ResourceId.TryParse(fullName, out var loc))
            {
                Logger.Warn($"[VISUAL] Invalid ResourceLocation '{fullName}' — using debug visual");
                return MissingVisual;
            }

            return Get(loc);
        }

        /// <summary>
        /// Checks if a visual is registered for the specified block.
        /// Use this before Get() if you need to distinguish between registered and missing.
        /// Does not trigger fallback or logging.
        /// </summary>
        /// <param name="blockId">The block identifier to check.</param>
        /// <returns>True if a visual is registered, false otherwise.</returns>
        public bool HasVisual(ResourceId blockId)
            => byLocation.ContainsKey(blockId);
    }
}
