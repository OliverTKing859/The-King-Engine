using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Level;
using TKingEngine.Infrastructure.Logger.Console;

namespace TKingEngine.Root.Engine.Config.Logging
{
    public static class ConfigEngineLogging
    {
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
