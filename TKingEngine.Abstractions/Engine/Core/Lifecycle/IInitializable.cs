namespace TKingEngine.Abstractions.Engine.Core.Lifecycle
{
    /// <summary>
    /// Defines a contract for objects that require explicit initialization.
    /// </summary>
    /// <remarks>
    /// <see cref="IInitializable"/> is part of the engine startup lifecycle.
    /// 
    /// Implementations should:
    /// - Allocate resources
    /// - Initialize dependencies
    /// - Prepare internal state
    /// 
    /// This method is expected to be called exactly once before any
    /// <see cref="ITickable"/> or <see cref="IRenderable"/> execution.
    /// </remarks>
    public interface IInitializable
    {
        /// <summary>
        /// Initializes the object and its required resources.
        /// </summary>
        void Initialize();
    }
}
