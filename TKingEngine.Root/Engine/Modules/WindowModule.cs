using TKingEngine.Abstractions.Engine.Core.Loop;
using TKingEngine.Abstractions.Engine.Infrastructure.Window.Settings;
using TKingEngine.Abstractions.Engine.Modules;
using TKingEngine.Abstractions.Engine.Modules.Context;
using TKingEngine.Abstractions.Engine.Modules.Lifecycle;

using TKingEngine.Core.Window;

using TKingEngine.Infrastructure.Windowing.SilkNet;

namespace TKingEngine.Root.Engine.Modules
{
    public sealed class WindowModule : IEngineModule, IWireableModule, IValidatableModule, IActivateableModule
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

            core.Logger.Info("ROOT", "Window Wired");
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
            core.Logger.Info("ROOT", "Window Activated");
        }
    }
}
