using TKingEngine.API.Module.Window;

using TKingEngine.Modules.Window.Mode.Registry;
using TKingEngine.Modules.Window.Mode.Specification;
using TKingEngine.Modules.Window.State;

namespace TKingEngine.Modules.Window.Transition
{
    /// <summary>Deterministically orchestrates one window mode transition.</summary>
    /// <remarks>
    ///     The transition owns sequencing and commit rules, not native mode behavior,
    ///     graphics resources, or mode registration.
    /// </remarks>
    internal sealed class WindowTransition
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly WindowRuntimeState          _runtimeState;
        private readonly WindowBaseline              _baseline;
        private readonly WindowModeRegistry          _modeRegistry;
        private readonly IWindowTransitionDriver     _driver;
        private readonly Action?                     _captureBaseline;
        private readonly Action<WindowRuntimeState>? _committed;
        private readonly object                      _gate = new();

        private bool _isExecuting;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public WindowMode CurrentMode => _runtimeState.Mode;
        internal bool IsExecuting     => _isExecuting;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public WindowTransition(
            WindowRuntimeState          runtimeState,
            WindowBaseline              baseline,
            WindowModeRegistry          modeRegistry,
            IWindowTransitionDriver     driver,
            Action?                     captureBaseline = null,
            Action<WindowRuntimeState>? committed = null
            )
        {
            this._runtimeState    = runtimeState ?? throw new ArgumentNullException(nameof(runtimeState));
            this._baseline        = baseline     ?? throw new ArgumentNullException(nameof(baseline));
            this._modeRegistry    = modeRegistry ?? throw new ArgumentNullException(nameof(modeRegistry));
            this._driver          = driver       ?? throw new ArgumentNullException(nameof(driver));
            this._captureBaseline = captureBaseline;
            this._committed       = committed;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TRANSITION EXECUTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>Executes a mode transition and returns whether a change occurred.</summary>
        public bool Execute(WindowMode targetMode)
        {
            lock (_gate)
                return ExecuteCore(targetMode);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        private bool ExecuteCore(WindowMode targetMode)
        {
            WindowModeSpecification target = _modeRegistry.Get(targetMode);

            if (_runtimeState.Mode == target.Mode)
                return false;

            if (_isExecuting)
                throw new InvalidOperationException(
                    "A window mode transition is already executing for this window."
                    );

            _isExecuting = true;

            WindowMode currentMode = _runtimeState.Mode;

            WindowModeSpecification current = _modeRegistry.Get(currentMode);

            try
            {
                if (currentMode == WindowMode.Windowed)
                    _captureBaseline?.Invoke();

                _driver.Reset(current);
                _driver.RestoreBaseline(_baseline);
                _driver.Apply(target, _baseline);

                _runtimeState.UpdatePresentation(_runtimeState.Size, target.Mode);
                _committed?.Invoke(_runtimeState);

                return true;
            }

            catch (Exception transitionFailure)
            {
                try
                {
                    _driver.Restore(current, _baseline);
                }

                catch (Exception restoreFailure)
                {
                    throw new InvalidOperationException(
                        "The window mode transition failed and its previous state could not be restored.",
                        new AggregateException(transitionFailure, restoreFailure)
                        );
                }

                throw;
            }

            finally
            {
                _isExecuting = false;
            }
        }
    }
}
