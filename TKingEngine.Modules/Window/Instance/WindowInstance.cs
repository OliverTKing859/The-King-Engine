using TKingEngine.API.Module.Window;

using TKingEngine.Mathematics.Albredo.Vector2;

using TKingEngine.Internal.Window;
using TKingEngine.Internal.Window.Device;

using TKingEngine.Modules.Window.Facade;
using TKingEngine.Modules.Window.Mode.Registry;
using TKingEngine.Modules.Window.Mode.Specification;
using TKingEngine.Modules.Window.State;
using TKingEngine.Modules.Window.Transition;

namespace TKingEngine.Modules.Window.Instance
{
    /// <summary>Owns the engine state and technical resource of one window.</summary>
    internal sealed class WindowInstance : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly IWindowResource    _resource;
        private readonly Action             _loadedHandler;
        private readonly Action<Vec2I<int>> _resizedHandler;
        private readonly Action<bool>       _focusChangedHandler;
        private          WindowSnapshot     _snapshot;
        private          int                _disposeStarted;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public WindowId Id { get; }
        public IWindowContext Context => _resource.Context;
        internal IWindowDevice Device => _resource.Device;
        public WindowFacade Facade { get; }
        public IWindow Window => Facade;
        public WindowRuntimeState RuntimeState { get; }
        public WindowBaseline Baseline { get; }
        internal WindowSnapshot Snapshot => Volatile.Read(ref _snapshot);
        internal WindowTransition Transition { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public WindowInstance(
            IWindowResource             resource,
            WindowId                    id,
            Action<WindowRuntimeState>? presentationChanged = null
            )
        {
            this._resource       = resource ?? throw new ArgumentNullException(nameof(resource));
            Id                   = id;
            RuntimeState         = new WindowRuntimeState(resource.Device.ClientExtent, WindowMode.Windowed);
            Baseline             = new WindowBaseline(resource.Device.ClientExtent);
            _snapshot            = CaptureSnapshot();
            _loadedHandler       = CaptureInitialWindowedBaseline;
            _resizedHandler      = CaptureWindowedResize;
            _focusChangedHandler = _ => PublishSnapshot();
            resource.Device.Loaded += _loadedHandler;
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
                        resource.Device.IsResizable
                    );
                    PublishSnapshot();
                    presentationChanged?.Invoke(state);
                }
            );
            resource.Device.Resized += _resizedHandler;
            resource.Device.FocusChanged += _focusChangedHandler;
            Facade = new WindowFacade(() => Snapshot);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // WINDOW OPERATIONS
        // ════════════════════════════════════════════════════════════════════════════════
        internal void RequestMode(WindowMode mode) => Transition.Execute(mode);

        internal void RequestClose() => _resource.Device.Close();

        internal bool TryCenter() => _resource.Device.TryCenter();

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposeStarted, 1) != 0)
                return;

            _resource.Device.Loaded -= _loadedHandler;
            _resource.Device.Resized -= _resizedHandler;
            _resource.Device.FocusChanged -= _focusChangedHandler;
            _resource.Dispose();
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ════════════════════════════════════════════════════════════════════════════════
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
                _resource.Device.Position,
                _resource.Device.ClientExtent,
                RuntimeState.Mode,
                _resource.Device.IsResizable
            );

        private WindowSnapshot CaptureSnapshot()
            => new(
                _resource.Device.ClientExtent,
                RuntimeState.Mode,
                _resource.Device.IsFocused,
                _resource.Device.IsMinimized
            );

        private void PublishSnapshot()
            => Volatile.Write(ref _snapshot, CaptureSnapshot());

        private void CaptureCurrentWindowedBaseline()
            => Baseline.Capture(
                _resource.Device.Position,
                _resource.Device.ClientExtent,
                _resource.Device.IsResizable
            );

        private sealed class TechnicalTransitionDriver : IWindowTransitionDriver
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
}
