using TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.State;

namespace TKingEngine.Infrastructure.Input.API.SilkNet.Devices
{
    /// <summary>
    ///     Base abstraction for all Silk.NET input devices.
    ///     Provides shared lifecycle, registration safety, and sink binding logic
    ///     for engine-level input processing.
    /// </summary>
    /// <remarks>
    ///     This class belongs to the <b>Infrastructure Layer</b> and acts as a bridge
    ///     between Silk.NET raw input APIs and the engine's <see cref="IInputSink"/>.
    /// 
    ///     Responsibilities:
    ///     <list type="bullet">
    ///         <item>Device lifecycle management (Initialize, Register, Unregister)</item>
    ///         <item>Safe sink binding via <see cref="TryRegister"/></item>
    ///         <item>Preventing duplicate registration and invalid event states</item>
    ///     </list>
    /// 
    ///     ⚠ This class is NOT responsible for input interpretation.
    ///     That responsibility belongs to <see cref="Core.InputState"/> and <see cref="Core.InputAnalyzer"/>.
    /// </remarks>
    public abstract class SilkNetInputDevice : IInputDevice
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Input;
        // ═══ Logging Context
        private static readonly string      LogContext  = "InputDevice";

        // ═══ Internal guard to prevent double event registration.
        private bool isRegistered;

        // ════════════════════════════════════════════════════════════
        // SHARED STATE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Active input sink used to forward raw device events into the engine pipeline.
        /// </summary>
        protected          IInputSink? sink;
        /// <summary>
        ///     Logger instance for lifecycle and device debugging.
        /// </summary>
        protected readonly ILogger     logger;

        // ════════════════════════════════════════════════════════════
        // ABSTRACT PUBLIC / PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public abstract string Name        { get; }
        /// <inheritdoc />
        public abstract bool   IsConnected { get; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes the base input device infrastructure.
        /// </summary>
        /// <param name="logger">Engine logger instance used for lifecycle tracing.</param>
        protected SilkNetInputDevice(
            ILogger logger
            )
        {
            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════
        // REGISTRATION GUARDS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Safely attaches the input sink if not already registered.
        /// </summary>
        /// <param name="sink">Target input sink for event forwarding.</param>
        /// <returns>
        ///     <c>true</c> if registration succeeded; otherwise <c>false</c>.
        /// </returns>
        /// <remarks>
        ///     Prevents duplicate event subscription which could lead to
        ///     input duplication bugs in the pipeline.
        /// </remarks>
        protected bool TryRegister(
            IInputSink sink
            )
        {
            if (isRegistered)
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    $"{Name} already registered"
                );

                return false;
            }

            this.sink = sink;
            isRegistered = true;

            logger.Trace(
                LogCategory,
                LogContext,
                $"{Name} sink attached"
            );

            return true;
        }

        /// <summary>
        ///     Safely unregisters the input sink and clears internal state.
        /// </summary>
        /// <returns>
        ///     <c>true</c> if unregistration succeeded; otherwise <c>false</c>.
        /// </returns>
        protected bool TryUnregister()
        {
            if (!isRegistered)
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    $"{Name} unregister skipped (not registered)"
                );

                return false;
            }

            isRegistered = false;
            sink         = null;

            logger.Trace(
                LogCategory,
                LogContext,
                $"{Name} sink detached"
            );

            return true;
        }

        // ════════════════════════════════════════════════════════════
        // ABSTRACT LIFECYCLE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public abstract void Initialize();

        /// <inheritdoc />
        public abstract void RegisterEvents(
            IInputSink sink
        );

        /// <inheritdoc />
        public abstract void UnregisterEvents();

        /// <inheritdoc />
        public abstract void Poll(
            IInputSink sink
        );

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Releases all registered input events and resets internal state.
        /// </summary>
        /// <remarks>
        ///     Called by the engine lifecycle during shutdown.
        ///     Ensures no dangling Silk.NET event subscriptions remain.
        /// </remarks>
        public virtual void Dispose()
        {
            // ═══ Ensure all event bindings are released during shutdown
            UnregisterEvents();

            logger.Debug(
                LogCategory,
                LogContext,
                $"{Name} disposed"
            );
        }
    }
}
