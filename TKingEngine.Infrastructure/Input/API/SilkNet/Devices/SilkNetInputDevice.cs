using System;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Input.Backend.Device;
using TKingEngine.Internal.Input.Sink;

namespace TKingEngine.Infrastructure.Input.API.SilkNet.Devices
{
    /// <summary>
    ///     🏛️ <b>Abstract base class</b> providing shared lifecycle and sink registration
    ///     infrastructure for Silk.NET input device implementations.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The class centralizes common state and lifecycle behavior required by
    ///         Silk.NET input devices while leaving device-specific initialization,
    ///         event registration, and input processing to derived implementations.
    ///     </para>
    ///
    ///     <para>
    ///         🧩 <b>Sink registration:</b>
    ///         The class maintains a single active <see cref="IInputSink"/> binding.
    ///         <see cref="TryRegister"/> and <see cref="TryUnregister"/> guard the
    ///         binding state and prevent duplicate registrations.
    ///     </para>
    ///
    ///     <para>
    ///         🩷 <b>Device lifecycle:</b>
    ///         Derived devices implement initialization, event registration,
    ///         event unregistration, and input polling through the
    ///         <see cref="IInputDeviceCycle"/> contract.
    ///     </para>
    ///
    ///     <para>
    ///         🧹 <b>Disposal:</b>
    ///         <see cref="Dispose"/> invokes <see cref="UnregisterEvents"/> to ensure
    ///         that device-specific event subscriptions and the associated sink
    ///         binding are released during teardown.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IInputDeviceCycle"/>
    ///         <seealso cref="IInputSink"/>
    ///         <seealso cref="ILogger"/>
    ///     </para>
    /// </remarks>
    internal abstract class SilkNetInputDevice :
        IInputDeviceCycle,
        IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Diagnostic logger used for device lifecycle and registration diagnostics.</i></summary>
        protected readonly      ILogger     logger;
        /// <summary>📦 <i>Logging category for Silk.NET input device diagnostics.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifier provided by the concrete device implementation.</i></summary>
        protected abstract string LogContext { get; }

        /// <summary>🚩 <i>Internal guard indicating whether an input sink is currently registered.</i></summary>
        private bool isRegistered;

        // ════════════════════════════════════════════════════════════════════════════════
        // SHARED STATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧩 Currently registered input sink used for input event propagation.</summary>
        protected IInputSink? sink;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public abstract string Name        { get; }
        /// <inheritdoc/>
        public abstract bool   IsConnected { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetInputDevice"/> class
        ///     with the provided diagnostic logger.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logger instance used for internal device diagnostics.</i></param>
        protected SilkNetInputDevice(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // REGISTRATION GUARDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🛠️ Registers the provided input sink when no active sink registration exists.
        /// </summary>
        /// <remarks>
        ///     Prevents duplicate sink registrations that could cause the same input
        ///     event to be processed multiple times.
        /// </remarks>
        /// <param name="sink">🧩 <i>Input sink to bind to the device.</i></param>
        /// <returns>
        ///     <b>True</b> if the sink was registered; otherwise, <b>false</b>
        ///     when an active registration already exists.
        /// </returns>
        protected bool TryRegister(IInputSink sink)
        {
            ArgumentNullException.ThrowIfNull(sink);

            if (isRegistered)
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    $"{Name} already registered"
                );

                return false;
            }

            this.sink    = sink;
            isRegistered = true;

            logger.Trace(
                LogCategory,
                LogContext,
                $"{Name} sink attached"
            );

            return true;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🛠️ Unregisters the active input sink and resets the registration state.
        /// </summary>
        /// <returns>
        ///     <b>True</b> if an active sink registration was removed; otherwise,
        ///     <b>false</b> when no sink is currently registered.
        /// </returns>
        protected bool TryUnregister()
        {
            if (!isRegistered)
                return false;

            isRegistered = false;
            sink         = null;

            logger.Trace(
                LogCategory,
                LogContext,
                $"{Name} sink detached"
            );

            return true;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ABSTRACT LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public abstract void Initialize();

        /// <inheritdoc/>
        public abstract void RegisterEvents(IInputSink sink);

        /// <inheritdoc/>
        public abstract void UnregisterEvents();

        /// <inheritdoc/>
        public abstract void Poll(IInputSink sink);

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Releases registered input events and detaches the active input sink
        ///     during device teardown.
        /// </summary>
        /// <remarks>
        ///     Delegates event cleanup to the concrete <see cref="UnregisterEvents"/>
        ///     implementation before completing device disposal.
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
