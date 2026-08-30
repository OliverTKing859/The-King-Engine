using System;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Infrastructure.Cursor.API.SilkNet.Device;
using TKingEngine.Infrastructure.Cursor.Backend.Context;
using TKingEngine.Infrastructure.Window.API.SilkNet.InputContext;

using TKingEngine.Internal.Cursor.Backend;
using TKingEngine.Internal.Cursor.Device;

namespace TKingEngine.Infrastructure.Cursor.API.SilkNet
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
        private static readonly string      LogContext  = "SilkNetCursorBackend";

        /// <summary>🖱️ <i>Lazily instantiated cursor device representation.</i></summary>
        private          ICursorDevice?       device;
        /// <summary>🧱 <i>Deferred backend construction context holding runtime dependencies.</i></summary>
        private readonly CursorBackendContext context;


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

            this.context = context;
            this.logger  = logger;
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

            var inputContext = context.WindowContext.GetInput();

            // ═══ Resolve the native Silk.NET window input context.
            var silkContext = (SilkNetWindowInputContext)inputContext;

            // ═══ Resolve the first available mouse device.
            var mouse =
                silkContext.Native.Mice.Count > 0
                    ? silkContext.Native.Mice[0]
                    : null;

            // ═══ Create the platform cursor device.
            device = new SilkNetCursorDevice(mouse);

            logger.Debug(
                LogCategory,
                LogContext,
                $"SilkNetCursorDevice created " +
                $"(mouse: {(mouse is not null ? mouse.Name : "none")})"
            );

            return device;
        }
    }
}
