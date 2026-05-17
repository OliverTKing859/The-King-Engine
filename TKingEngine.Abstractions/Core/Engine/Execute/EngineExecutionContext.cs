using TKingEngine.Abstractions.Core.Engine.Scope;

namespace TKingEngine.Abstractions.Core.Engine.Execute
{
    public readonly struct EngineExecutionContext
    {
        public EngineScope Scope { get; }
        public string Phase { get; }

        public EngineExecutionContext(EngineScope scope, string phase)
        {
            Scope = scope;
            Phase = phase;
        }
    }
}
