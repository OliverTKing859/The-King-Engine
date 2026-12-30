namespace TKingEngine.API.Core.Game
{
    /// <summary>
    /// Format-neutral game-owned configuration data prepared by TKE.
    /// </summary>
    /// <remarks>
    /// This contract exposes lookup only. TKE does not define or interpret the
    /// meaning of any game section or key.
    /// </remarks>
    public interface IGameConfiguration
    {
        IReadOnlyDictionary<string, object?> Values { get; }

        bool TryGet<T>(
            string section,
            string key,
            out T  value
            );
    }
}
