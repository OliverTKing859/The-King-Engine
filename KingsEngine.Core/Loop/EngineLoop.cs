using TKingEngine.Abstractions.Engine.Math;
using TKingEngine.Core.Engine;

namespace TKingEngine.Core.Loop
{
    public sealed class EngineLoop
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        private readonly EngineContext context;

        public readonly EngineLifecycle Lifecycle;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public EngineLoop(EngineContext context)
        {
            this.context = context;
            Lifecycle = new EngineLifecycle();
        }

        // ════════════════════════════════════════════════════════════
        // RUN
        // ════════════════════════════════════════════════════════════
        public void Run()
        {
            context.Window.Loaded += OnLoad;
            context.Window.Updated += OnUpdate;
            context.Window.Rendered += OnRender;
            context.Window.OnResize += OnResize;
            context.Window.OnClose += OnClose;

            context.Window.Run();
        }

        // ════════════════════════════════════════════════════════════
        // ONLOAD
        // ════════════════════════════════════════════════════════════
        private void OnLoad()
        {
            context.Window.Center();
            Lifecycle.InitializeAll();
        }

        // ════════════════════════════════════════════════════════════
        // ONUPDATE
        // ════════════════════════════════════════════════════════════
        private void OnUpdate(double delta)
        {
            context.Time.BeginFrame(delta);

            Lifecycle.TickPre(context.Time.DeltaTime);

            int ticks = context.FixedTime.ConsumeFixedTicks();

            for (int i = 0; i < ticks; i++)
            {
                Lifecycle.TickUpdate(context.FixedTime.FixedDeltaTime);
            }

            Lifecycle.TickPost(context.Time.DeltaTime);
        }

        // ════════════════════════════════════════════════════════════
        // ONRENDER
        // ════════════════════════════════════════════════════════════
        private void OnRender(double delta)
        {
            double alpha = context.FixedTime.GetInterpolationAlpha();

            Lifecycle.Render(alpha);
        }

        // ════════════════════════════════════════════════════════════
        // ONRESIZE
        // ════════════════════════════════════════════════════════════
        private void OnResize(Vec2D<int> size)
        {
            //context.Events.Publish(new WindowResizedEvent
            //{
            //    Width = size.X,
            //    Height = size.Y
            //});
        }

        // ════════════════════════════════════════════════════════════
        // ONCLOSE
        // ════════════════════════════════════════════════════════════
        private void OnClose()
        {
            // ═══ Cleanup / Shutdown Trigger / Dispose

            // ═══ e.g., trigger the Lifecycle Dispose handler
            // ═══ context.Lifecycle.DisposeAll(); (if you include it)

            Lifecycle.DisposeAll();
        }
    }
}