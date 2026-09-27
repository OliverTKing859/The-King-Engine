using TKingEngine.Modules.Window.Registry;

namespace TKingEngine.Modules.Window.Manager
{
    /// <summary>Owns the lifecycle of the Window instance registry.</summary>
    internal sealed class WindowManager : IWindowManager
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public IWindowRegistry Registry { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public WindowManager(IWindowRegistry registry)
        {
            Registry = registry ?? throw new ArgumentNullException(nameof(registry));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // WINDOW LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Dispose()
            => Registry.Dispose();
    }
}
