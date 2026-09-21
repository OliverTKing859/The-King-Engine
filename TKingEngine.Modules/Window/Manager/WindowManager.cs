using TKingEngine.Modules.Window.Registry;

namespace TKingEngine.Modules.Window.Manager
{
    /// <summary>Owns the lifecycle of the Window instance registry.</summary>
    internal sealed class WindowManager : IWindowManager
    {
        public IWindowRegistry Registry { get; }

        public WindowManager(IWindowRegistry registry)
        {
            Registry = registry ?? throw new ArgumentNullException(nameof(registry));
        }

        public void Dispose() => Registry.Dispose();
    }
}
