using TKingEngine.Modules.Input;
using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Context;
using TKingEngine.Modules.Input.Registry;
using TKingEngine.Modules.Input.State;

namespace TKingEngine.Root.Engine.Bundle
{
    public sealed class InputBundle
    {
        public InputState          State          { get; init; } = null!;
        public InputAnalyzer       Analyzer       { get; init; } = null!;
        public InputRegistry       Registry       { get; init; } = null!;
        public InputContextManager ContextManager { get; init; } = null!;

        public InputManager        Manager        { get; init; } = null!;
        public InputQueryService   QueryService   { get; init; } = null!;
    }
}
