using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Camera;

using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Contracts;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;

using TKingEngine.Modules.Camera;
using TKingEngine.Modules.Camera.Facade;
using TKingEngine.Modules.Camera.Registry;
using TKingEngine.Modules.Camera.Manager;

namespace TKingEngine.Modules.Camera
{
    /// <summary>
    /// Composes the input-independent camera foundation into the engine.
    /// </summary>
    internal sealed class CameraModule : IModule, ICameraModuleServices
    {
        private readonly ILogger _logger;
        private static readonly LogCategory LogCategory = LogCategory.Root;
        private static readonly string LogContext = nameof(CameraModule);

        public string Name => "Camera";
        public TKingEngine.Composition.Modules.Lifecycle.ModuleDisposalAffinity DisposalAffinity
            => TKingEngine.Composition.Modules.Lifecycle.ModuleDisposalAffinity.Platform;

        public CameraManager Manager { get; private set; } = null!;

        public CameraRegistry Registry { get; private set; } = null!;

        public CameraFacade Facade { get; private set; } = null!;

        public TKingEngine.API.Module.Camera.ICamera Camera => Facade;

        public CameraModule(ILogger logger)
        {
            this._logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void Build()
        {
            Registry = new CameraRegistry();
            Manager = new CameraManager(Registry);
            Facade = new CameraFacade(Manager);
            _logger.Info(LogCategory, LogContext, "Build completed");
        }

        public void Configure(IServiceContext services)
        { }

        public void Wire(IServiceContext services)
        {
            ArgumentNullException.ThrowIfNull(services);

            Manager.BindThreadingContext(services.Get<global::TKingEngine.Internal.Core.Threading.IEngineThreadingContext>());

        }

        public void Validate()
        {
            if (Manager is null)
                throw new InvalidOperationException("Camera manager is not initialized.");
            if (Registry is null)
                throw new InvalidOperationException("Camera registry is not initialized.");
            if (Facade is null)
                throw new InvalidOperationException("Camera facade is not initialized.");
        }

        public void Activate()
        { }

        public void Runtime(IRuntimeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);
            registry.RegisterFramePreparer(Manager);
        }

        public void Shutdown()
        {
            // Camera state is Game-owned and has no independent runtime loop.
        }

        public void Disposed()
        {
            Manager.Dispose();
            Manager = null!;
            Facade = null!;
            Registry = null!;
        }

        ICamera ICameraModuleServices.Camera => Camera;
    }
}
