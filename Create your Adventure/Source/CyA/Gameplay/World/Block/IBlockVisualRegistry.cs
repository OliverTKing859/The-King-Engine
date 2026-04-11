using Create_your_Adventure.Source.KingsEngine.Core.Resources;

namespace Create_your_Adventure.Source.CyA.GameLogic.World.Block
{
    /// <summary>
    /// Defines a registry for managing block visual representations.
    /// Provides lookup by ResourceId or full name string.
    /// Returns fallback debug visual for missing entries (never null).
    /// Allows runtime registration for texture pack switching or mod visuals.
    /// </summary>
    public interface IBlockVisualRegistry
    {
        // ════════════════════════════════════════════════════════════
        // BLOCK VISUAL REGISTRY
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the total number of registered block visuals.
        /// </summary>
        int Count { get; }

        /// <summary>
        /// Registers a new block visual in the registry.
        /// Multiple visuals can be registered for the same block (texture pack switching).
        /// Later registrations override earlier ones.
        /// </summary>
        /// <param name="visual">The block visual to register.</param>
        void Register(IBlockVisual visual);

        /// <summary>
        /// Retrieves a block visual by its ResourceId.
        /// Never returns null - returns debug visual if not found.
        /// </summary>
        /// <param name="blockId">The block's resource identifier.</param>
        /// <returns>The block visual, or debug visual if not found.</returns>
        IBlockVisual Get(ResourceId blockId);

        /// <summary>
        /// Retrieves a block visual by its full name string.
        /// Parses string to ResourceId first, then looks up visual.
        /// Never returns null - returns debug visual if not found or invalid.
        /// </summary>
        /// <param name="fullName">The full block name (e.g., "cya:dirt").</param>
        /// <returns>The block visual, or debug visual if not found.</returns>
        IBlockVisual Get(string fullName);

        /// <summary>
        /// Checks if a visual is registered for the specified block.
        /// Use this before Get() if you need to distinguish between registered and missing.
        /// </summary>
        /// <param name="blockID">The block identifier to check.</param>
        /// <returns>True if a visual is registered, false otherwise.</returns>
        bool HasVisual(ResourceId blockID);
    }
}
