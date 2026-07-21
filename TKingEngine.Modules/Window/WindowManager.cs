using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Modules.Window.Facade;

namespace TKingEngine.Modules.Window
{
    /// <summary>
    ///     Coordinates the runtime behaviour of the window subsystem.
    /// </summary>
    public sealed class WindowManager
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        private readonly ILogger      logger;

        private readonly WindowFacade window;

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public WindowManager(
            ILogger      logger,
            WindowFacade window
            )
        {
            this.logger = logger;
            this.window = window;
        }
    }
}
