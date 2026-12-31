using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Camera;

using TKingEngine.Core.Module;
using TKingEngine.Core.Services;

using TKingEngine.Modules.Camera.Contracts;
using TKingEngine.Modules.Camera.Facade;
using TKingEngine.Modules.Camera.Manager;
using TKingEngine.Modules.Camera.Registry;

namespace TKingEngine.Modules.Camera
{
    /// <summary>
    /// Composes the input-independent camera foundation into the engine.
    /// </summary>
    internal sealed class CameraModule : IModule, ICameraContract
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly        ILogger     _logger;
        private static readonly LogCategory LogCategory = LogCategory.Root;
        private static readonly string      LogContext  = nameof(CameraModule);

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public string Name => "Camera";
        public IReadOnlyCollection<string> Dependencies { get; } = [];
        public TKingEngine.Core.Module.Lifecycle.ModuleDisposalAffinity DisposalAffinity
            => TKingEngine.Core.Module.Lifecycle.ModuleDisposalAffinity.Platform;

        public CameraManager Manager { get; private set; } = null!;

        public CameraRegistry Registry { get; private set; } = null!;

        public CameraFacade Facade { get; private set; } = null!;

        public TKingEngine.API.Module.Camera.ICamera Camera => Facade;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public CameraModule(ILogger logger)
        {
            this._logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ════════════════════════════════════════════════════════════════════════════════
        public void Build()
        {
            Registry = new CameraRegistry();
            Manager  = new CameraManager(Registry);
            Facade   = new CameraFacade(Manager);

            _logger.Info(
                LogCategory,
                LogContext,
                "Build completed"
                );
        }

        public void Configure()
        {
        }

        public void Wire(IModuleContext modules, IServiceContext services)
        {
            ArgumentNullException.ThrowIfNull(services);

            Manager.BindThreadingContext(services.Get<global::TKingEngine.Internal.Core.Threading.IEngineThreadingContext>());
        }

        public void Validate()
        {
            if (Manager is null)
                throw new InvalidOperationException(
                    "Camera manager is not initialized."
                    );

            if (Registry is null)
                throw new InvalidOperationException(
                    "Camera registry is not initialized."
                    );

            if (Facade is null)
                throw new InvalidOperationException(
                    "Camera facade is not initialized."
                    );
        }

        public void Activate()
        {
        }

        public void Runtime(IRuntimeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);
            registry.RegisterFramePreparer(Manager);
        }

        public void Shutdown()
        {
            // ═══ Camera state is Game-owned and has no independent runtime loop.
        }

        public void Disposed()
        {
            Manager.Dispose();

            Manager  = null!;
            Facade   = null!;
            Registry = null!;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONTRACT SURFACE
        // ════════════════════════════════════════════════════════════════════════════════
        ICamera ICameraContract.Camera => Camera;
    }
}
