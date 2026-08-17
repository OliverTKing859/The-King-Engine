using System;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Internal.Input.Backend.Device;
using TKingEngine.Internal.Input.Sink;

namespace TKingEngine.Infrastructure.Input.API.SilkNet.Devices
{
    /// <summary>
    ///     🏛️ Abstract base class for Silk.NET backend device implementations.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Provides shared registration guards, sink binding logic and common lifecycle management for Silk.NET input devices.
    ///         It encapsulates common lifecycle management to ensure a single active sink registration and predictable shutdown behavior.
    ///     </para>
    ///     <para>
    ///         The primary operational workflow comprises:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="TryRegister"/></term>
    ///                 <description>🛠️ <i>Validates and establishes safely-guarded sink bindings.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="TryUnregister"/></term>
    ///                 <description>🧹 <i>Detaches sink references and resets registration flags.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Dispose"/></term>
    ///                 <description>🧹 <i>Teardown hook ensuring complete unbinding from Silk.NET event sources.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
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
        /// <summary>🖨️ <i>Diagnostic logger for lifecycle events and state tracing.</i></summary>
        protected readonly      ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "InputDevice";

        /// <summary>🚩 <i>Internal guard flag preventing duplicate event sink registrations.</i></summary>
        private bool isRegistered;

        // ════════════════════════════════════════════════════════════════════════════════
        // SHARED STATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🧩 Active input sink reference used for event propagation.</summary>
        protected IInputSink sink;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public abstract string Name        { get; }
        /// <inheritdoc />
        public abstract bool   IsConnected { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetInputDevice"/> class with a diagnostic logger.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logger instance used for internal registration diagnostics.</i></param>
        protected SilkNetInputDevice(ILogger logger)
        {
            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // REGISTRATION GUARDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🛠️ Binds the provided sink if no active registration currently exists.
        /// </summary>
        /// <remarks>
        ///     Guards against duplicate subscription calls that could trigger duplicate input processing loops.
        /// </remarks>
        /// <param name="sink">🧩 <i>Target input sink to attach.</i></param>
        /// <returns><b>True</b> if registration succeeded; <b>false</b> if a sink was already attached.</returns>
        protected bool TryRegister(IInputSink sink)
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
        ///     🛠️ Safely unbinds the active input sink and resets registration state.
        /// </summary>
        /// <returns><b>True</b> if the sink was safely detached; <b>false</b> if no sink was registered.</returns>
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

        // ════════════════════════════════════════════════════════════════════════════════
        // ABSTRACT LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public abstract void Initialize();

        /// <inheritdoc />
        public abstract void RegisterEvents(IInputSink sink);

        /// <inheritdoc />
        public abstract void UnregisterEvents();

        /// <inheritdoc />
        public abstract void Poll(IInputSink sink);

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Releases event subscriptions and detaches internal sink references during teardown.
        /// </summary>
        /// <remarks>
        ///     Ensures clean detachment from Silk.NET native drivers to prevent unmanaged callback leaks.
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
