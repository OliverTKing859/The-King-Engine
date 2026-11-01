using System;
using System.Collections.Generic;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Infrastructure.Input.Backend.Context;
using TKingEngine.Infrastructure.Input.Integration.SilkNet.Devices;
using TKingEngine.Internal.Input;
using TKingEngine.Internal.Input.Backend;
using TKingEngine.Internal.Input.Backend.Device;

namespace TKingEngine.Infrastructure.Input.Integration.SilkNet
{
    /// <summary>
    ///     🛠️ Concrete <b>Silk.NET input backend</b> responsible for deferred input initialization,
    ///     native input context creation, and access to configured input devices.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The backend stores the construction-time <see cref="InputBackendContext"/> and
    ///         defers native input resource creation until <see cref="Initialize"/> is invoked.
    ///     </para>
    ///
    ///     <para>
    ///         Once initialized, <see cref="GetDevices"/> creates the configured input devices
    ///         through the underlying <see cref="SilkNetInputContext"/>.
    ///     </para>
    ///
    ///     <para>
    ///         <b>Initialization order:</b>
    ///         <list type="number">
    ///             <item>
    ///                 <term><see cref="Initialize"/></term>
    ///                 <description>🟢 <i>Creates the native Silk.NET input context.</i></description>
    ///             </item>
    ///             <item>
    ///                 <term><see cref="GetDevices"/></term>
    ///                 <description>🏗️ <i>Creates the configured input devices from the initialized context.</i></description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///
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
        /// <summary>📦 <i>Input logging category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Input;
        /// <summary>🧭 <i>Logging context identifying this backend.</i></summary>
        private static readonly string      LogContext  = nameof(SilkNetInputBackend);

        /// <summary>📒 <i>Construction-time configuration and dependencies required by the input backend.</i></summary>
        private readonly InputBackendContext       _context;
        /// <summary>⚙️ <i>Deferred Silk.NET input context created during initialization.</i></summary>
        private          SilkNetInputContext?      _silkNetInputContext;
        /// <summary>🏭 <i>Factory responsible for creating the configured Silk.NET input devices.</i></summary>
        private readonly SilkNetInputDeviceFactory _silkNetInputdeviceFactory;


        /// <summary>🔒 <i>Guards against double-disposal.</i></summary>
        private bool _disposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="SilkNetInputBackend"/> class
        ///     with the context required for deferred input initialization.
        /// </summary>
        /// <remarks>
        ///     Native input resources are not created by the constructor.
        ///     They are allocated when <see cref="Initialize"/> is invoked.
        /// </remarks>
        /// <param name="logger">🖨️ <i>Engine diagnostic logger used during device creation.</i></param>
        /// <param name="context">📒 <i>Input backend context containing the window input context and device configuration.</i></param>
        public SilkNetInputBackend(
            InputBackendContext context,
            ILogger             logger
            )
        {
            ArgumentNullException.ThrowIfNull(context);

            this._context = context;

            _silkNetInputdeviceFactory = new SilkNetInputDeviceFactory(logger);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INPUT BACKEND
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public void Initialize()
        {
            _silkNetInputContext = new SilkNetInputContext(
                _context.WindowInputContext,
                _context.DeviceConfig
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public IReadOnlyList<IInputDeviceCycle> GetDevices()
        {
            if (_silkNetInputContext is null)
            {
                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} {nameof(SilkNetInputBackend)}.{nameof(Initialize)}() " +
                    $"must be called before {nameof(GetDevices)}()."
                );
            }

            return _silkNetInputdeviceFactory.CreateDevices(_silkNetInputContext);
        }

        // ════════════════════════════════════════════════════════════════════════════════════
        // DELTA CONTROL
        // ════════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        public IMouseDeltaReset? GetMouseResetDelta()
            => null;

        // ════════════════════════════════════════════════════════════════════════════════════
        // DISPOSAL
        // ════════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Releases the internal input context reference held by this backend.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         The native <see cref="SilkNetInputContext.Native"/> Silk.NET input context is owned
        ///         by the Window subsystem and is therefore <b>not disposed here</b>.
        ///     </para>
        ///     <para>
        ///         Calling <see cref="GetDevices"/> after disposal results in an
        ///         <see cref="InvalidOperationException"/>.
        ///     </para>
        /// </remarks>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;

            // ═══ The native Silk.NET IInputContext is owned by the Window subsystem.
            //     This backend only clears its reference — it does not dispose the native context.
            _silkNetInputContext = null;
        }
    }
}
