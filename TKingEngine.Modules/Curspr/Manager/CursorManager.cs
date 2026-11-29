using TKingEngine.Modules.Cursor.Device;
using TKingEngine.Modules.Cursor.State;

namespace TKingEngine.Modules.Cursor.Manager
{
    /// <summary>
    ///     🧠 Manages cursor processing within the engine lifecycle and delegates
    ///     cursor confinement and device disposal to the corresponding cursor systems.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🔄 During the <see cref="PreTick"/> phase, the manager applies the
    ///         current cursor confinement state through <see cref="ICursorState.ApplyConfinement"/>.
    ///     </para>
    ///
    ///     <para>
    ///         🩷 The manager participates in the engine lifecycle through
    ///         <see cref="IPreTickable"/> and <see cref="IDisposable"/>.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="ICursorState"/>
    ///         <seealso cref="ICursorDeviceManager"/>
    ///         <seealso cref="ICursorManager"/>
    ///     </para>
    /// </remarks>
    internal sealed class CursorManager : ICursorManager
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Cursor state used for operational cursor processing.</i></summary>
        private readonly ICursorState         _state;
        /// <summary>🧠 <i>Cursor device manager responsible for cursor device disposal.</i></summary>
        private readonly ICursorDeviceManager _deviceManager;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Creates a new instance of the <see cref="CursorManager"/> with the
        ///     required cursor state and device management dependencies.
        /// </summary>
        /// <param name="state">📦 <i>Cursor state used for cursor confinement processing.</i></param>
        /// <param name="deviceManager">🧠 <i>Cursor device manager whose resources are disposed with the manager.</i></param>
        public CursorManager(
            ICursorState         state,
            ICursorDeviceManager deviceManager
            )
        {
            ArgumentNullException.ThrowIfNull(state);
            ArgumentNullException.ThrowIfNull(deviceManager);

            this._state         = state;
            this._deviceManager = deviceManager;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PRETICK
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        /// <remarks>
        ///     <para>
        ///         🔄 Applies the current cursor confinement state during the
        ///         engine's <see cref="PreTick"/> phase.
        ///     </para>
        ///
        ///     <para>
        ///         ⌛ The supplied delta time is not used because cursor confinement
        ///         does not depend on elapsed frame time.
        ///     </para>
        /// </remarks>
        /// <param name="delta">⌛ <i>The elapsed frame time delta in seconds.</i></param>
        public void PreTick(double delta)
            => _state.ApplyConfinement();

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc/>
        /// <remarks>
        ///     🧹 Disposes the associated cursor device manager and its owned resources.
        /// </remarks>
        public void Dispose()
            => _deviceManager.Dispose();
    }
}
