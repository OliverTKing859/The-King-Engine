using TKingEngine.Abstractions.Core.Engine.Loop;
using TKingEngine.Abstractions.Core.Engine.Module;
using TKingEngine.Abstractions.Cursor;
using TKingEngine.Infrastructure.Cursor;
using TKingEngine.Infrastructure.Input.SilkNet.Devices.Mouse;
using TKingEngine.Modules.Cursor;

namespace TKingEngine.Root.Engine.Modules
{
    public sealed class CursorModule : IEngineModule
    {
        // ════════════════════════════════════════════════════════════
        // WIRED DEPENDENCY
        // ════════════════════════════════════════════════════════════
        private CoreModule core = null!;
        private WindowModule window = null!;
        private InputModule input = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        public string Name => "Cursor";
        public ICursor? Manager { get; private set; }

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
            core   = context.Get<CoreModule>();
            window = context.Get<WindowModule>();
            input  = context.Get<InputModule>();

            core.Logger.Info("ROOT", "Cursor Wired");
        }

        // ════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════
        public void Validate() { }

        // ════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════
        public void Activate(IEngineLoopBuilder loop)
        {
            var mouse = input.Manager
                .Devices
                .OfType<MouseDevice>()
                .FirstOrDefault();

            if (mouse?.RawMouse is null)
            {
                core.Logger.Info("ROOT", "No Mouse — skipped");
                return;
            }

            Manager = new CursorManager(
                new CursorController(window.Window, mouse.RawMouse, mouse),
                core.Logger
            );

            core.Logger.Info("ROOT", "Cursor Activated");
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        public void Dispose() { }
    }
}
