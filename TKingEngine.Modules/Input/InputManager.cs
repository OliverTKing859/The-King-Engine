using TKingEngine.Abstractions.Input.Enums.Cursor;
using TKingEngine.Abstractions.Core.Engine.Lifecycle;
using TKingEngine.Abstractions.Core.Engine.Logger;
using TKingEngine.Abstractions.Input.Devices;
using TKingEngine.Abstractions.Input;

using TKingEngine.Modules.Input.Analyzer;
using TKingEngine.Modules.Input.Cursor;
using TKingEngine.Modules.Input.Registry;
using TKingEngine.Modules.Input.State;
using TKingEngine.Modules.Input.Actions;
using TKingEngine.Abstractions.Input.Handle;
using TKingEngine.Modules.Input.Context;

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
    public sealed class InputManager : IInput, IInputRegistry, IInitializable, IPreTickable, IPostTickable, IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Engine Logger
        private readonly ILogger       logger;
        // ═══ Engine Input State
        private readonly InputState    state;
        // ═══ Engine Input Analyzer
        private readonly InputAnalyzer analyzer;
        // ═══ Engine Input Registry
        private readonly InputRegistry registry;

        // ═══ Handle-based cache – keyed by InputActionHandle (struct, no string alloc per lookup)
        private readonly Dictionary<InputActionHandle, InputAction> handleCache = new();

        // ═══ String-based cache – fallback for tooling / dynamic bindings
        private readonly Dictionary<(string map, string action), InputAction> stringCache = new();

        // ═══ Field (add to fields section)
        private readonly Dictionary<InputContextHandle, InputContext> contexts = new();

        // ════════════════════════════════════════════════════════════
        // ═══ Collection of all active input devices registered with the engine.
        private IReadOnlyList<IInputDevice> devices = [];
        // ═══ Optional cursor subsystem for handling cursor locking, visibility and mode switching.
        private CursorManager? cursorManager;

        // ════════════════════════════════════════════════════════════
        // ═══ Accumulated engine time in seconds – passed to analyzer for time-based detection
        private float elapsedTime;
        // ═══ One-shot warning flag for missing devices
        private bool warnedNoDevices;

        // ════════════════════════════════════════════════════════════
        // PUBLIC
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Provides access to the current <see cref="InputAnalyzer"/>.
        /// </summary>
        public InputAnalyzer Analyzer => analyzer;

        /// <summary>
        /// Provides access to the active cursor subsystem if available.
        /// </summary>
        public CursorManager? Cursor => cursorManager;

        /// <summary>
        /// Provides direct access to the input registry for map creation.
        /// </summary>
        public InputRegistry Registry => registry;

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
            this.logger = logger;

            state    = new InputState(logger);
            analyzer = new InputAnalyzer(state, logger);
            registry = new InputRegistry(logger);

            logger.Info("[INPUT] InputManager created");
        }

        // ════════════════════════════════════════════════════════════
        // DEVICE ATTACHMENT
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Attaches input devices to the manager.
        /// Must be called before <see cref="Initialize"/>.
        /// </summary>
        public void AttachDevices(IReadOnlyList<IInputDevice> inputDevices)
        {
            devices = inputDevices;
            warnedNoDevices = false;

            logger.Info($"[INPUT] {devices.Count} input device(s) attached");
        }

        /// <summary>
        /// Attaches the cursor subsystem to the input pipeline.
        /// Must be called during engine bootstrap after window and input context creation.
        /// </summary>
        public void AttachCursor(CursorManager manager)
        {
            cursorManager = manager;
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

            for (int i = 0; i < devices.Count; i++)
            {
                devices[i].Initialize();
                devices[i].RegisterEvents(state);
            }

            registry.RegisterEngineDefault();

            logger.Info("[INPUT] InputManager initialized");
        }

        // ════════════════════════════════════════════════════════════
        // PRE TICKABLE  →  BeginFrame
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Updates input state before the main simulation step.
        /// </summary>
        /// <param name="delta">Frame delta time in seconds.</param>
        /// <remarks>
        /// Execution order:
        /// <list type="number">
        /// <item>Accumulate elapsed time</item>
        /// <item>Poll devices</item>
        /// <item>Analyze input</item>
        /// <item>Process action registry</item>
        /// <item>Commit frame state</item>
        /// </list>
        /// ⚠ Performance critical path – no logging inside this method.
        /// </remarks>
        public void TickPre(double delta)
        {
            if (devices.Count == 0)
            {
                if (!warnedNoDevices)
                {
                    logger.Warn("[INPUT] No input devices attached. Input system is inactive.");
                    warnedNoDevices = true;
                }

                return;
            }

            // ═══ Accumulate engine time – required for time-based input detection
            elapsedTime += (float)delta;

            // ═══ Cursor Manager
            cursorManager?.TickPre(delta);

            // ═══ Poll all devices – index loop avoids IReadOnlyList enumerator allocation
            for (int i = 0; i < devices.Count; i++)
                devices[i].Poll(state);

            // ═══ Analyze processed input
            analyzer.Update((float)delta, elapsedTime);

            // ═══ Evaluate action maps
            registry.Process(analyzer);

            // ═══ Snapshot current → previous for next frame edge detection
            state.CommitFrame();
        }

        // ════════════════════════════════════════════════════════════
        // POST TICKABLE → END FRAME
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Finalizes input processing after the main game tick.
        /// </summary>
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
            registry.Clear();
            handleCache.Clear();
            stringCache.Clear();

            for (int i = 0; i < devices.Count; i++)
            {
                devices[i].UnregisterEvents();
                devices[i].Dispose();
            }

            logger.Info("[INPUT] InputManager disposed");
        }

        // ════════════════════════════════════════════════════════════
        // CACHE RESOLVER
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Resolves an action by handle.
        /// Results are cached permanently – InputAction instances are stable.
        /// </summary>
        private InputAction? ResolveAction(InputActionHandle handle)
        {
            if (handleCache.TryGetValue(handle, out var cached))
                return cached;

            var action = registry.GetAction(handle.Map, handle.Action);

            if (action != null)
                handleCache[handle] = action;

            return action;
        }

        /// <summary>
        /// Resolves an action by string map and action name.
        /// Prefer handle-based overload in gameplay code.
        /// </summary>
        private InputAction? ResolveAction(string mapName, string actionName)
        {
            var key = (mapName, actionName);

            if (stringCache.TryGetValue(key, out var cached))
                return cached;

            var action = registry.GetAction(mapName, actionName);

            if (action != null)
                stringCache[key] = action;

            return action;
        }

        // ════════════════════════════════════════════════════════════
        // IINPUTREGISTRY - CONTEXT SYSTEM
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void RegisterContext(InputContextHandle handle, params string[] mapNames)
        {
            if (contexts.ContainsKey(handle))
            {
                logger.Warn($"[INPUT] Context '{handle.Name}' already registered – skipping");
                return;
            }

            var context = new InputContext(handle.Name, mapNames);
            contexts[handle] = context;

            logger.Info($"[INPUT] Context '{handle.Name}' registered with maps: [{string.Join(", ", mapNames)}]");
        }

        // ════════════════════════════════════════════════════════════
        // IINPUT – CONTEXT SWITCHING
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void EnableContext(InputContextHandle handle)
        {
            if (!contexts.TryGetValue(handle, out var context))
            {
                logger.Warn($"[INPUT] EnableContext: context '{handle.Name}' not found");
                return;
            }

            var mapNames = context.MapNames;

            for (int i = 0; i < mapNames.Count; i++)
            {
                var map = registry.GetMap(mapNames[i]);

                if (map is null)
                {
                    logger.Warn($"[INPUT] EnableContext '{handle.Name}': map '{mapNames[i]}' not found");
                    continue;
                }

                map.Enable();
            }

            logger.Info($"[INPUT] Context '{handle.Name}' enabled");
        }

        /// <inheritdoc />
        public void DisableContext(InputContextHandle handle)
        {
            if (!contexts.TryGetValue(handle, out var context))
            {
                logger.Warn($"[INPUT] DisableContext: context '{handle.Name}' not found");
                return;
            }

            var mapNames = context.MapNames;

            for (int i = 0; i < mapNames.Count; i++)
            {
                var map = registry.GetMap(mapNames[i]);

                if (map is null)
                {
                    logger.Warn($"[INPUT] DisableContext '{handle.Name}': map '{mapNames[i]}' not found");
                    continue;
                }

                map.Disable();
            }

            logger.Info($"[INPUT] Context '{handle.Name}' disabled");
        }

        // ════════════════════════════════════════════════════════════
        // FACADE - INPUT MAPS
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IInputActionMap CreateMap(string name, int priority = 0)
            => registry.CreateMap(name, priority);

        /// <inheritdoc />
        public IInputActionMap? GetMap(string name)
            => registry.GetMap(name);

        // ════════════════════════════════════════════════════════════
        // FACADE – HANDLE BASED (preferred)
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsActionPressed(InputActionHandle handle)
            => ResolveAction(handle)?.JustPressed == true;

        /// <inheritdoc />
        public bool IsActionHeld(InputActionHandle handle)
            => ResolveAction(handle)?.IsHeld == true;

        /// <inheritdoc />
        public bool IsActionReleased(InputActionHandle handle)
            => ResolveAction(handle)?.JustReleased == true;

        public bool IsActionDoublePressed(InputActionHandle handle)
            => ResolveAction(handle)?.IsDoublePressed == true;

        public bool IsActionLongPressed(InputActionHandle handle)
            => ResolveAction(handle)?.IsLongPressed == true;

        // ════════════════════════════════════════════════════════════
        // FACADE – STRING BASED (fallback / tooling)
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsActionPressed(string mapName, string actionName)
            => ResolveAction(mapName, actionName)?.JustPressed == true;

        /// <inheritdoc />
        public bool IsActionHeld(string mapName, string actionName)
            => ResolveAction(mapName, actionName)?.IsHeld == true;

        /// <inheritdoc />
        public bool IsActionReleased(string mapName, string actionName)
            => ResolveAction(mapName, actionName)?.JustReleased == true;

        public bool IsActionDoublePressed(string mapName, string actionName)
            => ResolveAction(mapName, actionName)?.IsDoublePressed == true;

        public bool IsActionLongPressed(string mapName, string actionName)
            => ResolveAction(mapName, actionName)?.IsLongPressed == true;

        // ════════════════════════════════════════════════════════════
        // CURSOR API
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Sets the global engine cursor mode.
        /// </summary>
        /// <exception cref="InvalidOperationException">Thrown if no CursorManager is attached.</exception>
        public void SetCursorMode(CursorMode mode)
        {
            if (cursorManager == null)
                throw new InvalidOperationException("[INPUT] CursorManager is not attached. Call AttachCursor() before using cursor features.");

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
                    "[INPUT] CursorManager is not attached. Call AttachCursor() before using cursor features.");

            return cursorManager.CurrentMode;
        }
    }
}
