using TKingEngine.Abstractions.Infrastructure.Cursor.Backend;
using TKingEngine.Abstractions.Infrastructure.Cursor.Backend.Devices;
using TKingEngine.Abstractions.Infrastructure.Logger;

using TKingEngine.Infrastructure.Cursor.API.SilkNet.Device;
using TKingEngine.Infrastructure.Cursor.Backend;
using TKingEngine.Infrastructure.Windowing.API.SilkNet.InputContext;

namespace TKingEngine.Infrastructure.Cursor.API.SilkNet
{
    internal sealed class SilkNetCursorBackend :
        ICursorBackend
    {
        // ════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════
        // ═══ 🧠 Console Logger
        private readonly        ILogger     logger;
        // ═══ 📦 Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Cursor;
        // ═══ 🧭 Logging Context
        private static readonly string      LogContext  = "SilkNetCursorBackend";

        // ═══ ⚙️ Deferred backend construction context
        private readonly CursorBackendContext context;

        // ═══ 🖱️ Lazily created cursor device
        private ICursorDevice? device;

        // ════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════
        public SilkNetCursorBackend(
            CursorBackendContext context,
            ILogger              logger
            )
        {
            this.context = context;
            this.logger  = logger;
        }

        // ════════════════════════════════════════════════════════════════
        // ICURSORBACKEND
        // ════════════════════════════════════════════════════════════════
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
                    ? silkContext.Native.Mice[0]
                    : null;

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
