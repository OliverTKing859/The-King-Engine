using TKingEngine.API.Module.Window;
using TKingEngine.Internal.Window.Config;
using TKingEngine.Modules.Window.Instance;
using TKingEngine.Mathematics.Albredo.Vector2;
using TKingEngine.Root.Engine.Modules;

namespace TKingEngine.Root.Engine.Composition.Startup
{
    /// <summary>Owns the optional engine startup Window during initialization.</summary>
    /// <remarks>
    ///     This coordinator assigns no special meaning to the registry or provider. It
    ///     only owns the startup Window identity and uses the normal WindowModule path.
    /// </remarks>
    internal sealed class StartupWindowCoordinator
    {
        private readonly WindowModule windowModule;
        private WindowId? startupWindowId;

        public StartupWindowCoordinator(WindowModule windowModule)
        {
            this.windowModule = windowModule ?? throw new ArgumentNullException(nameof(windowModule));
        }

        public WindowId StartupWindowId
            => startupWindowId
                ?? throw new InvalidOperationException("The startup window has not been created.");

        public WindowInstance Create(
            string title = "TKingEngine Startup",
            int width = 640,
            int height = 360)
        {
            if (startupWindowId is not null)
                throw new InvalidOperationException("The startup window has already been created.");

            if (width <= 0 || height <= 0)
                throw new ArgumentOutOfRangeException(nameof(width), "Startup window dimensions must be positive.");

            var instance = windowModule.InstanceFactory.Create(
                new WindowCreationData(
                    title,
                    new Vec2I<int>(width, height),
                    false));

            instance.RequestMode(WindowMode.BorderlessWindowed);
            startupWindowId = instance.Id;
            return instance;
        }

        public void CloseAfterGameReady()
        {
            if (startupWindowId is { } id)
            {
                windowModule.InstanceFactory.CloseAndRemove(id);
                startupWindowId = null;
            }
        }

        public void PreserveAfterInitializationFailure()
        {
            // The owner intentionally keeps the startup window registered for diagnostics.
        }
    }
}
