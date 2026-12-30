using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Module.Mesh;

using TKingEngine.Internal.Core.Threading;
using TKingEngine.Internal.Mesh.Data;

using TKingEngine.Core.Module;
using TKingEngine.Core.Services;

using TKingEngine.Modules.Graphics.Contracts;
using TKingEngine.Modules.Mesh.Contracts;
using TKingEngine.Modules.Mesh.Facade;
using TKingEngine.Modules.Mesh.Manager;

using TKingEngine.Neutral.Graphics.Binding.Buffer;

namespace TKingEngine.Modules.Mesh
{
    /// <summary>
    ///     Integrates the mesh subsystem into the root composition and connects the mesh facade, manager, and graphics device.
    /// </summary>
    internal sealed class MeshModule :
        IModule,
        IMeshContract,
        IMeshRenderDataProvider
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly        ILogger     _logger;
        private static readonly LogCategory LogCategory = LogCategory.Root;
        private static readonly string      LogContext  = nameof(MeshModule);

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public string Name => "Mesh";
        public IReadOnlyCollection<string> Dependencies { get; } = ["Graphics"];
        public TKingEngine.Core.Module.Lifecycle.ModuleDisposalAffinity DisposalAffinity
            => Manager is not null && Manager.RequiresRenderDisposal
                ? TKingEngine.Core.Module.Lifecycle.ModuleDisposalAffinity.Render
                : TKingEngine.Core.Module.Lifecycle.ModuleDisposalAffinity.Platform;

        public IMeshManager Manager { get; private set; } = null!;

        public MeshFacade Facade { get; private set; } = null!;

        public IMesh Mesh => Facade;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public MeshModule(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);
            this._logger = logger;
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
            Manager = new MeshManager(_logger);
            Facade  = new MeshFacade(Manager);
        }

        public void Configure()
        {
            _logger.Debug(
                LogCategory,
                LogContext,
                "Config skipped"
                );
        }

        public void Wire(IModuleContext modules, IServiceContext services)
        {
            ArgumentNullException.ThrowIfNull(services);

            _logger.Info(
                LogCategory,
                LogContext,
                "Wire started"
                );

            IGraphicsDeviceProvider graphics = modules.GetContract<IGraphicsDeviceProvider>();
            Manager.BindThreadingContext(services.Get<IEngineThreadingContext>());
            Manager.AttachDeviceAccessor(graphics.TryGetDevice);

            _logger.Info(
                LogCategory,
                LogContext,
                "Wire completed"
                );
        }

        public void Validate()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Validating mesh module."
                );

            if (Manager is null)
                throw new InvalidOperationException(
                    "The mesh manager was not built."
                    );

            if (Facade is null)
                throw new InvalidOperationException(
                    "The mesh facade was not built."
                    );
        }

        public void Activate()
        {
            _logger.Debug(
                LogCategory,
                LogContext,
                "Activate skipped"
                );
        }

        public void Runtime(IRuntimeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);
            _logger.Info(
                LogCategory,
                LogContext,
                "Runtime started"
                );
            registry.RegisterRenderInitializable(Manager);
        }

        public void Shutdown()
        {
            // ═══ Mesh runtime work is owned by the Render runtime, stopped before this phase.
        }

        public void Disposed()
        {
            _logger.Info(
                LogCategory,
                LogContext,
                "Dispose started"
                );
            Manager?.Dispose();
            Facade = null!;
            Manager = null!;
            _logger.Info(
                LogCategory,
                LogContext,
                "Dispose completed"
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // RENDER DATA
        // ════════════════════════════════════════════════════════════════════════════════
        public MeshData CaptureRenderData(IMesh mesh)
            => Manager.CaptureRenderData(mesh);

        public GraphicsBufferBinding CreateBinding(MeshData meshData)
            => Manager.CreateBinding(meshData);
    }
}
