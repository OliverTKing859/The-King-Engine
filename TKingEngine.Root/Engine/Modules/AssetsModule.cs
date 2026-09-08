using TKingEngine.API.Assets;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Assets;
using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;
using TKingEngine.Modules.Assets.Manager;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     Komponiert die game-seitige Asset-Fassade.
    /// </summary>
    internal sealed class AssetsModule : IModule
    {
        private readonly ILogger logger;
        private static readonly LogCategory LogCategory = LogCategory.Root;
        private static readonly string LogContext = nameof(AssetsModule);

        public string Name => "Assets";

        internal AssetLoader Loader { get; private set; } = null!;

        public IAssets Assets { get; private set; } = null!;

        public AssetsModule(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);
            this.logger = logger;
        }

        public void Build()
        {
            logger.Info(LogCategory, LogContext, "Build started");

            Loader = new AssetLoader(logger);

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

            ShaderModule shaderModule = context.Get<ShaderModule>();
            Assets = new AssetManager(shaderModule.Shader);

            logger.Info(LogCategory, LogContext, "Wire completed");
        }

        public void Validate()
        {
            logger.Info(LogCategory, LogContext, "Validate assets module");

            if (Loader is null)
                throw new InvalidOperationException("Asset loader is not initialized.");

            if (Assets is null)
                throw new InvalidOperationException("Asset manager is not initialized.");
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

            if (Assets is IDisposable disposable)
                disposable.Dispose();

            Assets = null!;
            Loader = null!;

            logger.Info(LogCategory, LogContext, "Dispose completed");
        }
    }
}
