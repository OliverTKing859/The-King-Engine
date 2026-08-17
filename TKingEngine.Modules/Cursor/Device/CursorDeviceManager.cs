using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Cursor.Modes;
using TKingEngine.Internal.Cursor.Device;
using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Cursor.Device
{
    internal class CursorDeviceManager : ICursorDeviceControl, IDisposable
    {
        /// <summary>🖨️ <i>Console logger.</i></summary>
        private readonly ILogger logger;
        /// <summary>📑 <i>Logging category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Cursor;
        /// <summary>🧭 <i>Logging context.</i></summary>
        private static readonly string LogContext = "Device";

        /// <summary>🛠️ <i>Currently attached platform cursor device.</i></summary>
        private ICursorDevice device;
        /// <summary>🚩 <i>Indicates whether the manager has been disposed.</i></summary>
        private bool disposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🛠️ Gets the currently attached cursor device.
        /// </summary>
        internal ICursorDevice Device => device;
        /// <summary>
        ///     🚩 Gets whether a cursor device is currently attached.
        /// </summary>
        internal bool IsAttached => device is not null;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the
        ///     <see cref="CursorDeviceManager"/> class.
        /// </summary>
        /// <param name="logger">
        ///     🖨️ <i>Logging instance used for cursor device lifecycle diagnostics.</i>
        /// </param>
        public CursorDeviceManager(
            ILogger       logger,
            ICursorDevice device
            )
        {
            ArgumentNullException.ThrowIfNull(logger);

            this.logger = logger;
            this.device = device;
        }


        // ════════════════════════════════════════════════════════════════════════════════
        // DEVICE ATTACHMENT
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     🔗 Attaches the concrete cursor device supplied by the resolved backend.
        /// </summary>
        /// <param name="cursorDevice">
        ///     🛠️ <i>Platform-specific cursor device implementation.</i>
        /// </param>
        /// <exception cref="ObjectDisposedException">
        ///     💥 <i>Thrown when the manager has already been disposed.</i>
        /// </exception>
        /// <exception cref="ArgumentNullException">
        ///     💥 <i>Thrown when the supplied device is null.</i>
        /// </exception>
        public void AttachDevice(ICursorDevice cursorDevice)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            ArgumentNullException.ThrowIfNull(cursorDevice);

            if (device is not null)
            {
                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Cursor device is already attached."
                );
            }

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
        ///     🛡️ Gets the currently attached device or throws when activation
        ///     has not supplied one yet.
        /// </summary>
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

        /// <inheritdoc />
        public void SetMode(CursorMode cursorMode)
            => GetAttachedDevice().SetMode(cursorMode);

        // ════════════════════════════════════════════════════════════════════════════════
        // POSITION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void ConstrainPosition(Vec2F<double> position)
            => GetAttachedDevice().ConstrainPosition(position);

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     🧹 Releases the attached cursor device reference.
        /// </summary>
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
