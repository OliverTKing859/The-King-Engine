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
        private readonly WindowRuntimeState          runtimeState;
        private readonly WindowBaseline              baseline;
        private readonly WindowModeRegistry          modeRegistry;
        private readonly IWindowTransitionDriver     driver;
        private readonly Action?                     captureBaseline;
        private readonly Action<WindowRuntimeState>? committed;
        private readonly object                      gate = new();

        private bool isExecuting;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public WindowTransition(
            WindowRuntimeState          runtimeState,
            WindowBaseline              baseline,
            WindowModeRegistry          modeRegistry,
            IWindowTransitionDriver     driver,
            Action?                     captureBaseline = null,
            Action<WindowRuntimeState>? committed = null)
        {
            this.runtimeState    = runtimeState ?? throw new ArgumentNullException(nameof(runtimeState));
            this.baseline        = baseline     ?? throw new ArgumentNullException(nameof(baseline));
            this.modeRegistry    = modeRegistry ?? throw new ArgumentNullException(nameof(modeRegistry));
            this.driver          = driver       ?? throw new ArgumentNullException(nameof(driver));
            this.captureBaseline = captureBaseline;
            this.committed       = committed;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // TRANSITION EXECUTION
        // ════════════════════════════════════════════════════════════════════════════════
        public WindowMode CurrentMode => runtimeState.Mode;
        internal bool IsExecuting     => isExecuting;

        /// <summary>Executes a mode transition and returns whether a change occurred.</summary>
        public bool Execute(WindowMode targetMode)
        {
            lock (gate)
            return ExecuteCore(targetMode);
        }

        private bool ExecuteCore(WindowMode targetMode)
        {
            WindowModeSpecification target = modeRegistry.Get(targetMode);

            if (runtimeState.Mode == target.Mode)
                return false;

            if (isExecuting)
                throw new InvalidOperationException("A window mode transition is already executing for this window.");

            isExecuting = true;

            WindowMode currentMode = runtimeState.Mode;

            WindowModeSpecification current = modeRegistry.Get(currentMode);

            try
            {
                if (currentMode == WindowMode.Windowed)
                    captureBaseline?.Invoke();

                driver.Reset(current);
                driver.RestoreBaseline(baseline);
                driver.Apply(target, baseline);

                runtimeState.UpdatePresentation(runtimeState.Size, target.Mode);
                committed?.Invoke(runtimeState);

                return true;
            }
            catch (Exception transitionFailure)
            {
                try
                {
                    driver.Restore(current, baseline);
                }
                catch (Exception restoreFailure)
                {
                    throw new InvalidOperationException(
                        "The window mode transition failed and its previous state could not be restored.",
                        new AggregateException(transitionFailure, restoreFailure));
                }

                throw;
            }
            finally
            {
                isExecuting = false;
            }
        }
    }
}
