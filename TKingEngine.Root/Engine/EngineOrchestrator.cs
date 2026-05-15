using TKingEngine.Abstractions.Core.Engine.Game;
using TKingEngine.Abstractions.Core.Engine.Logger;
using TKingEngine.Abstractions.Core.Engine.Module;
using TKingEngine.Core.Engine;
using TKingEngine.Core.Game;
using TKingEngine.Core.Loop;
using TKingEngine.Root.Engine.Modules;

namespace TKingEngine.Root.Engine
{
    public sealed class EngineOrchestrator
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        private readonly EngineModuleContext context = new();
        private readonly List<IEngineModule> order = new();

        // ════════════════════════════════════════════════════════════
        // ENTRY POINT
        // ════════════════════════════════════════════════════════════
        public TKingEngine Build(IGame game)
        {
            RegisterModules();          // ═══ einzige Stelle mit Typwissen

            RunPhase("Build", m => m.Build());
            RunPhase("Wire", m => m.Wire(context));
            RunPhase("Validate", m => m.Validate());

            return CreateEngine(game);  // ═══ Activate kommt nach Window-Loaded
        }

        private void RegisterModules()
        {
            Add(new CoreModule());
            Add(new WindowModule());
            Add(new InputModule());
            Add(new CursorModule());
            // ═══ Add(new RendererModule());
            // ═══ Add(new PhysicsModule());
            // ═══ Add(new AudioModule());
        }

        // ════════════════════════════════════════════════════════════
        // CREATE ENGINE (Note the Silk.NET constraint)
        // ════════════════════════════════════════════════════════════
        private TKingEngine CreateEngine(IGame game)
        {
            var core = context.Get<CoreModule>();
            var window = context.Get<WindowModule>();

            var engineContext = new EngineContext(
                core.EventBus,
                core.Time,
                core.Time,
                window.Manager
            );

            var loop = new EngineLoop(
                engineContext,
                game,
                core.Logger
            );

            var builder = new EngineLoopBuilder(loop.Lifecycle);

            window.Manager.Loaded += () =>
            {
                RunPhase("Activate", m => m.Activate(builder));

                var gameContext = BuildGameContext(game);
                core.Logger.Info("ROOT", "Initializing game");
                game.Initialize(gameContext);
            };

            core.Logger.Info("ROOT", "Engine ready");
            return new TKingEngine(loop);
        }

        // ════════════════════════════════════════════════════════════
        // GAME CONTEXT (permitted exception for the IGame interface)
        // ════════════════════════════════════════════════════════════
        private GameContext BuildGameContext(IGame game)
        {
            var core = context.Get<CoreModule>();
            var input = context.Get<InputModule>();
            var cursor = context.Get<CursorModule>();

            return new GameContext(
                core.Logger,
                input.QueryService,
                input.Registry,
                input.ContextManager,
                cursor.Manager,
                core.Time
            );
        }

        // ════════════════════════════════════════════════════════════
        // HELPER
        // ════════════════════════════════════════════════════════════
        private void Add<TModule>(TModule module) where TModule : class, IEngineModule
        {
            context.Register(module);
            order.Add(module);
        }

        private void RunPhase(string name, Action<IEngineModule> phase)
        {
            ILogger? logger = null;

            if (context.TryGet<CoreModule>(out var core))
                logger = core!.Logger;

            logger?.Info("ROOT", $"Phase: {name}");

            foreach (var module in order)
            {
                try
                {
                    logger?.Debug("ROOT", $"-> {module.Name}");
                    phase(module);
                }
                catch (Exception ex)
                {
                    logger?.Error(
                        "ROOT",
                        $"Module '{module.Name}' failed during '{name}'\n{ex}"
                    );
                    throw;
                }
            }
        }
    }
}
