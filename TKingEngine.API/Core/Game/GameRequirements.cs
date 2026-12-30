namespace TKingEngine.API.Core.Game
{
    /// <summary>Immutable capability requirements for one game instance.</summary>
    public sealed class GameRequirements
    {
        private readonly IReadOnlySet<GameCapability> _capabilities;

        public IReadOnlySet<GameCapability> Capabilities => _capabilities;

        public static GameRequirements FullRuntime { get; } = new(
            Enum.GetValues<GameCapability>()
            );

        public GameRequirements(IEnumerable<GameCapability> capabilities)
        {
            ArgumentNullException.ThrowIfNull(capabilities);
            this._capabilities = new HashSet<GameCapability>(capabilities);
        }

        public bool Requires(GameCapability capability)
            => _capabilities.Contains(capability);
    }
}
