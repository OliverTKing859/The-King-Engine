using TKingEngine.Abstractions.Engine.Core;
using TKingEngine.Abstractions.Engine.Core.Logger;
using TKingEngine.Abstractions.Engine.Core.Tick;
using TKingEngine.Abstractions.Input;
using TKingEngine.Abstractions.Input.Devices;

namespace TKingEngine.Modules.Input
{
    /// <summary>
    /// 
    /// </summary>
    public sealed class InputManager : IInput, IInitializable, IPreTickable, IPostTickable, IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        private readonly InputState state;
        private readonly InputAnalyzer analyzer;
        private readonly ILogger logger;

        private IReadOnlyList<IInputDevice> devices = [];
        private float elapsedTime;

        public InputRegistry Registry { get; }
        public InputAnalyzer Analyzer => analyzer;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public InputManager(ILogger logger)
        {
            state = new InputState();
            analyzer = new InputAnalyzer(state);
            Registry = new InputRegistry(logger);

            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════
        // ATTACH  (before Initialize, after Window.Load)
        // ════════════════════════════════════════════════════════════
        public void AttachDevices(IReadOnlyList<IInputDevice> inputDevices)
        {
            devices = inputDevices;
        }

        // ════════════════════════════════════════════════════════════
        // INITIALIZION
        // ════════════════════════════════════════════════════════════
        public void Initialize()
        {
            if (devices.Count == 0)
                throw new InvalidOperationException(
                    "[INPUT] AttachDevices() must be called before Initialize()");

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
        public void TickPre(double delta)
        {
            elapsedTime += (float)delta;

            state.BeginFrame();

            foreach (var device in devices)
                device.Poll(state);

            analyzer.Update((float)delta, elapsedTime);
            Registry.Process(analyzer);
        }

        // ════════════════════════════════════════════════════════════
        // POST TICKABLE
        // ════════════════════════════════════════════════════════════
        public void TickPost(double delta)
        {
            state.EndFrame();
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        public void Dispose()
        {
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
        public bool IsActionPressed(string name)
            => Registry.GetAction(name)?.IsActive == true;

        public bool IsActionHeld(string name)
            => Registry.GetAction(name)?.IsActive == true;

        public bool IsActionReleased(string name)
            => false;
    }
}