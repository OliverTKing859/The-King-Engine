namespace TKingEngine.API.Core.Game
{
    /// <summary>Immutable capability requirements for one game instance.</summary>
    public sealed class GameRequirements
    {
        private readonly IReadOnlySet<GameCapability> capabilities;

        public IReadOnlySet<GameCapability> Capabilities => capabilities;

        public GameRequirements(IEnumerable<GameCapability> capabilities)
        {
            ArgumentNullException.ThrowIfNull(capabilities);
            this.capabilities = new HashSet<GameCapability>(capabilities);
        }

        public bool Requires(GameCapability capability)
            => capabilities.Contains(capability);

        public static GameRequirements FullRuntime { get; } = new(
            Enum.GetValues<GameCapability>()
        );
    }
}
