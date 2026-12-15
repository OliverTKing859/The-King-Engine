using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Material;
using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Contracts;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;
using TKingEngine.Modules.Material.Facade;
using TKingEngine.Modules.Material.Manager;


namespace TKingEngine.Modules.Material
{
    /// <summary>
    /// Integrates logical materials into the engine composition.
    /// </summary>
    internal sealed class MaterialModule : IModule, IMaterialModuleServices
    {
        private readonly ILogger _logger;
        private static readonly LogCategory LogCategory = LogCategory.Root;
        private static readonly string LogContext = nameof(MaterialModule);

        public MaterialModule(ILogger logger)
        {
            this._logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public string Name => "Material";
        public TKingEngine.Composition.Modules.Lifecycle.ModuleDisposalAffinity DisposalAffinity
            => TKingEngine.Composition.Modules.Lifecycle.ModuleDisposalAffinity.Platform;
        public IMaterialManager Manager { get; private set; } = null!;
        public MaterialFacade Facade { get; private set; } = null!;

        public void Build()
        {
            _logger.Info(LogCategory, LogContext, "Build started");
            Manager = new MaterialManager(_logger);
            Facade = new MaterialFacade(Manager);
        }

        public void Configure(IServiceContext services) => _logger.Debug(LogCategory, LogContext, "Configure skipped");

        public void Wire(IServiceContext services)
        {
            ArgumentNullException.ThrowIfNull(services);
            Manager.BindThreadingContext(services.Get<global::TKingEngine.Internal.Core.Threading.IEngineThreadingContext>());
            Manager.AttachShader(services.Get<IShaderModuleServices>().Shader);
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

        public void Disposed()
        {
            Manager?.Dispose();
            Facade = null!;
            Manager = null!;
        }

        public IMaterial Material => Facade;
    }
}
