using TKingEngine.Abstractions.Infrastructure.Cursor.Backend;
using TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Devices;
using TKingEngine.Abstractions.Infrastructure.Logger;

using TKingEngine.Infrastructure.Cursor.API.SilkNet.Device;
using TKingEngine.Infrastructure.Cursor.Backend;
using TKingEngine.Infrastructure.Windowing.API.SilkNet.InputContext;

namespace TKingEngine.Infrastructure.Cursor.API.SilkNet
{
    /// <summary>
    ///     🛠️ Silk.NET implementation of <see cref="ICursorBackend"/> using lazy initialization for its cursor device.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         📄 This backend defers the creation of the underlying until the first access to <see cref="ICursorDevice"/>.
    ///         This ensures that window input contexts and delta controls are fully initialized and active prior to binding hardware input devices.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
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
        private ICursorDevice?                device;
        /// <summary>🧱 <i>Deferred backend construction context holding runtime dependencies.</i></summary>
        private readonly CursorBackendContext context;


        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetCursorBackend"/> class with required backend context and logging services.
        /// </summary>
        /// <param name="context">🧱 <i>Backend context carrying deferred window and input dependencies.</i></param>
        /// <param name="logger">🖨️ <i>Logger instance used for diagnostic messaging during lazy device instantiation.</i></param>
        public SilkNetCursorBackend(
            CursorBackendContext context,
            ILogger              logger
            )
        {
            this.context = context;
            this.logger  = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // ICURSORBACKEND
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public ICursorDevice Device
        {
            get
            {
                if (device is not null)
                    return device;

                // ═══ Resolve window input context (deferred — window is now open)
                var silkContext = (SilkNetWindowInputContext)context.InputContext;
                var mouse       = silkContext.Native.Mice.Count > 0
                    ? silkContext.Native.Mice[0] : null;

                // ═══ Resolve delta control (deferred — InputModule.Activate ran first)
                var deltaControl = context.DeltaControl;

                device = new SilkNetCursorDevice(
                    mouse,
                    deltaControl
                );

                logger.Debug(
                    LogCategory,
                    LogContext,
                    $"SilkNetCursorDevice created (mouse: {(mouse is not null ? mouse.Name : "none")})"
                );

                return device;
            }
        }
    }
}
