using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Material;

using TKingEngine.Core.Module;
using TKingEngine.Core.Module.Lifecycle;
using TKingEngine.Core.Services;

using TKingEngine.Modules.Material.Contracts;
using TKingEngine.Modules.Material.Facade;
using TKingEngine.Modules.Material.Manager;
using TKingEngine.Modules.Shader.Contracts;

namespace TKingEngine.Modules.Material
{
    /// <summary>
    /// Integrates logical materials into the engine composition.
    /// </summary>
    internal sealed class MaterialModule : IModule, IMaterialContract
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly        ILogger     _logger;
        private static readonly LogCategory LogCategory = LogCategory.Root;
        private static readonly string      LogContext  = nameof(MaterialModule);

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public string Name => "Material";
        public IReadOnlyCollection<string> Dependencies { get; } = ["Shader"];
        public ModuleDisposalAffinity DisposalAffinity
            => ModuleDisposalAffinity.Platform;
        public IMaterialManager Manager { get; private set; } = null!;
        public MaterialFacade Facade { get; private set; } = null!;
        public IMaterial Material => Facade;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public MaterialModule(ILogger logger)
        {
            this._logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Build()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Build started"
                );
            Manager = new MaterialManager(_logger);
            Facade = new MaterialFacade(Manager);
        }

        public void Configure() => _logger.Debug(
            LogCategory,
            LogContext,
            "Configure skipped"
            );

        public void Wire(IModuleContext modules, IServiceContext services)
        {
            ArgumentNullException.ThrowIfNull(services);
            Manager.BindThreadingContext(services.Get<global::TKingEngine.Internal.Core.Threading.IEngineThreadingContext>());
            Manager.AttachShader(modules.GetContract<IShaderContract>().Shader);
        }

        public void Validate()
        {
            if (Manager is null)
                throw new InvalidOperationException(
                    "The material manager was not built."
                    );

            if (Facade is null)
                throw new InvalidOperationException(
                    "The material facade was not built."
                    );
        }

        public void Activate() => _logger.Debug(
            LogCategory,
            LogContext,
            "Activate skipped"
            );

        public void Runtime(IRuntimeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);
        }

        public void Shutdown()
        {
            // ═══ Materials do not own independent runtime activity.
        }

        public void Disposed()
        {
            Manager?.Dispose();
            Facade = null!;
            Manager = null!;
        }
    }
}
