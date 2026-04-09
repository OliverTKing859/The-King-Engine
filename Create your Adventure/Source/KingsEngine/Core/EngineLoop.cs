using Create_your_Adventure.Source.DevDebug;
using Silk.NET.Maths;

namespace Create_your_Adventure.Source.KingsEngine.Core
{
    /// <summary>
    /// Engine-only main loop. Manages the frame lifecycle:
    /// Time → Input → Lifecycle Update → Game Update → Lifecycle PostUpdate → Render.
    /// All game-specific logic is delegated to IGame.
    /// </summary>
    public sealed class EngineLoop
    {
        // ══════════════════════════════════════════════════
        // DEPENDENCIES
        // ══════════════════════════════════════════════════
        private readonly EngineContext ctx;
        private readonly IGame game;

        // ══════════════════════════════════════════════════
        // CONSTRUCTOR
        // ══════════════════════════════════════════════════
        public EngineLoop(EngineContext ctx, IGame game)
        {
            this.ctx = ctx;
            this.game = game;

            ctx.Window.Loaded += OnLoad;
            ctx.Window.Updated += OnUpdate;
            ctx.Window.Rendered += OnRender;
            ctx.Window.OnResize += OnResize;
            ctx.Window.OnClose += OnClose;

            Logger.Info("[ENGINELOOP] EngineLoop initialized and events wired");
        }

        // ══════════════════════════════════════════════════
        // ONLOAD
        // ══════════════════════════════════════════════════
        private void OnLoad()
        {
            Logger.Info("[ENGINELOOP] Loading engine resources...");

            // ═══ Initialize all engine managers in order
            foreach (var init in ctx.Initializables)
            {
                init.Initialize();
            }

            // ═══ Delegate to game for game-specific loading
            game.OnLoad(ctx);

            Logger.Info("[ENGINELOOP] All resources loaded successfully");
        }

        // ══════════════════════════════════════════════════
        // ONUPDATE
        // ══════════════════════════════════════════════════
        private void OnUpdate(double deltaTime)
        {
            // ══════════════════════════════════════════════════
            // PHASE 1: FRAME BEGIN (Time & Input)
            // ══════════════════════════════════════════════════
            ctx.Time.BeginFrame(deltaTime);
            ctx.Input.BeginFrame();

            // ══════════════════════════════════════════════════
            // PHASE 2: FIXED SIMULATION TICKS
            // ══════════════════════════════════════════════════
            int ticksThisFrame = ctx.Time.ConsumeFixedTicks();
            float fixedDt = (float)ctx.Time.FixedDeltaTime;

            for (int i = 0; i < ticksThisFrame; i++)
            {
                // ═══ Future: Physics, fixed-rate simulation
            }

            // ══════════════════════════════════════════════════
            // PHASE 3: VARIABLE UPDATE
            // ══════════════════════════════════════════════════
            float dt = (float)ctx.Time.FrameDeltaTime;

            // ═══ Engine Lifecycle Update: PlayerController → Camera
            ctx.Lifecycle.TickUpdate(dt);

            // ═══ Game Logic (between Update and PostUpdate)
            game.OnUpdate(ctx, dt);

            // ═══ Engine Lifecycle PostUpdate: game-registered systems (e.g. ChunkManager)
            ctx.Lifecycle.TickPostUpdate(dt);

            // ══════════════════════════════════════════════════
            // PHASE 4: FRAME END
            // ══════════════════════════════════════════════════
            ctx.Input.EndFrame(dt);
        }

        // ══════════════════════════════════════════════════
        // ONRENDER
        // ══════════════════════════════════════════════════
        private void OnRender(double rawDeltaTime)
        {
            ctx.Renderer.BeginFrame();

            game.OnRender(ctx, rawDeltaTime);

            ctx.Renderer.EndFrame();
        }

        // ══════════════════════════════════════════════════
        // ONRESIZE
        // ══════════════════════════════════════════════════
        private void OnResize(Vector2D<int> size)
        {
            ctx.Camera.UpdateAspectRatio(size.X, size.Y);
        }

        // ══════════════════════════════════════════════════
        // ONCLOSE
        // ══════════════════════════════════════════════════
        private void OnClose()
        {
            Logger.Info("[ENGINELOOP] Shutting down...");

            // ═══ Game cleanup first
            game.OnClose();

            // ═══ Engine systems via lifecycle (LIFO)
            ctx.Lifecycle.DisposeAll();

            Logger.Info("[ENGINELOOP] All systems disposed");
        }
    }
}
