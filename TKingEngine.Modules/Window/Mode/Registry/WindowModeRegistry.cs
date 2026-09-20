using TKingEngine.API.Module.Window;

using TKingEngine.Modules.Window.Mode.Specification;

namespace TKingEngine.Modules.Window.Mode.Registry
{
    /// <summary>Resolves public TKE mode identifiers to engine specifications.</summary>
    /// <remarks>
    ///     This registry owns only engine mode definitions. It does not create windows,
    ///     resolve backends, apply settings, or perform transitions.
    /// </remarks>
    internal sealed class WindowModeRegistry
    {
        internal static WindowModeRegistry Shared { get; } = new();

        private readonly IReadOnlyDictionary<WindowMode, WindowModeSpecification> specifications =
            new Dictionary<WindowMode, WindowModeSpecification>
            {
                [WindowMode.Windowed] = new WindowedSpecification(),
                [WindowMode.BorderlessWindowed] = new BorderlessWindowedSpecification(),
                [WindowMode.BorderlessFullscreen] = new BorderlessFullscreenSpecification(),
                [WindowMode.Fullscreen] = new FullscreenSpecification(),
                [WindowMode.ExclusiveFullscreen] = new ExclusiveFullscreenSpecification()
            };

        public IReadOnlyCollection<WindowModeSpecification> Specifications
            => specifications.Values.ToArray();

        public WindowModeSpecification Get(WindowMode mode)
            => specifications.TryGetValue(mode, out WindowModeSpecification? specification)
                ? specification
                : throw new NotSupportedException(
                    $"Window mode '{mode}' is not registered by the window engine.");

        public bool TryGet(WindowMode mode, out WindowModeSpecification? specification)
            => specifications.TryGetValue(mode, out specification);
    }
}
