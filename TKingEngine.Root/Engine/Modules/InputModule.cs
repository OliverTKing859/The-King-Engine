using TKingEngine.Abstractions.Core.Engine.Lifecycle;
using TKingEngine.Abstractions.Core.Engine.Loop;
using TKingEngine.Abstractions.Core.Engine.Module;
using TKingEngine.Infrastructure.Input.SilkNet;
using TKingEngine.Infrastructure.Input.SilkNet.Devices;
using TKingEngine.Modules.Input;
using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Context;
using TKingEngine.Modules.Input.Registry;
using TKingEngine.Modules.Input.State;

namespace TKingEngine.Root.Engine.Modules
{
    public sealed class InputModule : IEngineModule
    {
        // ════════════════════════════════════════════════════════════
        // WIRED DEPENDENCY
        // ════════════════════════════════════════════════════════════
        private CoreModule core = null!;
        private WindowModule window = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        public string Name => "Input";

        public InputState          State          { get; private set; } = null!;
        public InputRegistry       Registry       { get; private set; } = null!;
        public InputAnalyzer       Analyzer       { get; private set; } = null!;
        public InputContextManager ContextManager { get; private set; } = null!;
        public InputManager        Manager        { get; private set; } = null!;
        public InputQueryService   QueryService   { get; private set; } = null!;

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
            window = context.Get<WindowModule>();

            State          = new InputState(core.Logger);
            Registry       = new InputRegistry(core.Logger);
            Analyzer       = new InputAnalyzer(State, core.Logger);
            ContextManager = new InputContextManager(Registry, core.Logger);
            Manager        = new InputManager(core.Logger, State, Analyzer, Registry);
            QueryService   = new InputQueryService(Registry, ContextManager);

            core.Logger.Info("ROOT", "Input Wired");
        }

        // ════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════
        public void Validate()
        {
            ArgumentNullException.ThrowIfNull(Manager,      nameof(Manager));
            ArgumentNullException.ThrowIfNull(QueryService, nameof(QueryService));
        }

        // ════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════
        public void Activate(IEngineLoopBuilder loop)
        {
            var inputContext = window.Window.CreateInput();
            var devices = SilkNetInputFactory.Create(
                inputContext,
                core.Logger,
                new InputDeviceConfig
                {
                    EnableKeyboard = true,
                    EnableMouse    = true,
                    EnableGamepad  = false
                }
            );

            Manager.AttachDevices(devices);

            // ════════════════════════════════════════════════════════════
            // SELF-REGISTRATION (Root never sees this)
            // ════════════════════════════════════════════════════════════
            loop.RegisterInitializable((IInitializable)Manager);
            loop.RegisterPreUpdate(Manager);
            loop.RegisterPostUpdate(Manager);
            loop.RegisterDisposable((IDisposable)Manager);
            loop.RegisterDisposable((IDisposable)QueryService);

            core.Logger.Info("ROOT", "Input Activated");
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        public void Dispose()
        {
            Manager.Dispose();
            QueryService.Dispose();
            core.Logger.Info("ROOT", "Input Disposed");
        }
    }
}
