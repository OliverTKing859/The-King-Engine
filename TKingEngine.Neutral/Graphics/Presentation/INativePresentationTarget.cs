namespace TKingEngine.Neutral.Graphics.Presentation
{
    /// <summary>
    ///     Neutral contract for platform-specific native presentation targets.
    /// </summary>
    /// <remarks>
    ///     Implementations carry the native handle values required to create a GPU presentation surface
    ///     for a specific operating system window system. Each sealed implementation represents exactly
    ///     one platform, making invalid platform combinations unrepresentable.
    ///
    ///     The contract is intentionally empty. Consumers pattern-match on the concrete type to access
    ///     platform-specific handle values without introducing operating system knowledge into
    ///     backend-neutral graphics code.
    /// </remarks>
    public interface INativePresentationTarget { }
}
