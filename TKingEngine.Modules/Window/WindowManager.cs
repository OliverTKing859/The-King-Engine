using TKingEngine.Abstractions.Core.Math;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Window.API;
using TKingEngine.Abstractions.Module.Window.Handle;
using TKingEngine.Abstractions.Module.Window.InputContext;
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
