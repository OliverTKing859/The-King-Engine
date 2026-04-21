using TKingEngine.Abstractions.Game;
using TKingEngine.Core.Loop;

namespace TKingEngine.Root.Engine
{
    public sealed class TKingEngine
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        private readonly EngineLoop loop;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public TKingEngine(EngineLoop loop)
        {
            this.loop = loop;
        }

        public void Run() => loop.Run();

        public static void Start(IGame game)
        {
            var engine = Bootstrapper.Create(game);
            engine.Run();
        }
    }
}