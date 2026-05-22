using TKingEngine.Abstractions.Engine.Core.Loop;
using TKingEngine.Abstractions.Engine.Modules;
using TKingEngine.Abstractions.Engine.Modules.Lifecycle;
using TKingEngine.Abstractions.Engine.Runtime.Game;

using TKingEngine.Core.Engine;
using TKingEngine.Core.Engine.Context;
using TKingEngine.Core.Engine.Loop;
using TKingEngine.Core.Game;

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
            RegisterModules();          // ═══ the only place with expert knowledge

            RunBuildPhase();
            RunWirePhase();
            RunValidatePhase();

            return CreateEngine(game);  // ═══ “Activate” comes after “Window-Loaded”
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
                RunActivatePhase(builder);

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

        // ════════════════════════════════════════════════════════════
        // RUN LIFECYCLE PHASES
        // ════════════════════════════════════════════════════════════
        private void RunBuildPhase()
        {
            foreach (var module in order)
            {
                if (module is IBuildableModule buildable)
                {
                    buildable.Build();
                }
            }
        }

        private void RunWirePhase()
        {
            foreach (var module in order)
            {
                if (module is IWireableModule wireable)
                {
                    wireable.Wire(context);
                }
            }
        }

        private void RunValidatePhase()
        {
            foreach (var module in order)
            {
                if (module is IValidatableModule validatable)
                {
                    validatable.Validate();
                }
            }
        }

        private void RunActivatePhase(IEngineLoopBuilder builder)
        {
            foreach (var module in order)
            {
                if (module is IActivateableModule activateable)
                {
                    activateable.Activate(builder);
                }
            }
        }
    }
}
