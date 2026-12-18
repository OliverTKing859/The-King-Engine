using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Level;

using TKingEngine.Infrastructure.Logger.Console;

namespace TKingEngine.Root.Logging
{
    /// <summary>Creates the default logger used by the public engine igniter.</summary>
    public static class EngineLoggingFactory
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>Creates the development logger and applies the engine's default categories.</summary>
        public static ILogger CreateDevelopmentLogger()
        {
            var logger = new ConsoleLogger();

            logger.MinimumLevel = LogLevel.Debug;

            // ════════════════════════════════════════════════════════════════════════════════
            // DEBUG
            // ════════════════════════════════════════════════════════════════════════════════
            // ═══ Engine
            logger.DisableCategory("core", LogLevel.Debug);
            logger.DisableCategory("root", LogLevel.Debug);

            // ═══ Module
            logger.DisableCategory("input", LogLevel.Debug);
            logger.DisableCategory("cursor", LogLevel.Debug);
            logger.DisableCategory("window", LogLevel.Debug);
            logger.DisableCategory("render", LogLevel.Debug);

            // ═══ Infrastructure
            logger.DisableCategory("vulkan", LogLevel.Debug);
            logger.DisableCategory("backend", LogLevel.Debug);

            // ═══ Graphic


            // ═══ Game
            logger.DisableCategory("game", LogLevel.Debug);

            // ════════════════════════════════════════════════════════════════════════════════
            // INFO
            // ════════════════════════════════════════════════════════════════════════════════
            // ═══ Engine
            //logger.DisableCategory("core", LogLevel.Info);
            //logger.DisableCategory("root", LogLevel.Info);

            // ═══ Module
            //logger.DisableCategory("input", LogLevel.Info);
            //logger.DisableCategory("cursor", LogLevel.Info);
            //logger.DisableCategory("window", LogLevel.Info);
            //logger.DisableCategory("render", LogLevel.Info);

            // ═══ Infrastructure
            //logger.DisableCategory("vulkan", LogLevel.Info);
            //logger.DisableCategory("backend", LogLevel.Info);

            // ═══ Graphic

            // ═══ Game
            //logger.DisableCategory("game", LogLevel.Info);

            // ════════════════════════════════════════════════════════════════════════════════
            return logger;
        }
    }
}
