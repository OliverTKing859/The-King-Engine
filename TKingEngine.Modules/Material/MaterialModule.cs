using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;
using TKingEngine.Modules.Material.Facade;
using TKingEngine.Modules.Material.Manager;

using TKingEngine.Modules.Shader;

namespace TKingEngine.Modules.Material
{
    /// <summary>
    /// Integrates logical materials into the engine composition.
    /// </summary>
    internal sealed class MaterialModule : IModule
    {
        private readonly ILogger _logger;
        private static readonly LogCategory LogCategory = LogCategory.Root;
        private static readonly string LogContext = nameof(MaterialModule);

        public MaterialModule(ILogger logger)
        {
            this._logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public string Name => "Material";
        public IMaterialManager Manager { get; private set; } = null!;
        public MaterialFacade Facade { get; private set; } = null!;

        public void Build()
        {
            _logger.Info(LogCategory, LogContext, "Build started");
            Manager = new MaterialManager(_logger);
            Facade = new MaterialFacade(Manager);
        }

        public void Config() => _logger.Debug(LogCategory, LogContext, "Config skipped");

        public void Wire(IModuleContext context, IServiceContext services)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(services);
            Manager.BindThreadingContext(services.Get<global::TKingEngine.Internal.Core.Threading.IEngineThreadingContext>());
            Manager.AttachShader(context.Get<ShaderModule>().Shader);
        }

        public void Validate()
        {
            if (Manager is null)
                throw new InvalidOperationException("The material manager was not built.");
            if (Facade is null)
                throw new InvalidOperationException("The material facade was not built.");
        }

        public void Activate() => _logger.Debug(LogCategory, LogContext, "Activate skipped");

        public void Runtime(IRuntimeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);
        }

        public void Shutdown()
        {
            // Materials do not own independent runtime activity.
        }

        public void Dispose()
        {
            Facade?.Dispose();
            Facade = null!;
            Manager = null!;
        }
    }
}
