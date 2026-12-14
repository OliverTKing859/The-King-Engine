using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Mesh;
using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Contracts;
using TKingEngine.Composition.Modules.Contracts.Rendering;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Graphics.Binding.Buffer;
using TKingEngine.Modules.Mesh.Facade;
using TKingEngine.Modules.Mesh.Manager;

namespace TKingEngine.Modules.Mesh
{
    /// <summary>
    ///     Integriert das Mesh-Subsystem in die Root-Komposition und verbindet Mesh-Fassade, Manager und GraphicsDevice.
    /// </summary>
    internal sealed class MeshModule : IModule, IMeshModuleServices, IMeshRenderDataProvider
    {
        private readonly ILogger _logger;
        private static readonly LogCategory LogCategory = LogCategory.Root;
        private static readonly string LogContext = nameof(MeshModule);

        public string Name => "Mesh";
        public TKingEngine.Composition.Modules.Lifecycle.ModuleDisposalAffinity DisposalAffinity
            => Manager is not null && Manager.RequiresRenderDisposal
                ? TKingEngine.Composition.Modules.Lifecycle.ModuleDisposalAffinity.Render
                : TKingEngine.Composition.Modules.Lifecycle.ModuleDisposalAffinity.Platform;

        public IMeshManager Manager { get; private set; } = null!;

        public MeshFacade Facade { get; private set; } = null!;

        public IMesh Mesh => Facade;

        public MeshModule(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);
            this._logger = logger;
        }

        public void Build()
        {
            _logger.Info(LogCategory, LogContext, "Build started");
            Manager = new MeshManager(_logger);
            Facade = new MeshFacade(Manager);
        }

        public void Configure(IServiceContext services)
        {
            _logger.Debug(LogCategory, LogContext, "Config skipped");
        }

        public void Wire(IServiceContext services)
        {
            ArgumentNullException.ThrowIfNull(services);

            _logger.Info(LogCategory, LogContext, "Wire started");

            IGraphicsDeviceProvider graphics = services.Get<IGraphicsDeviceProvider>();
            Manager.BindThreadingContext(services.Get<IEngineThreadingContext>());
            Manager.AttachDeviceAccessor(graphics.TryGetDevice);

            _logger.Info(LogCategory, LogContext, "Wire completed");
        }

        public void Validate()
        {
            _logger.Info(LogCategory, LogContext, "Validating mesh module.");

            if (Manager is null)
                throw new InvalidOperationException("The mesh manager was not built.");

            if (Facade is null)
                throw new InvalidOperationException("The mesh facade was not built.");
        }

        public void Activate()
        {
            _logger.Debug(LogCategory, LogContext, "Activate skipped");
        }

        public void Runtime(IRuntimeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);
            _logger.Info(LogCategory, LogContext, "Runtime started");
            registry.RegisterRenderInitializable(Manager);
        }

        public void Shutdown()
        {
            // Mesh runtime work is owned by the Render runtime, stopped before this phase.
        }

        public void Disposed()
        {
            _logger.Info(LogCategory, LogContext, "Dispose started");
            Manager?.Dispose();
            Facade = null!;
            Manager = null!;
            _logger.Info(LogCategory, LogContext, "Dispose completed");
        }

        public MeshData CaptureRenderData(IMesh mesh)
            => Manager.CaptureRenderData(mesh);

        public GraphicsBufferBinding CreateBinding(MeshData meshData)
            => Manager.CreateBinding(meshData);
    }
}
