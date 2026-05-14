using TKingEngine.Abstractions.Core.Engine.Loop;
using TKingEngine.Abstractions.Core.Engine.Module;
using TKingEngine.Abstractions.Core.Engine.Window;
using TKingEngine.Core.Window;
using TKingEngine.Infrastructure.Windowing.SilkNet;

namespace TKingEngine.Root.Engine.Modules
{
    public sealed class WindowModule : IEngineModule
    {
        // ════════════════════════════════════════════════════════════
        // WIRED DEPENDENCY
        // ════════════════════════════════════════════════════════════
        private CoreModule core = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        public string Name => "Window";

        public SilkNetWindow Window { get; private set; } = null!;
        public WindowManager Manager { get; private set; } = null!;

        // ════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════
        // BUILD
        // ════════════════════════════════════════════════════════════
        public void Build() { }

        // ════════════════════════════════════════════════════════════
        // WIRE
        // ════════════════════════════════════════════════════════════
        public void Wire(IEngineModuleContext context)
        {
            core = context.Get<CoreModule>();

            Window = new SilkNetWindow(
                new WindowSettings(),
                new OpenGLSettings(),
                core.Logger
            );

            Manager = new WindowManager(Window);

            core.Logger.Info("[ENGINE][ROOT] Window Wired");
        }

        // ════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════
        public void Validate()
        {
            ArgumentNullException.ThrowIfNull(Window,  nameof(Window));
            ArgumentNullException.ThrowIfNull(Manager, nameof(Manager));
            ArgumentNullException.ThrowIfNull(core,    nameof(core));
        }

        // ════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════
        public void Activate(IEngineLoopBuilder loop)
        {
            // ═══ Window does not register a lifecycle slot itself —
            // ═══ the EngineLoop subscribes to Window.Manager.Loaded externally
            // ═══ (in EngineOrchestrator.CreateEngine)
            core.Logger.Info("[ENGINE][ROOT] Window Activated");
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        public void Dispose()
        {
            Window?.Close();
            core.Logger.Info("[ENGINE][ROOT] Window Disposed");
        }
    }
}
