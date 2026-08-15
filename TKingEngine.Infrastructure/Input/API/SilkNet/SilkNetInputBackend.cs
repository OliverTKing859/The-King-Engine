using Microsoft.DotNet.PlatformAbstractions;
using Silk.NET.OpenAL;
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
    ///     🛠️ Concrete <b>Silk.NET implementation of IInputBackend responsible for deferred initialization,
    ///     native input context creation, and access to platform - specific input devices.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Serves as an infrastructure integration seam, deferring all native resource allocation
    ///         and Silk.NET initialization to <see cref="Initialize"/>. Construction-time parameters are stored
    ///         internally until activation.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="SilkNetInputContext"/>
    ///         <seealso cref="InputBackendContext"/>
    ///     </para>
    /// </remarks>
    internal sealed class SilkNetInputBackend : IInputBackend
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string      LogContext  = "SilkNetInputBackend";

        /// <summary>📒 <i>Construction-time input backend context configuration.</i></summary>
        private readonly InputBackendContext context;
        /// <summary>⚙️ <i>Lazy-initialized native Silk.NET input context wrapper.</i></summary>
        private SilkNetInputContext? silkNetInputContext;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetInputBackend"/> class
        ///     storing deferred context parameters.
        /// </summary>
        /// <remarks>
        ///     No hardware devices or native Silk.NET API handles are allocated inside this constructor.
        /// </remarks>
        /// <param name="context">📒 <i>Context containing window input context and device configuration settings.</i></param>
        /// <param name="logger">🖨️ <i>Engine diagnostic logger instance.</i></param>
        public SilkNetInputBackend(
            InputBackendContext context,
            ILogger             logger
            )
        {
            this.context = context;
            this.logger  = logger;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INPUT BACKEND
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Initialize()
        {
            silkNetInputContext = new SilkNetInputContext(
                context.WindowInputContext,
                context.DeviceConfig,
                context.Logger
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public IReadOnlyList<IInputDeviceBackend> GetDevices()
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

        // ════════════════════════════════════════════════════════════════════════════════════
        // DELTA CONTROL
        // ════════════════════════════════════════════════════════════════════════════════════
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
