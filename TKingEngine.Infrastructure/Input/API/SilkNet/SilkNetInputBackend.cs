using System;
using System.Collections.Generic;

using TKingEngine.Abstractions.Infrastructure.Input.Backend;
using TKingEngine.Abstractions.Infrastructure.Input.Backend.Devices;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Input.API;
using TKingEngine.Infrastructure.Input.Backend;

namespace TKingEngine.Infrastructure.Input.API.SilkNet
{
    /// <summary>
    ///     ⚙️ Silk.NET implementation of <see cref="IInputBackend"/>.
    ///     Bridges the engine-agnostic backend contract to the
    ///     Silk.NET subsystem encapsulated by <see cref="SilkNetInputContext"/>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         All Silk.NET initialization is deferred to <see cref="Initialize"/>.
    ///         The constructor only stores construction-time dependencies.
    ///     </para>
    ///
    ///     <para>
    ///         Layer: <c>TKingEngine.Infrastructure</c> (Silk.NET integration seam)
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetInputBackend :
        IInputBackend
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Input;
        // ═══ Logging Context
        private static readonly string      LogContext  = "SilkNetInputBackend";

        // ═══ Construction-time context — stored for deferred SNInputContext creation
        private readonly InputBackendContext context;
        // ═══ Created during Initialize() — null before that point
        private SilkNetInputContext? silkNetInputContext;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Stores construction-time context.
        ///     No input resources are allocated here.
        ///     Call <see cref="Initialize"/> to build the Silk.NET subsystem.
        /// </summary>
        public SilkNetInputBackend(
            InputBackendContext context,
            ILogger             logger
            )
        {
            this.context = context;
            this.logger  = logger;
        }

        // ════════════════════════════════════════════════════════════
        // INPUT BACKEND
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Initialize()
        {
            silkNetInputContext = new SilkNetInputContext(
                context.WindowInputContext,
                context.DeviceConfig,
                context.Logger
            );
        }

        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IReadOnlyList<IInputDevice> GetDevices()
        {
            if (silkNetInputContext is null)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"{nameof(SilkNetInputBackend)}.{nameof(Initialize)}() " +
                    $"must be called before {nameof(GetDevices)}()."
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} {nameof(SilkNetInputBackend)}.{nameof(Initialize)}() " +
                    $"must be called before {nameof(GetDevices)}()."
                );
            }

            return silkNetInputContext.CreateDevices();
        }

        // ════════════════════════════════════════════════════════════════
        // DELTA CONTROL
        // ════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IInputMouseDeltaResetControl? GetMouseDeltaControl()
        {
            if (silkNetInputContext is null)
            {
                logger.Warn(
                    LogCategory,
                    LogContext,
                    $"{nameof(GetMouseDeltaControl)}() called before {nameof(GetDevices)}(). " +
                    $"Returning null."
                );

                return null;
            }

            return silkNetInputContext.GetMouseDeltaControl();
        }
    }
}
