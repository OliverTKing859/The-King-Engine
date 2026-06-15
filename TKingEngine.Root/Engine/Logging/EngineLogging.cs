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

            logger.MinimumLevel = LogLevel.Debug;

            
            logger.Disable("ROOT:Orchestrator",   LogLevel.Debug);
            logger.Disable("ROOT:CoreModule",     LogLevel.Debug);
            logger.Disable("ROOT:CursorModule",   LogLevel.Debug);
            logger.Disable("ROOT:InputModule",    LogLevel.Debug);
            logger.Disable("ROOT:RendererModule", LogLevel.Debug);
            logger.Disable("ROOT:WindowModule",   LogLevel.Debug);
            

            
            logger.Disable("INPUT:ActionMap",      LogLevel.Debug);
            logger.Disable("INPUT:Analyzer",       LogLevel.Debug);
            logger.Disable("INPUT:ContextManager", LogLevel.Debug);
            logger.Disable("INPUT:GamepadDevice",  LogLevel.Debug);
            logger.Disable("INPUT:InputDevice",    LogLevel.Debug);
            logger.Disable("INPUT:KeyboardDevice", LogLevel.Debug);
            logger.Disable("INPUT:MouseDevice",    LogLevel.Debug);
            logger.Disable("INPUT:Manager",        LogLevel.Debug);
            logger.Disable("INPUT:Registry",       LogLevel.Debug);
            logger.Disable("INPUT:SilkNETFactory", LogLevel.Debug);
            logger.Disable("INPUT:State",          LogLevel.Debug);
            

            
            logger.Disable("WINDOW:SilkNET", LogLevel.Debug);

            logger.Disable("CORE:EngineLoop",      LogLevel.Debug);
            logger.Disable("CORE:EngineLifeCycle", LogLevel.Debug);


            //logger.DisableCategory("INPUT");


            return logger;
        }
    }
}
