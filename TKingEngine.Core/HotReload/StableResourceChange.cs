namespace TKingEngine.Core.HotReload
{
    /// <summary>One resource change that passed debounce and stabilization.</summary>
    public sealed record StableResourceChange(
        ResourceChangeType ChangeType,
        string             Path,
        string?            PreviousPath = null
        );
}
