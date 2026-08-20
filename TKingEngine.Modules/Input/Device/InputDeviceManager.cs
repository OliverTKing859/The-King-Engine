using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Input;
using TKingEngine.Internal.Input.Backend.Device;

using TKingEngine.Modules.Input.State;

namespace TKingEngine.Modules.Input.Device
{
    /// <summary>
    ///     🎮 <b>Input device lifecycle manager</b> responsible for owning,
    ///     initializing, polling, and disposing the input devices attached
    ///     to the input module.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <b>device manager</b> isolates hardware device lifecycle management
    ///         from the input runtime and operates on backend-provided
    ///         <see cref="IInputDeviceCycle"/> implementations.
    ///     </para>
    ///
    ///     <para>
    ///         📦 Attached devices remain owned by the manager and are initialized
    ///         and registered with the supplied <see cref="IInputState"/> during
    ///         <see cref="Initialize"/>.
    ///     </para>
    ///
    ///     <para>
    ///         🔄 During runtime polling, every attached device receives the current
    ///         <see cref="IInputState"/> so that device input can be written into
    ///         the shared input state.
    ///     </para>
    ///
    ///     <para>
    ///         🩷 The device lifecycle is divided into the following operations:
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="AttachDevices"/></term>
    ///                 <description>📦 <i>Replaces the currently attached device collection.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="AttachDeltaControl"/></term>
    ///                 <description>🖱️ <i>Attaches optional backend mouse delta reset functionality.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Initialize"/></term>
    ///                 <description>🟢 <i>Initializes devices and registers their input events.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Poll"/></term>
    ///                 <description>🔄 <i>Polls the current state of all attached devices.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="Dispose"/></term>
    ///                 <description>🧹 <i>Unregisters device events and disposes attached devices.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
    ///     <para>
    ///         ⚠️ Device collections and the optional delta control cannot be changed
    ///         after initialization.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related components:</i>
    ///         <seealso cref="IInputDeviceManager"/>
    ///         <seealso cref="IInputDeviceCycle"/>
    ///         <seealso cref="IInputState"/>
    ///         <seealso cref="IMouseDeltaReset"/>
    ///     </para>
    /// </remarks>
    internal sealed class InputDeviceManager :
        IInputDeviceManager,
        IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console logger used for device lifecycle diagnostics.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging category used for device manager messages.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifying the input device subsystem.</i></summary>
        private static readonly string      LogContext = "DeviceManager";

        /// <summary>📚 <i>Input devices currently owned by the manager.</i></summary>
        private IReadOnlyList<IInputDeviceCycle> devices = [];
        /// <summary>🖱️ <i>Optional backend control for resetting mouse delta state.</i></summary>
        private IMouseDeltaReset? deltaControl;

        /// <summary>🚩 <i>Indicates whether the device manager has been initialized.</i></summary>
        private bool initialized;
        /// <summary>🚩 <i>Indicates whether the device manager has been disposed.</i></summary>
        private bool disposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📚 Gets the input devices currently owned by the manager.</summary>
        internal IReadOnlyList<IInputDeviceCycle> Devices => devices;
        /// <summary>🖱️ Gets the optional backend mouse delta reset control.</summary>
        internal IMouseDeltaReset? DeltaControl => deltaControl;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputDeviceManager"/> class.
        /// </summary>
        /// <param name="logger">
        ///     🖨️ <i>Logging instance used for device lifecycle diagnostics.</i>
        /// </param>
        /// <exception cref="ArgumentNullException">
        ///     💥 <i>Thrown when <paramref name="logger"/> is <see langword="null"/>.</i>
        /// </exception>
        public InputDeviceManager(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this.logger = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INITIALIZATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     <para>
        ///         The supplied collection becomes the device set used for
        ///         subsequent initialization, polling, and disposal.
        ///     </para>
        ///
        ///     <para>
        ///         If any device implements <see cref="IMouseDeltaReset"/>,
        ///         it will be automatically attached as the delta control.
        ///     </para>
        ///
        ///     <para>
        ///         ⚠️ Device attachment is only permitted before initialization.
        ///     </para>
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        ///     💥 <i>Thrown when <paramref name="deviceCycle"/> is <see langword="null"/>.</i>
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     💥 <i>Thrown when devices are attached after initialization.</i>
        /// </exception>
        public void Initialize(IInputState state)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            ArgumentNullException.ThrowIfNull(state);

            if (initialized)
                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Device is already initialized."
                );

            if (devices.Count == 0)
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    "No input devices configured. Input hardware is inactive."
                );

                initialized = true;
                return;
            }

            for (int i = 0; i < devices.Count; i++)
            {
                devices[i].Initialize();
                devices[i].RegisterEvents(state);
            }

            initialized = true;

            logger.Info(
                LogCategory,
                LogContext,
                $"{devices.Count} input device(s) initialized"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // POLLING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     Polling is skipped when the manager has not been initialized
        ///     or when no input devices are attached.
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        ///     💥 <i>Thrown when <paramref name="state"/> is <see langword="null"/>.</i>
        /// </exception>
        public void Poll(IInputState state)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            ArgumentNullException.ThrowIfNull(state);

            if (!initialized || devices.Count == 0)
                return;

            for (int i = 0; i < devices.Count; i++)
                devices[i].Poll(state);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DEVICE ATTACHMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     <para>
        ///         Each attached device is disposed through its own lifecycle contract.
        ///         Device-specific cleanup, including event unregistration, is performed by the device itself.
        ///     </para>
        ///
        ///     <para>
        ///         Individual device disposal failures are logged and do not prevent
        ///         the remaining attached devices from being disposed.
        ///     </para>
        ///
        ///     <para>
        ///         Repeated calls after disposal have no effect.
        ///     </para>
        /// </remarks>
        public void AttachDevices(IReadOnlyList<IInputDeviceCycle> deviceCycle)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            ArgumentNullException.ThrowIfNull(deviceCycle);

            if (initialized)
            {
                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Devices cannot be attached after initialization."
                );
            }

            devices = deviceCycle;

            // ═══ Auto-detect IMouseDeltaReset implementation
            deltaControl = devices.OfType<IMouseDeltaReset>().FirstOrDefault();

            logger.Info(
                LogCategory,
                LogContext,
                $"{devices.Count} input device(s) attached"
            );

            if (deltaControl is not null)
            {
                logger.Info(
                    LogCategory,
                    LogContext,
                    "Mouse delta control auto-attached"
                );
            }
            else
            {
                logger.Info(
                    LogCategory,
                    LogContext,
                    "No mouse delta control found — mouse delta reset unavailable"
                );
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DELTA CONTROL ATTACHMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     <para>
        ///         The supplied collection becomes the device set used for
        ///         subsequent initialization, polling, and disposal.
        ///     </para>
        ///
        ///     <para>
        ///         ⚠️ Device attachment is only permitted before initialization.
        ///     </para>
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        ///     💥 <i>Thrown when <paramref name="deviceCycle"/> is <see langword="null"/>.</i>
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     💥 <i>Thrown when devices are attached after initialization.</i>
        /// </exception>
        public void AttachDeltaControl(IMouseDeltaReset resetDelta)
        {
            ObjectDisposedException.ThrowIf(disposed, this);

            if (initialized)
            {
                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Delta control cannot be attached after initialization."
                );
            }

            deltaControl = resetDelta;

            logger.Info(
                LogCategory,
                LogContext,
                resetDelta is not null
                    ? "Mouse delta control attached"
                    : "Mouse delta control not available — skipped"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     <para>
        ///         The control provides the internal backend connection required
        ///         for mouse delta reset handling without exposing platform-specific
        ///         reset logic to external engine modules.
        ///     </para>
        ///
        ///     <para>
        ///         A <see langword="null"/> value indicates that mouse delta reset
        ///         functionality is not available for the current backend or platform.
        ///     </para>
        ///
        ///     <para>
        ///         ⚠️ Delta control attachment is only permitted before initialization.
        ///     </para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        ///     💥 <i>Thrown when the delta control is attached after initialization.</i>
        /// </exception>
        public void Dispose()
        {
            if (disposed)
                return;

            logger.Debug(
                LogCategory,
                LogContext,
                $"InputDevice disposing: {devices.Count} device(s)"
            );

            for (int i = 0; i < devices.Count; i++)
            {
                try
                {
                    devices[i].Dispose();
                }
                catch (Exception ex)
                {
                    logger.Error(
                        LogCategory,
                        LogContext,
                        "Input device dispose failed: ",
                        ex
                    );
                }
            }

            initialized = false;
            disposed = true;

            logger.Debug(
                LogCategory,
                LogContext,
                "InputDevice disposed"
            );
        }
    }
}
