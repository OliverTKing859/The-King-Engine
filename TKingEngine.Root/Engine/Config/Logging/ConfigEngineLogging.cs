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

            //logger.Disable("INPUT:State",         LogLevel.Debug);
            //logger.Disable("INPUT:KeyboardState", LogLevel.Debug);
            //logger.Disable("INPUT:MouseState",    LogLevel.Debug);
            //logger.Disable("INPUT:GamepadState",  LogLevel.Debug);
            //logger.Disable("INPUT:AxisState",     LogLevel.Debug);

            //logger.Disable("INPUT:Analyzer",         LogLevel.Debug);
            //logger.Disable("INPUT:KeyboardAnalyzer", LogLevel.Debug);
            //logger.Disable("INPUT:MouseAnalyzer",    LogLevel.Debug);
            //logger.Disable("INPUT:AxisState",        LogLevel.Debug);
            //logger.Disable("INPUT:AxisState",        LogLevel.Debug);

            //logger.Disable("INPUT:InputDevice",    LogLevel.Debug);
            //logger.Disable("INPUT:KeyboardDevice", LogLevel.Debug);
            //logger.Disable("INPUT:MouseDevice",    LogLevel.Debug);
            //logger.Disable("INPUT:GamepadDevice",  LogLevel.Debug);

            //logger.Disable("INPUT:ActionMap",      LogLevel.Debug);
            //logger.Disable("INPUT:Analyzer",       LogLevel.Debug);
            //logger.Disable("INPUT:ContextManager", LogLevel.Debug);
            //logger.Disable("INPUT:Manager",        LogLevel.Debug);
            //logger.Disable("INPUT:Registry",       LogLevel.Debug);
            //logger.Disable("INPUT:SilkNETFactory", LogLevel.Debug);
            //logger.Disable("INPUT:State",          LogLevel.Debug);



            logger.Disable("WINDOW:SilkNET", LogLevel.Debug);
            logger.Disable("WINDOW:WindowBackendResolver", LogLevel.Debug);


            logger.Disable("CORE:EngineLoop",      LogLevel.Debug);
            logger.Disable("CORE:EngineLifeCycle", LogLevel.Debug);

            logger.DisableCategory("VULKAN");

            logger.Disable("VULKAN:Instance",          LogLevel.Debug);
            logger.Disable("VULKAN:DebugMessenger",    LogLevel.Debug);

            logger.Disable("VULKAN:DeviceContext",     LogLevel.Debug);

            logger.Disable("VULKAN:Surface",           LogLevel.Debug);

            logger.Disable("VULKAN:CommandBuffer",     LogLevel.Debug);
            logger.Disable("VULKAN:CommandPool",       LogLevel.Debug);

            logger.Disable("VULKAN:FrameBuffer",      LogLevel.Debug);
            logger.Disable("VULKAN:Swapchain",         LogLevel.Debug);
            logger.Disable("VULKAN:SwapchainManager", LogLevel.Debug);

            logger.Disable("VULKAN:RenderPass",        LogLevel.Debug);
            logger.Disable("VULKAN:GraphicsPipeline",  LogLevel.Debug);

            logger.Disable("VULKAN:Scene",             LogLevel.Debug);
            logger.Disable("VULKAN:VertexBuffer",      LogLevel.Debug);

            logger.Disable("VULKAN:Synchronization",   LogLevel.Debug);

            logger.Disable("VULKAN:VulkanContext",     LogLevel.Debug);
            logger.Disable("VULKAN:Renderer",          LogLevel.Debug);

            logger.Disable("VULKAN:Instance", LogLevel.Info);

            logger.Disable("VULKAN:DebugMessenger", LogLevel.Info);
            //logger.Disable("VULKAN:DebugMessenger:UNKNOWN", LogLevel.Info);
            //logger.Disable("VULKAN:DebugMessenger:VALIDATION", LogLevel.Info);
            //logger.Disable("VULKAN:DebugMessenger:PERFORMANCE", LogLevel.Info);
            logger.Disable("VULKAN:DebugMessenger:GENERAL", LogLevel.Info);

            logger.Disable("VULKAN:DeviceContext", LogLevel.Info);

            logger.Disable("VULKAN:Surface", LogLevel.Info);

            logger.Disable("VULKAN:CommandBuffer", LogLevel.Info);
            logger.Disable("VULKAN:CommandPool", LogLevel.Info);

            logger.Disable("VULKAN:FrameBuffer", LogLevel.Info);
            logger.Disable("VULKAN:Swapchain", LogLevel.Info);
            logger.Disable("VULKAN:SwapchainManager", LogLevel.Info);

            logger.Disable("VULKAN:RenderPass", LogLevel.Info);
            logger.Disable("VULKAN:GraphicsPipeline", LogLevel.Info);

            logger.Disable("VULKAN:Scene", LogLevel.Info);
            logger.Disable("VULKAN:VertexBuffer", LogLevel.Info);

            logger.Disable("VULKAN:Synchronization", LogLevel.Info);

            logger.Disable("VULKAN:VulkanContext", LogLevel.Info);
            logger.Disable("VULKAN:Renderer", LogLevel.Info);

            //logger.DisableCategory("INPUT");



            return logger;
        }
    }
}
