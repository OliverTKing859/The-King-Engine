using TKingEngine.API.Core.Game;

namespace TKingEngine.Composition.Modules.Composition
{
    /// <summary>Deterministic, dependency-ordered capability plan for one composition.</summary>
    public sealed class ModuleCompositionPlan
    {
        private readonly IReadOnlyList<GameCapability> capabilities;
        private readonly IReadOnlySet<GameCapability> capabilitySet;

        internal ModuleCompositionPlan(IReadOnlyList<GameCapability> capabilities)
        {
            this.capabilities = capabilities;
            capabilitySet = new HashSet<GameCapability>(capabilities);
        }

        public IReadOnlyList<GameCapability> Capabilities => capabilities;

        public bool Requires(GameCapability capability)
            => capabilitySet.Contains(capability);
    }
}
