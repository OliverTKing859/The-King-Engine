using TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Abstractions.Module.Input.Device;

using TKingEngine.Modules.Input.Manager;
using TKingEngine.Modules.Input.State;

namespace TKingEngine.Modules.Input.Device
{
    /// <summary>
    ///     🎮 <b>Input device lifecycle manager</b> responsible for owning,
    ///     configuring, initializing, polling, and disposing active input devices.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         <see cref="InputDevice"/> isolates hardware device lifecycle
    ///         management from the input runtime pipeline.
    ///     </para>
    ///     <para>
    ///         Concrete devices are supplied during the module activation phase
    ///         after the backend has resolved the available hardware.
    ///     </para>
    /// </remarks>
    public sealed class InputDevice :
        IInputDevice,
        IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly ILogger logger;
        /// <summary>📑 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string LogContext = "Device";

        /// <summary>📚 <i>Input devices owned by this manager.</i></summary>
        private IReadOnlyList<IInputDeviceBackend> devices = [];
        /// <summary>🖱️ <i>Optional backend mouse delta reset control.</i></summary>
        private IInputMouseReset?      deltaControl;

        /// <summary>🚩 <i>Indicates whether the device manager has been initialized.</i></summary>
        private bool initialized;
        /// <summary>🚩 <i>Indicates whether the device manager has been disposed.</i></summary>
        private bool disposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     📚 Gets the input devices currently owned by this manager.
        /// </summary>
        internal IReadOnlyList<IInputDeviceBackend> Devices => devices;
        /// <summary>
        ///     🖱️ Gets the optional backend mouse delta reset control.
        /// </summary>
        internal IInputMouseReset? DeltaControl => deltaControl;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="InputDeviceManager"/> class.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logging instance used for device lifecycle diagnostics.</i></param>
        public InputDevice(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            this.logger = logger;
        }
        
        // ════════════════════════════════════════════════════════════════════════════════
        // INITIALIZATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🟢 Initializes all owned input devices and registers their
        ///     state event handlers.
        /// </summary>
        /// <param name="state">
        ///     📦 <i>Input state container receiving device state events.</i>
        /// </param>
        /// <exception cref="InvalidOperationException">
        ///     💥 <i>Thrown when the device manager has already been initialized.</i>
        /// </exception>
        internal void Initialize(InputState state)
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
        /// <summary>
        ///     🔄 Polls all owned input devices and writes their current state
        ///     into the supplied input state container.
        /// </summary>
        /// <param name="state">📦 <i>Input state receiving the polled device data.</i></param>
        public void Poll(InputState state)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            ArgumentNullException.ThrowIfNull(state);

            if (!initialized || devices.Count == 0)
                return;

            for (int i = 0; i < devices.Count; i++)
                devices[i].Poll(state);
        }


        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Unregisters events and disposes all owned input devices.
        /// </summary>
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
                    if (initialized)
                        devices[i].UnregisterEvents();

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

        // ════════════════════════════════════════════════════════════════════════════════
        // DEVICE ATTACHMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        /// <remarks>
        ///     Must be called during module activation before initialization.
        ///     Existing device references are replaced.
        /// </remarks>
        /// <param name="inputDeviceBackend">📚 <i>Concrete input devices supplied by the backend.</i></param>
        public void AttachDevices(IReadOnlyList<IInputDeviceBackend> inputDeviceBackend)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            ArgumentNullException.ThrowIfNull(inputDeviceBackend);

            if (initialized)
            {
                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Devices cannot be attached after initialization."
                );
            }

            devices = inputDeviceBackend;

            logger.Info(
                LogCategory,
                LogContext,
                $"{devices.Count} input device(s) attached"
            );
        }
        
        // ════════════════════════════════════════════════════════════════════════════════
        // DELTA CONTROL ATTACHMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        /// <remarks>
        ///     <para>
        ///         Internal backend wiring is managed entirely by <see cref="InputManager"/> without exposing
        ///         platform-specific reset logic to external engine modules.
        ///     </para>
        ///     <para>
        ///         If the current platform or backend does not support delta resetting, this method acts as a safe no-op.
        ///     </para>
        /// </remarks>
        /// <param name="control">🖱️ <i>Backend-provided mouse delta reset control.</i></param>
        public void AttachDeltaControl(IInputMouseReset? control)
        {
            ObjectDisposedException.ThrowIf(disposed, this);

            if (initialized)
            {
                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Delta control cannot be attached after initialization."
                );
            }

            deltaControl = control;

            logger.Info(
                LogCategory,
                LogContext,
                control is not null
                    ? "Mouse delta control attached"
                    : "Mouse delta control not available — skipped"
            );
        }
    }
}
