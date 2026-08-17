using TKingEngine.Internal.Composition.Service;

namespace TKingEngine.Composition.Context.Services
{
    /// <summary>
    ///     🤝 Contract for the runtime service lookup interface providing
    ///     type-safe access to registered infrastructure services.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         🧷 Defines the resolution facade for cross-cutting services registered
    ///         during composition, decoupling service consumers from backend creation details.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="ServiceContext"/>
    ///     </para>
    /// </remarks>
    public interface IServiceContext
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // SERVICES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Retrieves a registered engine service by its type.
        /// </summary>
        /// <typeparam name="TService">The target service class type.</typeparam>
        TService Get<TService>() where TService : class, IService;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Attempts to retrieve a registered engine service by its type without throwing an exception.
        /// </summary>
        /// <typeparam name="TService">The target service class type.</typeparam>
        /// <param name="service">🧷 <i>Output parameter containing the service instance if found; otherwise, <c>null</c>.</i></param>
        bool TryGet<TService>(out TService? service) where TService : class, IService;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Checks whether a service of the specified type is registered within the container.
        /// </summary>
        /// <typeparam name="TService">The target service class type.</typeparam>
        bool Has<TService>() where TService : class, IService;
    }
}
