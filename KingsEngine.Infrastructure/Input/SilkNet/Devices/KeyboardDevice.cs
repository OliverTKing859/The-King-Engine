using Silk.NET.Input;

using TKingEngine.Abstractions.Input.Core;
using TKingEngine.Infrastructure.Input.SilkNet.Converter.Keyboard;

using EngineInputDevice = TKingEngine.Abstractions.Input.Devices.IInputDevice;
using TKingEngine.Abstractions.Engine.Core.EngineDebug;

namespace TKingEngine.Infrastructure.Input.SilkNet.Devices
{
    public sealed class KeyboardDevice : EngineInputDevice
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══
        private readonly IKeyboard? keyboard;
        // ═══
        private IInputSink? sink;
        // ═══
        private readonly ILogger logger;

        public string Name => keyboard?.Name ?? "Unknown Keyboard";

        public bool IsConnected => keyboard is not null;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public KeyboardDevice(IInputContext context, ILogger logger)
        {
            keyboard = context.Keyboards.Count > 0 ? context.Keyboards[0] : null;

            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════
        // INITIALIZE
        // ════════════════════════════════════════════════════════════
        public void Initialize()
        {
            if (IsConnected)
                logger.Info($"[INPUT] Keyboard initialized: {Name}");
            else
                logger.Warn("[INPUT] No keyboard detected");
        }

        // ════════════════════════════════════════════════════════════
        // REGISTER EVENTS
        // ════════════════════════════════════════════════════════════
        public void RegisterEvents(IInputSink sink)
        {
            if (keyboard is null) return;

            this.sink = sink;
            keyboard.KeyDown += OnKeyDown;
            keyboard.KeyUp += OnKeyUp;
        }

        public void UnregisterEvents()
        {
            if (keyboard is null) return;

            keyboard.KeyDown -= OnKeyDown;
            keyboard.KeyUp -= OnKeyUp;
        }

        // ════════════════════════════════════════════════════════════
        // POLL
        // ════════════════════════════════════════════════════════════
        public void Poll(IInputSink sink) { } // ═══ Keyboard uses event-driven input

        // ════════════════════════════════════════════════════════════
        // ON KEYS
        // ════════════════════════════════════════════════════════════
        private void OnKeyDown(IKeyboard keyboard, Key key, int scancode)
        {
            var keyCode = KeyConverter.Convert(key);
            if (!keyCode.HasValue) return;

            sink?.OnKeyDown(keyCode.Value);
        }

        private void OnKeyUp(IKeyboard kb, Key key, int scancode)
        {
            var keyCode = KeyConverter.Convert(key);
            if (!keyCode.HasValue) return;

            sink?.OnKeyUp(keyCode.Value);
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        public void Dispose()
        {
            UnregisterEvents();
        }
    }
}