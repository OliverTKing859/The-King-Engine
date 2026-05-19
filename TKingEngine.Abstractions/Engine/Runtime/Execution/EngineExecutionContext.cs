using TKingEngine.Abstractions.Engine.Runtime.Scope;

namespace TKingEngine.Abstractions.Engine.Runtime.Execution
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
