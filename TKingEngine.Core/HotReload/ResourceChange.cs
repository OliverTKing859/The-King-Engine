namespace TKingEngine.Core.HotReload
{
    /// <summary>One relevant filesystem change below a watched resource root.</summary>
    public sealed record ResourceChange(
        ResourceChangeType ChangeType,
        string             Path,
        string?            PreviousPath = null
        );
}
