using System;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Infrastructure.Cursor.Backend.Context;
using TKingEngine.Infrastructure.Cursor.Integration.SilkNet.Device;
using TKingEngine.Internal.Cursor.Backend;
using TKingEngine.Internal.Cursor.Device;

namespace TKingEngine.Infrastructure.Cursor.Integration.SilkNet
{
    /// <summary>
    ///     🛠️ Silk.NET implementation of the <see cref="ICursorBackend"/> interface
    ///     responsible for providing the cursor device.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🖱️ The backend creates the <see cref="SilkNetCursorDevice"/> lazily when
    ///         <see cref="GetDevice"/> is first called.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 The required window input context is resolved from the supplied
    ///         <see cref="CursorBackendContext"/> before the native Silk.NET mouse
    ///         device is obtained.
    ///     </para>
    ///
    ///     <para>
    ///         📦 Once created, the cursor device is retained and returned for
    ///         subsequent calls to <see cref="GetDevice"/>.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="ICursorBackend"/>
    ///         <seealso cref="ICursorDevice"/>
    ///         <seealso cref="SilkNetCursorDevice"/>
    ///         <seealso cref="CursorBackendContext"/>
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetCursorBackend : ICursorBackend
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Cursor;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = nameof(SilkNetCursorBackend);

        /// <summary>🖱️ <i>Lazily instantiated cursor device representation.</i></summary>
        private          ICursorDevice?       device;
        
        /// <summary>🧱 <i>Silk.NET-specific cursor runtime context.</i></summary>
        private readonly SilkNetCursorContext silkNetContext;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetCursorBackend"/> class
        ///     with the required backend context and logging service.
        /// </summary>
        /// <param name="context">🧱 <i>Backend context providing access to the window input context.</i></param>
        /// <param name="logger">🖨️ <i>Logger used for diagnostic messages during cursor device creation.</i></param>
        public SilkNetCursorBackend(
            CursorBackendContext context,
            ILogger              logger
            )
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(logger);

            this.logger  = logger;

            silkNetContext = new SilkNetCursorContext(context.WindowContext);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ICURSORBACKEND
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc /> 
        public bool SupportsNativeConfinement
            => false;

        /// <inheritdoc />
        public ICursorDevice GetDevice()
        {
            // ═══ Return already-created device.
            if (device is not null)
                return device;

            // ═══ Create the platform cursor device.
            device = new SilkNetCursorDevice(silkNetContext.Mouse);

            if (silkNetContext.Mouse is null)
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    "No hardware mouse detected. Cursor commands will be ignored."
                );
            }
            else
            {
                logger.Debug(
                    LogCategory,
                    LogContext,
                    $"SilkNetCursorDevice created (mouse: {silkNetContext.Mouse.Name})"
                );
            }

            return device;
        }
    }
}
