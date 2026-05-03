using TKingEngine.Abstractions.Input.Enums.Cursor;
using TKingEngine.Abstractions.Core.Engine.Lifecycle;
using TKingEngine.Abstractions.Core.Engine.Logger;
using TKingEngine.Abstractions.Input.Devices;
using TKingEngine.Abstractions.Input.Facade;

using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Cursor;
using TKingEngine.Modules.Input.Registry;
using TKingEngine.Modules.Input.State;
using TKingEngine.Abstractions.Input.Enums.ActionType;

namespace TKingEngine.Modules.Input
{
    /// <summary>
    /// Central input management system responsible for orchestrating input devices,
    /// state tracking, analysis, and action evaluation.
    /// </summary>
    /// <remarks>
    /// This class represents the main entry point for the input pipeline and integrates
    /// multiple engine layers:
    ///
    /// <list type="bullet">
    /// <item><see cref="InputState"/> → Raw input state buffering</item>
    /// <item><see cref="InputAnalyzer"/> → Input interpretation and processing</item>
    /// <item><see cref="InputRegistry"/> → Action mapping and execution</item>
    /// <item><see cref="CursorManager"/> → Cursor state management and mode control</item>
    /// </list>
    ///
    /// Lifecycle integration:
    /// <list type="bullet">
    /// <item><see cref="IInitializable"/></item>
    /// <item><see cref="IPreTickable"/></item>
    /// <item><see cref="IPostTickable"/></item>
    /// </list>
    ///
    /// This system must be initialized after devices are attached and is updated once per frame.
    /// </remarks>
    public sealed class InputManager : IInput, IInitializable, IPreTickable, IPostTickable, IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // LOGGER (ENGINE DI)
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Logger instance for input-related messages.
        /// </summary>
        private readonly ILogger logger;

        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Internal state tracking for input devices and actions.
        /// </summary>
        private readonly InputState state;

        /// <summary>
        /// Analyzes input state changes and maps them to registered actions.
        /// </summary>
        private readonly InputAnalyzer analyzer;


        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Collection of input devices attached to this manager.
        /// </summary>
        private IReadOnlyList<IInputDevice> devices = [];


        private int frameCount;

        /// <summary>
        /// Tracks elapsed time for input processing.
        /// </summary>
        private float elapsedTime;

        /// <summary>
        /// Gets the active cursor subsystem.
        /// </summary>
        private CursorManager? cursorManager;

        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Global input registry containing all action maps.
        /// </summary>
        public InputRegistry Registry { get; }

        /// <summary>
        /// Provides access to the current <see cref="InputAnalyzer"/>.
        /// </summary>
        public InputAnalyzer Analyzer => analyzer;

        /// <summary>
        /// Provides access to the active cursor subsystem if available.
        /// </summary>
        public CursorManager? Cursor => cursorManager;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes a new instance of the <see cref="InputManager"/> class with the provided logger.
        /// Sets up internal state, analyzer, and input registry.
        /// </summary>
        /// <param name="logger">Engine logger instance.</param>
        public InputManager(ILogger logger)
        {
            state = new InputState(logger);
            analyzer = new InputAnalyzer(state, logger);
            Registry = new InputRegistry(logger);

            this.logger = logger;

            logger.Info("[INPUT] InputManager created");
        }

        // ════════════════════════════════════════════════════════════
        // DEVICE ATTACHMENT
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Attaches input devices to the manager.
        /// </summary>
        /// <param name="inputDevices">Collection of input devices.</param>
        /// <remarks>
        /// Must be called before <see cref="Initialize"/>.
        /// Typically executed after window/context creation.
        /// </remarks>
        public void AttachDevices(IReadOnlyList<IInputDevice> inputDevices)
        {
            devices = inputDevices;

            logger.Info($"[INPUT] {devices.Count} input device(s) attached");
        }

        /// <summary>
        /// Attaches the cursor subsystem to the input pipeline.
        /// This enables cursor mode control via <see cref="IInput"/>.
        /// </summary>
        /// <param name="manager">Cursor manager instance provided by the Bootstrapper.</param>
        /// <remarks>
        /// Must be called during engine bootstrap after window and input context creation.
        /// </remarks>
        public void AttachCursor(CursorManager manager)
        {
            cursorManager = manager;

            logger.Info("[INPUT] CursorManager attached");
        }

        // ════════════════════════════════════════════════════════════
        // INITIALIZION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Initializes all input devices and registers default input mappings.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown if no devices were attached prior to initialization.
        /// </exception>
        public void Initialize()
        {
            if (devices.Count == 0)
            {
                logger.Error("[INPUT] Initialize failed: no devices attached");
                throw new InvalidOperationException(
                    "[INPUT] AttachDevices() must be called before Initialize()");
            }

            foreach (var device in devices)
            {
                device.Initialize();
                device.RegisterEvents(state);
            }

            Registry.RegisterEngineDefault();

            logger.Info("[INPUT] InputManager initialized");
        }

        // ════════════════════════════════════════════════════════════
        // PRE TICKABLE  →  BeginFrame
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Updates input state before the main simulation step.
        /// </summary>
        /// <param name="delta">Frame delta time.</param>
        /// <remarks>
        /// Execution order:
        /// <list type="number">
        /// <item>Begin frame state reset</item>
        /// <item>Poll devices</item>
        /// <item>Analyze input</item>
        /// <item>Process action registry</item>
        /// </list>
        ///
        /// ⚠ Performance critical path – no logging inside this method.
        /// </remarks>
        public void TickPre(double delta)
        {
            elapsedTime += (float)delta;
            frameCount++;

            // ═══ Begin new frame input state

            // ═══ Cursor Manager
            cursorManager?.TickPre(delta);

            // ═══ Poll all devices
            foreach (var device in devices)
                device.Poll(state);

            // ═══ Analyze processed input
            analyzer.Update((float)delta, frameCount, elapsedTime);

            // ═══ Evaluate action maps
            Registry.Process(analyzer);

            state.BeginFrame();
        }

        // ════════════════════════════════════════════════════════════
        // POST TICKABLE → END FRAME
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Finalizes input processing after the main game tick.
        /// Ends the current frame processing for input state tracking.
        /// </summary>
        /// <param name="delta">Frame delta time.</param>
        public void TickPost(double delta)
        {
            state.EndFrame();
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Releases all input devices and unregisters their events.
        /// </summary>
        public void Dispose()
        {
            Registry.Clear();

            foreach (var device in devices)
            {
                device.UnregisterEvents();
                device.Dispose();
            }

            logger.Info("[INPUT] InputManager disposed");
        }

        // ════════════════════════════════════════════════════════════
        // FACADE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsActionPressed(string mapName, string actionName)
            => Registry.GetAction(mapName, actionName)?.JustPressed == true;

        /// <inheritdoc />
        public bool IsActionHeld(string mapName, string actionName)
            => Registry.GetAction(mapName, actionName)?.IsHeld == true;

        /// <inheritdoc />
        public bool IsActionReleased(string mapName, string actionName)
            => Registry.GetAction(mapName, actionName)?.JustReleased == true;

        public bool IsActionDoublePressed(string mapName, string actionName)
            => Registry.GetAction(mapName, actionName)?.IsDoublePressed == true;

        public bool IsActionLongPressed(string mapName, string actionName)
            => Registry.GetAction(mapName, actionName)?.IsLongPressed == true;

        // ════════════════════════════════════════════════════════════
        // CURSOR API
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Sets the global engine cursor mode.
        /// </summary>
        public void SetCursorMode(CursorMode mode)
        {
            if (cursorManager == null)
                throw new InvalidOperationException("CursorManager not attached");

            cursorManager.SetCursorMode(mode);
        }

        /// <summary>
        /// Gets the current cursor mode.
        /// </summary>
        /// <returns>Active engine cursor mode.</returns>
        public CursorMode GetCursorMode()
        {
            if (cursorManager is null)
                throw new InvalidOperationException(
                    "[INPUT] CursorManager is not attached. Call AttachCursor() in Bootstrapper before using cursor features.");

            return cursorManager.CurrentMode;
        }
    }
}
