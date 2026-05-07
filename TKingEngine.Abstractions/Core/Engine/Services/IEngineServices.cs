namespace TKingEngine.Abstractions.Core.Engine.Services
{
    /// <summary>
    /// Defines a central service registry for the engine.
    /// </summary>
    /// <remarks>
    /// <see cref="IEngineServices"/> acts as a lightweight dependency injection container
    /// used across all engine layers (<c>Core</c>, <c>Infrastructure</c>, <c>Module</c>).
    /// 
    /// It allows registering and resolving shared services such as:
    /// - Rendering systems
    /// - Input handlers
    /// - Resource managers
    /// 
    /// This interface is typically initialized during <see cref="Lifecycle.IInitializable.Initialize"/>
    /// and remains available throughout the engine lifetime.
    /// 
    /// Avoid using this as a global service locator in gameplay code.
    /// Prefer constructor injection where possible.
    /// </remarks>
    public interface IEngineServices
    {
        /// <summary>
        /// Registers a service instance of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">
        /// The type of the service to register.
        /// </typeparam>
        /// <param name="service">
        /// The service instance to register.
        /// </param>
        /// <remarks>
        /// If a service of the same type already exists, it may be overridden
        /// depending on the implementation.
        /// </remarks>
        void Add<T>(T service) where T : notnull;

        /// <summary>
        /// Resolves a registered service of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">
        /// The type of the service to retrieve.
        /// </typeparam>
        /// <returns>
        /// The resolved service instance.
        /// </returns>
        /// <exception cref="System.InvalidOperationException">
        /// Thrown if the service is not registered.
        /// </exception>
        T Get<T>() where T : notnull;

        /// <summary>
        /// Attempts to resolve a service of type <typeparamref name="T"/>.
        /// </summary>
        /// <typeparam name="T">
        /// The type of the service to retrieve.
        /// </typeparam>
        /// <param name="service">
        /// When this method returns, contains the resolved service if found;
        /// otherwise the default value.
        /// </param>
        /// <returns>
        /// <c>true</c> if the service was found; otherwise <c>false</c>.
        /// </returns>
        bool TryGet<T>(out T service);
    }
}
