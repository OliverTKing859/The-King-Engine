using TKingEngine.API.Module.Input;
using TKingEngine.API.Module.Window;

using TKingEngine.Internal.Core.Lifecycle.Cycles;

namespace TKingEngine.Modules.Input
{
    /// <summary>
    ///     Resets the mouse delta control whenever the window mode changes.
    /// </summary>
    internal sealed class WindowModeDeltaControl : IPreTickable
    {
        private readonly IWindow            _window;
        private readonly IMouseDeltaControl _deltaControl;
        private          WindowMode         _lastMode;

        public WindowModeDeltaControl(IWindow window, IInput input)
        {
            _window       = window ?? throw new ArgumentNullException(nameof(window));
            _deltaControl = input;
            _lastMode     = _window.Mode;
        }

        public void PreTick(double preDeltaTime)
        {
            if (_window.Mode == _lastMode)
                return;

            _lastMode = _window.Mode;
            _deltaControl.MouseDeltaControl();
        }
    }
}