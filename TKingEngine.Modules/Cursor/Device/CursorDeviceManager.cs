using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Cursor.Modes;

using TKingEngine.Internal.Cursor.Device;

using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Cursor.Device
{
    /// <summary>
    ///     🧱 🛠️ Manages the active cursor device and forwards cursor control
    ///     operations to the attached device.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🛠️ The manager maintains a single <see cref="ICursorDevice"/> instance
    ///         as the currently attached cursor device.
    ///     </para>
    ///
    ///     <para>
    ///         📜 A cursor device can be attached through <see cref="AttachDevice"/>.
    ///         Only one device may be attached at a time.
    ///     </para>
    ///
    ///     <para>
    ///         🧭 Device-dependent cursor operations are delegated to the attached
    ///         device through the <see cref="ICursorDeviceControl"/> contract.
    ///     </para>
    ///
    ///     <para>
    ///         💥 Attaching a device when another device is already attached throws
    ///         an <see cref="InvalidOperationException"/>.
    ///     </para>
    ///
    ///     <para>
    ///         🧹 Disposing the manager releases its reference to the attached device.
    ///         Once disposed, device-dependent operations can no longer be performed.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="ICursorDeviceManager"/>
    ///         <seealso cref="ICursorDeviceControl"/>
    ///         <seealso cref="ICursorDevice"/>
    ///     </para>
    /// </remarks>
    internal class CursorDeviceManager :
        ICursorDeviceManager,
        ICursorDeviceControl,
        IDisposable
    {
        /// <summary>🖨️ <i>Console logger used for device manager resolution diagnostics.</i></summary>
        private readonly ILogger logger;
        /// <summary>📑 <i>Logging category assigned to cursor device manager resolution.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Cursor;
        /// <summary>🧭 <i>Logging context identifying the cursor device manager.</i></summary>
        private static readonly string LogContext = "Device";

        /// <summary>🛠️ <i>Currently attached cursor device.</i></summary>
        private ICursorDevice? device;
        /// <summary>🚩 <i>Indicates whether the manager has been disposed.</i></summary>
        private bool disposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="CursorDeviceManager"/> class
        ///     with a logging service and initial cursor device.
        /// </summary>
        /// <param name="logger">🖨️ <i>Logging instance used for cursor device lifecycle diagnostics.</i></param>
        /// <param name="device">🛠️ <i>Initial cursor device associated with the manager.</i></param>
        public CursorDeviceManager(
            ILogger       logger,
            ICursorDevice device
            )
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(device);

            this.logger = logger;
            this.device = device;
        }


        // ════════════════════════════════════════════════════════════════════════════════
        // DEVICE ATTACHMENT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 Attaches a cursor device to the manager.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         📜 The manager permits only one cursor device to be attached at a time.
        ///     </para>
        ///
        ///     <para>
        ///         💥 The operation fails if the manager is disposed or another cursor
        ///         device is already attached.
        ///     </para>
        /// </remarks>
        /// <param name="cursorDevice">
        ///     🛠️ <i>Cursor device implementation to attach.</i>
        /// </param>
        /// <exception cref="ObjectDisposedException">
        ///     💥 <i>Thrown when the manager has already been disposed.</i>
        /// </exception>
        /// <exception cref="ArgumentNullException">
        ///     💥 <i>Thrown when <paramref name="cursorDevice"/> is null.</i>
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     💥 <i>Thrown when a cursor device is already attached.</i>
        /// </exception>
        public void AttachDevice(ICursorDevice cursorDevice)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            ArgumentNullException.ThrowIfNull(cursorDevice);

            if (device is not null)
                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Cursor device is already attached."
                );

            device = cursorDevice;

            logger.Info(
                LogCategory,
                LogContext,
                "Cursor device attached"
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DEVICE ACCESS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🛡️ Gets the currently attached cursor device for
        ///     device-dependent operations.
        /// </summary>
        /// <returns>
        ///     🛠️ <i>The currently attached cursor device.</i>
        /// </returns>
        /// <exception cref="ObjectDisposedException">
        ///     💥 <i>Thrown when the manager has already been disposed.</i>
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     💥 <i>Thrown when no cursor device is attached.</i>
        /// </exception>
        private ICursorDevice GetAttachedDevice()
        {
            ObjectDisposedException.ThrowIf(disposed, this);

            return device
                ?? throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} No cursor device is attached."
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CURSOR MODE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public void SetMode(CursorMode cursorMode)
            => GetAttachedDevice().SetMode(cursorMode);

        // ════════════════════════════════════════════════════════════════════════════════
        // POSITION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public void ConstrainPosition(Vec2F<double> position)
            => GetAttachedDevice().ConstrainPosition(position);

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        /// <remarks>
        ///     Once disposed, the manager no longer retains the attached cursor device
        ///     and device-dependent operations cannot be performed. Releases
        ///     the attached cursor device reference and marks the manager as disposed.
        /// </remarks>
        public void Dispose()
        {
            if (disposed)
                return;

            logger.Debug(
                LogCategory,
                LogContext,
                "CursorDevice disposing"
            );

            device = null;

            disposed = true;

            logger.Debug(
                LogCategory,
                LogContext,
                "CursorDevice disposed"
            );
        }
    }
}
