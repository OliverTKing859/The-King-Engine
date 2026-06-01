using TKingEngine.Abstractions.Engine.Core.Loop;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Abstractions.Engine.Infrastructure.Window.Handle;
using TKingEngine.Abstractions.Engine.Infrastructure.Window.Settings.Window;
using TKingEngine.Abstractions.Engine.Modules;
using TKingEngine.Abstractions.Engine.Modules.Context;
using TKingEngine.Abstractions.Engine.Modules.Lifecycle;

using TKingEngine.Core.Window;

using TKingEngine.Infrastructure.Windowing.SilkNet;
using TKingEngine.Root.Engine.Config;

namespace TKingEngine.Root.Engine.Modules
{
    internal sealed class WindowModule : IEngineModule, IWireableModule, IValidatableModule, IActivateableModule
    {
        /// <summary>
        /// Engine module responsible for creating and managing the native window
        /// and its platform-specific backend (Silk.NET).
        /// </summary>
        /// <remarks>
        /// This module is part of the ROOT bootstrap layer and is initialized
        /// before the engine enters the main runtime loop.
        /// </remarks>
        // ════════════════════════════════════════════════════════════
        // WIRED DEPENDENCY
        // ════════════════════════════════════════════════════════════
        // ═══ Reference to the CoreModule for shared engine services.
        private CoreModule core = null!;

        // ════════════════════════════════════════════════════════════
        // PUBLIC API
        // ════════════════════════════════════════════════════════════
        public string Name => "Window";

        /// <summary>
        /// Engine logger used for window lifecycle diagnostics.
        /// </summary>
        public ILogger Logger { get; }

        /// <summary>
        /// Platform-agnostic native window handle.
        /// Used by graphics backends to create GPU surfaces without knowing the windowing library.
        /// </summary>
        public INativeWindowHandle NativeHandle { get; private set; } = null!;

        /// <summary>
        /// Low-level platform window implementation (Silk.NET backend).
        /// </summary>
        public SilkNetWindow Window { get; private set; } = null!;

        /// <summary>
        /// High-level abstraction over the native window lifecycle.
        /// </summary>
        public WindowManager Manager { get; private set; } = null!;


        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes the WindowModule with required engine services.
        /// </summary>
        public WindowModule(ILogger logger)
        {
            Logger = logger;
            Logger.Debug($"ROOT:{Name}", "WindowModule constructed");
        }

        // ════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════
        // ════════════════════════════════════════════════════════════
        // WIRE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Wires the window subsystem by resolving dependencies,
        /// creating the native Silk.NET window and initializing the window manager.
        /// </summary>
        /// <remarks>
        /// This method is part of the engine module lifecycle (Wire phase).
        /// It must be executed after all dependent modules (especially CoreModule)
        /// have been registered in the module context.
        /// </remarks>
        public void Wire(IEngineModuleContext context)
        {
            Logger.Debug($"ROOT:{Name}", "Wire phase started");

            core = context.Get<CoreModule>();

            Window = new SilkNetWindow(
                new WindowSettings(),
                EngineConfig.Graphics,
                core.Logger
            );

            Manager      = new WindowManager(Window);

            Logger.Info($"ROOT:{Name}", "Wire phase completed");
        }

        // ════════════════════════════════════════════════════════════
        // VALIDATE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Validates that the window system and dependencies are correctly initialized.
        /// </summary>
        public void Validate()
        {
            Logger.Debug($"ROOT:{Name}", "Validate phase started");

            ArgumentNullException.ThrowIfNull(Window,       nameof(Window));
            ArgumentNullException.ThrowIfNull(Manager,      nameof(Manager));
            //ArgumentNullException.ThrowIfNull(NativeHandle, nameof(NativeHandle));
            ArgumentNullException.ThrowIfNull(core,         nameof(core));

            Logger.Info($"ROOT:{Name}", "Validate phase completed");
        }

        // ════════════════════════════════════════════════════════════
        // ACTIVATE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Activates runtime hooks for the window system.
        /// Actual window lifecycle is controlled externally by EngineOrchestrator.
        /// </summary>
        public void Activate(IEngineLoopBuilder loop)
        {
            // ═══ NOTE:
            // ═══ Window does not own runtime loop logic.
            // ═══ Activation is handled via WindowManager.Loaded event in ROOT layer.
            Logger.Info(
                "WINDOW",
                $"NativeHandle valid = {NativeHandle != null}"
            );

            NativeHandle = Window.GetNativeHandle();

            Logger.Debug($"ROOT:{Name}", "Activate phase skipped (Handled via Window.Loaded event in ROOT Layer)");
        }
    }
}
