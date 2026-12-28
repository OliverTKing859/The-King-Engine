using TKingEngine.API.Module.Window;

using TKingEngine.Internal.Window.Device;

using TKingEngine.Modules.Window.Mode.Specification;
using TKingEngine.Modules.Window.State;
using TKingEngine.Modules.Window.Transition;

namespace TKingEngine.Modules.Window.Instance
{
    /// <summary>
    ///     Applies, restores and resets the technical window-mode transitions of one window.
    /// </summary>
    internal sealed class TechnicalTransitionDriver : IWindowTransitionDriver
    {
        private readonly IWindowDevice _device;

        public TechnicalTransitionDriver(IWindowDevice device)
        {
            this._device = device ?? throw new ArgumentNullException(nameof(device));
        }

        public void Reset(WindowModeSpecification current)
        {
            _device.SetFullscreen(false);
            _device.SetDecorated(true);
            _device.SetResizable(true);
        }

        public void RestoreBaseline(WindowBaseline baseline)
        {
            _device.SetResizable(baseline.Resizable);
            _device.RestoreWindowedBounds(baseline.Position, baseline.Size);
        }

        public void Apply(WindowModeSpecification target, WindowBaseline baseline)
        {
            _device.SetResizable(target.AllowsUserResize);
            // ═══ Apply the final decoration state last because native resizable/style
            // ═══ operations may otherwise overwrite borderless presentation.
            _device.SetDecorated(!target.RequiresBorderlessPresentation);

            if (target.UsesMonitorBounds)
                _device.SetMonitorBounds();

            _device.SetFullscreen(target.RequiresFullscreenWindow);

            if (target.Mode is WindowMode.Windowed or WindowMode.BorderlessWindowed)
                _device.TryCenter();
        }

        public void Restore(WindowModeSpecification mode, WindowBaseline baseline)
        {
            _device.SetResizable(mode.AllowsUserResize);
            _device.SetDecorated(!mode.RequiresBorderlessPresentation);

            if (mode.UsesMonitorBounds)
                _device.SetMonitorBounds();

            _device.SetFullscreen(mode.RequiresFullscreenWindow);

            if (!mode.RequiresFullscreenWindow)
            {
                _device.SetResizable(baseline.Resizable);
                _device.RestoreWindowedBounds(baseline.Position, baseline.Size);
            }
        }
    }
}