using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;
using TKingEngine.Internal.Core.Threading;
using TKingEngine.Modules.Graphics.Manager;
using TKingEngine.Modules.Mesh.Facade;
using TKingEngine.Modules.Mesh.Manager;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     Integriert das Mesh-Subsystem in die Root-Komposition und verbindet Mesh-Fassade, Manager und GraphicsDevice.
    /// </summary>
    internal sealed class MeshModule : IModule
    {
        private readonly ILogger logger;
        private static readonly LogCategory LogCategory = LogCategory.Root;
        private static readonly string LogContext = nameof(MeshModule);

        public string Name => "Mesh";

        public IMeshManager Manager { get; private set; } = null!;

        public MeshFacade Facade { get; private set; } = null!;

        public MeshModule(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);
            this.logger = logger;
        }

        public void Build()
        {
            logger.Info(LogCategory, LogContext, "Build started");
            Manager = new MeshManager(logger);
            Facade = new MeshFacade(Manager);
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

            GraphicsModule graphicsModule = context.Get<GraphicsModule>();
            Manager.BindThreadingContext(services.Get<IEngineThreadingContext>());
            Manager.AttachDeviceAccessor(() => graphicsModule.Manager.TryGetDevice());

            logger.Info(LogCategory, LogContext, "Wire completed");
        }

        public void Validate()
        {
            logger.Info(LogCategory, LogContext, "Validating mesh module.");

            if (Manager is null)
                throw new InvalidOperationException("The mesh manager was not built.");

            if (Facade is null)
                throw new InvalidOperationException("The mesh facade was not built.");
        }

        public void Activate()
        {
            logger.Debug(LogCategory, LogContext, "Activate skipped");
        }

        public void Runtime(IRuntimeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);
            logger.Info(LogCategory, LogContext, "Runtime started");
            registry.RegisterRenderInitializable(Manager);
        }

        public void Shutdown()
        {
            // Mesh runtime work is owned by the Render runtime, stopped before this phase.
        }

        public void Dispose()
        {
            logger.Info(LogCategory, LogContext, "Dispose started");
            Facade?.Dispose();
            Facade = null!;
            Manager = null!;
            logger.Info(LogCategory, LogContext, "Dispose completed");
        }
    }
}
