using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Shader;
using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;
using TKingEngine.Modules.Shader;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     Komponiert das Shader-System und verdrahtet es mit Assets und Graphics.
    /// </summary>
    internal sealed class ShaderModule : IModule
    {
        private readonly ILogger logger;
        private static readonly LogCategory LogCategory = LogCategory.Root;
        private static readonly string LogContext = nameof(ShaderModule);

        public string Name => "Shader";

        public IShader Shader { get; private set; } = null!;

        internal ShaderManager Manager { get; private set; } = null!;

        public ShaderModule(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);
            this.logger = logger;
        }

        public void Build()
        {
            logger.Info(LogCategory, LogContext, "Build started");
            logger.Info(LogCategory, LogContext, "Build completed");
        }

        public void Config()
        {
            logger.Debug(LogCategory, LogContext, "Config skipped");
        }

        public void Wire(IModuleContext context, IServiceContext services)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(services);

            logger.Info(LogCategory, LogContext, "Wire started");

            AssetsModule assetsModule = context.Get<AssetsModule>();
            GraphicsModule graphicsModule = context.Get<GraphicsModule>();

            Manager = new ShaderManager(logger, assetsModule.Loader);
            Manager.Attach(graphicsModule.Manager);
            Shader = Manager;

            logger.Info(LogCategory, LogContext, "Wire completed");
        }

        public void Validate()
        {
            logger.Info(LogCategory, LogContext, "Validate shader module");

            if (Manager is null)
                throw new InvalidOperationException("Shader manager is not initialized.");

            if (Shader is null)
                throw new InvalidOperationException("Shader facade is not initialized.");
        }

        public void Activate()
        {
            logger.Debug(LogCategory, LogContext, "Activate skipped");
        }

        public void Runtime(IRuntimeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);
            logger.Debug(LogCategory, LogContext, "Runtime skipped");
        }

        public void Dispose()
        {
            logger.Info(LogCategory, LogContext, "Dispose started");

            Manager?.Dispose();

            Shader = null!;
            Manager = null!;

            logger.Info(LogCategory, LogContext, "Dispose completed");
        }
    }
}
