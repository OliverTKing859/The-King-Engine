using TKingEngine.Abstractions.Core.Engine.Logger;
using TKingEngine.Abstractions.Input.Core;
using TKingEngine.Abstractions.Input.Devices;

namespace Infrastructure.Input.SilkNet.Devices
{
    /// <summary>
    /// Base class for all Silk.NET input devices.
    /// Provides shared lifecycle and registration logic.
    /// </summary>
    public abstract class InputDevice : IInputDevice
    {
        // ════════════════════════════════════════════════════════════
        // SHARED STATE
        // ════════════════════════════════════════════════════════════
        protected IInputSink? sink;
        protected readonly ILogger logger;

        private bool isRegistered;

        // ════════════════════════════════════════════════════════════
        // ABSTRACT DEVICE INFO
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public abstract string Name { get; }

        /// <inheritdoc />
        public abstract bool IsConnected { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        protected InputDevice(ILogger logger)
        {
            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════
        // REGISTRATION GUARDS
        // ════════════════════════════════════════════════════════════
        protected bool TryRegister(IInputSink sink)
        {
            if (isRegistered)
            {
                logger.Warn($"[INPUT] {Name} already registered");
                return false;
            }

            this.sink = sink;
            isRegistered = true;

            return true;
        }

        protected bool TryUnregister()
        {
            if (!isRegistered)
                return false;

            isRegistered = false;
            sink = null;

            return true;
        }

        // ════════════════════════════════════════════════════════════
        // ABSTRACT LIFECYCLE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public abstract void Initialize();

        /// <inheritdoc />
        public abstract void RegisterEvents(IInputSink sink);

        /// <inheritdoc />
        public abstract void UnregisterEvents();

        /// <inheritdoc />
        public abstract void Poll(IInputSink sink);

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Releases all event bindings and cleans up keyboard state.
        /// </summary>
        public virtual void Dispose()
        {
            UnregisterEvents();
        }
    }
}
