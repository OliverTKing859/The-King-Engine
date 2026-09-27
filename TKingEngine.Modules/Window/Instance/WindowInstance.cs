using TKingEngine.API.Module.Window;
using System.Threading;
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
        private readonly Action<Vec2I<int>> resizedHandler;
        private readonly Action<bool> focusChangedHandler;
        private WindowSnapshot snapshot;
        private int disposeStarted;

        public WindowId Id { get; }
        public IWindowContext Context => resource.Context;
        internal IWindowDevice Device => resource.Device;
        public WindowFacade Facade { get; }
        public IWindow Window => Facade;
        public WindowRuntimeState RuntimeState { get; }
        public WindowBaseline Baseline { get; }
        internal WindowSnapshot Snapshot => Volatile.Read(ref snapshot);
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
            snapshot = CaptureSnapshot();
            loadedHandler = CaptureInitialWindowedBaseline;
            resizedHandler = CaptureWindowedResize;
            focusChangedHandler = _ => PublishSnapshot();
            resource.Device.Loaded += loadedHandler;
            Transition = new WindowTransition(
                RuntimeState,
                Baseline,
                WindowModeRegistry.Shared,
                new TechnicalTransitionDriver(resource.Device),
                CaptureCurrentWindowedBaseline,
                state =>
                {
                    state.UpdatePresentation(
                        resource.Device.Position,
                        resource.Device.ClientExtent,
                        state.Mode,
                        resource.Device.IsResizable);
                    PublishSnapshot();
                    presentationChanged?.Invoke(state);
                });
            resource.Device.Resized += resizedHandler;
            resource.Device.FocusChanged += focusChangedHandler;
            Facade = new WindowFacade(() => Snapshot);
        }

        internal void RequestMode(WindowMode mode) => Transition.Execute(mode);

        internal void RequestClose() => resource.Device.Close();

        internal bool TryCenter() => resource.Device.TryCenter();

        public void Dispose()
        {
            if (Interlocked.Exchange(ref disposeStarted, 1) != 0)
                return;

            resource.Device.Loaded -= loadedHandler;
            resource.Device.Resized -= resizedHandler;
            resource.Device.FocusChanged -= focusChangedHandler;
            resource.Dispose();
        }

        private void CaptureInitialWindowedBaseline()
        {
            UpdateRuntimePresentation();
            if (RuntimeState.Mode == WindowMode.Windowed)
                CaptureCurrentWindowedBaseline();
            PublishSnapshot();
        }

        private void CaptureWindowedResize(Vec2I<int> _)
        {
            PublishSnapshot();

            if (Transition.IsExecuting || RuntimeState.Mode != WindowMode.Windowed)
                return;

            UpdateRuntimePresentation();
            CaptureCurrentWindowedBaseline();
        }

        private void UpdateRuntimePresentation()
            => RuntimeState.UpdatePresentation(
                resource.Device.Position,
                resource.Device.ClientExtent,
                RuntimeState.Mode,
                resource.Device.IsResizable);

        private WindowSnapshot CaptureSnapshot()
            => new(
                resource.Device.ClientExtent,
                RuntimeState.Mode,
                resource.Device.IsFocused,
                resource.Device.IsMinimized);

        private void PublishSnapshot()
            => Volatile.Write(ref snapshot, CaptureSnapshot());

        private void CaptureCurrentWindowedBaseline()
            => Baseline.Capture(
                resource.Device.Position,
                resource.Device.ClientExtent,
                resource.Device.IsResizable);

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
            {
                device.SetResizable(baseline.Resizable);
                device.RestoreWindowedBounds(baseline.Position, baseline.Size);
            }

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
                device.SetResizable(mode.AllowsUserResize);
                device.SetDecorated(!mode.RequiresBorderlessPresentation);

                if (mode.UsesMonitorBounds)
                    device.SetMonitorBounds();

                device.SetFullscreen(mode.RequiresFullscreenWindow);

                if (!mode.RequiresFullscreenWindow)
                {
                    device.SetResizable(baseline.Resizable);
                    device.RestoreWindowedBounds(baseline.Position, baseline.Size);
                }
            }
        }
    }
}
