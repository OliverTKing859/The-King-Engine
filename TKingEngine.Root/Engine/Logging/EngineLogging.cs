using TKingEngine.Abstractions.Engine.Infrastructure.Logger;
using TKingEngine.Infrastructure.Logger;

namespace TKingEngine.Root.Engine.Logging
{
    /// <summary>
    /// Provides preconfigured logger setups for different engine runtime modes.
    /// </summary>
    /// <remarks>
    /// This class centralizes logging configuration to ensure consistent
    /// output rules across all engine subsystems.
    /// </remarks>
    public static class EngineLogging
    {
        /// <summary>
        /// Creates a logger configured for development use.
        /// </summary>
        /// <remarks>
        /// Development logging enables debug-level output but selectively
        /// disables noisy engine subsystems such as lifecycle, input and window logs.
        /// This keeps the console readable while preserving useful diagnostics.
        /// </remarks>
        /// <returns>
        /// A configured <see cref="ILogger"/> instance ready for engine bootstrap.
        /// </returns>
        public static ILogger CreateDevelopmentLogger()
        {
            var logger = new ConsoleLogger();

            logger.MinimumLevel = LogLevel.Info;

            //logger.Disable("ROOT", LogLevel.Debug);
            //logger.Disable("ROOT:Core", LogLevel.Debug);
            //logger.Disable("ROOT:Window", LogLevel.Debug);
            //logger.Disable("ROOT:Input", LogLevel.Debug);
            //logger.Disable("ROOT:Cursor", LogLevel.Debug);

            //logger.Disable("CORE", LogLevel.Debug);
            //logger.Disable("CORE:Loop", LogLevel.Debug);

            //logger.Disable("WINDOW", LogLevel.Debug);

            //logger.DisableCategory("INPUT");


            return logger;
        }
    }
}
