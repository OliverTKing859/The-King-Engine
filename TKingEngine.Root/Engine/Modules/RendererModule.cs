using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Composition.Modules;
using TKingEngine.Composition.Modules.Context;
using TKingEngine.Composition.Runtime.Registry;
using TKingEngine.Composition.Services.Context;

using TKingEngine.Modules.Graphics.Manager;

namespace TKingEngine.Root.Engine.Modules
{
    /// <summary>
    ///     Connects graphics frame submission to the engine render lifecycle.
    /// </summary>
    internal sealed class RendererModule : IModule
    {
        private readonly ILogger logger;

        public string Name => "Renderer";

        public IRendererManager Manager { get; private set; } = null!;

        public RendererModule(ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);
            this.logger = logger;
        }

        public void Build()
        {
            Manager = new RendererManager(logger);
        }

        public void Config()
        {
            logger.Debug(LogCategory.Root, nameof(RendererModule), "No renderer configuration required.");
        }

        public void Wire(IModuleContext context, IServiceContext services)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(services);

            Manager.Attach(context.Get<GraphicsModule>().Manager);
        }

        public void Validate()
        {
            if (Manager is null)
                throw new InvalidOperationException("The renderer module was not built.");
        }

        public void Activate()
        {
            logger.Debug(LogCategory.Root, nameof(RendererModule), "Renderer activation delegated to Graphics.");
        }

        public void Runtime(IRuntimeRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);
            registry.RegisterRender(Manager);
        }

        public void Dispose()
        {
            Manager?.Dispose();
            Manager = null!;
        }
    }
}
