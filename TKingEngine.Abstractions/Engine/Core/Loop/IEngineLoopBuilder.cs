using TKingEngine.Abstractions.Engine.Core.Lifecycle;

namespace TKingEngine.Abstractions.Engine.Core.Loop
{
    /// <summary>
    /// Provides a registration API for attaching systems to the engine lifecycle pipeline.
    /// </summary>
    public interface IEngineLoopBuilder
    {
        /// <summary>
        ///     Registers a system for engine initialization.
        /// </summary>
        /// <param name="target">
        ///     Target system participating in the initialization phase.
        /// </param>
        void RegisterInitializable(IInitializable target);

        /// <summary>
        ///     Registers a system for the pre-update phase.
        /// </summary>
        /// <param name="target">
        ///     Target system participating in the pre-update phase.
        /// </param>
        void RegisterPreUpdate(IPreTickable target);

        /// <summary>
        ///     Registers a system for the fixed update phase.
        /// </summary>
        /// <param name="target">
        ///     Target system participating in the update phase.
        /// </param>
        void RegisterUpdate(ITickable target);

        /// <summary>
        ///     Registers a system for the post-update phase.
        /// </summary>
        /// <param name="target">
        ///     Target system participating in the post-update phase.
        /// </param>
        void RegisterPostUpdate(IPostTickable target);

        /// <summary>
        ///     Registers a system for the render phase.
        /// </summary>
        /// <param name="target">
        ///     Target system participating in the render phase.
        /// </param>
        void RegisterRenderable(IRenderable target);

        /// <summary>
        ///     Registers a disposable system for shutdown cleanup.
        /// </summary>
        /// <param name="target">
        ///     Target system participating in engine disposal.
        /// </param>
        void RegisterDisposable(IDisposable target);
    }
}
