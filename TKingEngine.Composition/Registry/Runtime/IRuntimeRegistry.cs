using TKingEngine.Abstractions.Core.Lifecycle;
using TKingEngine.Composition.Lifecycle;

namespace TKingEngine.Composition.Registry.Runtime
{
    /// <summary>
    ///     Defines the registration surface through which modules declare
    ///     their runtime systems to the centralized engine orchestrator.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Modules call <see cref="IRuntimeRegistry"/> methods exclusively
    ///         inside <see cref="IRuntimeableModule.Runtime"/>.
    ///     </para>
    ///     <para>
    ///         Modules are intentionally decoupled from <c>IEngineLoopBuilder</c>.
    ///         All routing to loop infrastructure is handled by the orchestrator's
    ///         internal <c>OrchestratorRuntimeRegistry</c> implementation.
    ///     </para>
    ///     <para>
    ///         Layer: <c>TKingEngine.Abstractions</c>.
    ///     </para>
    /// </remarks>
    public interface IRuntimeRegistry
    {
        /// <summary>
        ///     Registers a system for the engine initialization phase.
        /// </summary>
        /// <param name="system">System implementing the initialization contract.</param>
        void RegisterInitializable(IInitializable system);

        /// <summary>
        ///     Registers a system for the pre-update phase.
        /// </summary>
        /// <param name="system">System participating in the pre-update tick.</param>
        void RegisterPreUpdate(IPreTickable system);

        /// <summary>
        ///     Registers a system for the variable update phase.
        /// </summary>
        /// <param name="system">System participating in the update tick.</param>
        void RegisterUpdate(ITickable system);

        /// <summary>
        ///     Registers a system for the fixed-update phase.
        /// </summary>
        /// <param name="system">System participating in the fixed-update tick.</param>
        void RegisterFixedUpdate(IFixedTickable system);

        /// <summary>
        ///     Registers a system for the post-update phase.
        /// </summary>
        /// <param name="system">System participating in the post-update tick.</param>
        void RegisterPostUpdate(IPostTickable system);

        /// <summary>
        ///     Registers a system for the render phase.
        /// </summary>
        /// <param name="system">System participating in the render tick.</param>
        void RegisterRender(IRenderable system);
    }
}
