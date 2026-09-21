using TKingEngine.API.Module.Window;
using TKingEngine.Internal.Window;
using TKingEngine.Internal.Window.Device;
using TKingEngine.Modules.Window.Facade;
using TKingEngine.Modules.Window.Mode.Registry;
using TKingEngine.Modules.Window.Mode.Specification;
using TKingEngine.Modules.Window.State;
using TKingEngine.Modules.Window.Transition;
using TKingEngine.Mathematics.Albredo.Vector2;

namespace TKingEngine.Modules.Window.Instance
{
    /// <summary>Owns the engine state and technical resource of one window.</summary>
    internal sealed class WindowInstance : IDisposable
    {
        private readonly IWindowResource resource;
        private readonly Action loadedHandler;

        public WindowId Id { get; }
        public IWindowContext Context => resource.Context;
        internal IWindowDevice Device => resource.Device;
        public WindowFacade Facade { get; }
        public IWindow Window => Facade;
        public WindowRuntimeState RuntimeState { get; }
        public WindowBaseline Baseline { get; }
        internal WindowTransition Transition { get; }

        public WindowInstance(
            IWindowResource resource,
            WindowId id,
            Action<WindowRuntimeState>? presentationChanged = null)
        {
            this.resource = resource ?? throw new ArgumentNullException(nameof(resource));
            Id = id;
            RuntimeState = new WindowRuntimeState(resource.Device.ClientExtent, WindowMode.Windowed);
            Baseline = new WindowBaseline(resource.Device.ClientExtent);
            loadedHandler = CaptureInitialWindowedBaseline;
            resource.Device.Loaded += loadedHandler;
            Transition = new WindowTransition(
                RuntimeState,
                Baseline,
                WindowModeRegistry.Shared,
                new TechnicalTransitionDriver(resource.Device),
                presentationChanged);
            Facade = new WindowFacade(
                () => resource.Device.ClientExtent,
                () => RuntimeState.Mode,
                () => resource.Device.IsFocused,
                () => resource.Device.IsMinimized);
        }

        internal void RequestMode(WindowMode mode) => Transition.Execute(mode);

        internal void RequestClose() => resource.Device.Close();

        internal bool TryCenter() => resource.Device.TryCenter();

        public void Dispose()
        {
            resource.Device.Loaded -= loadedHandler;
            resource.Dispose();
        }

        private void CaptureInitialWindowedBaseline()
        {
            Vec2I<int> clientExtent = resource.Device.ClientExtent;
            RuntimeState.UpdatePresentation(clientExtent, RuntimeState.Mode);
            if (RuntimeState.Mode == WindowMode.Windowed)
                Baseline.Capture(clientExtent);
        }

        private sealed class TechnicalTransitionDriver : IWindowTransitionDriver
        {
            private readonly IWindowDevice device;

            public TechnicalTransitionDriver(IWindowDevice device)
            {
                this.device = device ?? throw new ArgumentNullException(nameof(device));
            }

            public void Reset(WindowModeSpecification current)
            {
                device.SetFullscreen(false);
                device.SetDecorated(true);
                device.SetResizable(true);
            }

            public void RestoreBaseline(WindowBaseline baseline)
                => device.RestoreWindowedSize(baseline.Size);

            public void Apply(WindowModeSpecification target, WindowBaseline baseline)
            {
                device.SetResizable(target.AllowsUserResize);
                // Apply the final decoration state last because native resizable/style
                // operations may otherwise overwrite borderless presentation.
                device.SetDecorated(!target.RequiresBorderlessPresentation);

                if (target.UsesMonitorBounds)
                    device.SetMonitorBounds();

                device.SetFullscreen(target.RequiresFullscreenWindow);

                if (target.Mode is WindowMode.Windowed or WindowMode.BorderlessWindowed)
                    device.TryCenter();
            }

            public void Restore(WindowModeSpecification mode, WindowBaseline baseline)
            {
                device.SetFullscreen(false);
                device.SetDecorated(true);
                device.SetResizable(true);
                device.RestoreWindowedSize(baseline.Size);
            }
        }
    }
}
