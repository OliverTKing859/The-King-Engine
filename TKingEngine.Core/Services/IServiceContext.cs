using TKingEngine.Core.Module;

namespace TKingEngine.Core.Services
{
    /// <summary>
    ///     Read-only runtime lookup for registered engine and backend services.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Module-to-module access belongs to <see cref="IModuleContext"/> instead;
    ///         this context is reserved for technical and backend services registered during composition.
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
        TService Get<TService>() where TService : class;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Attempts to retrieve a registered engine service by its type without throwing an exception.
        /// </summary>
        /// <typeparam name="TService">The target service class type.</typeparam>
        /// <param name="service">🧷 <i>Output parameter containing the service instance if found; otherwise, <c>null</c>.</i></param>
        bool TryGet<TService>(out TService? service) where TService : class;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🔍 Checks whether a service of the specified type is registered within the container.
        /// </summary>
        /// <typeparam name="TService">The target service class type.</typeparam>
        bool Has<TService>() where TService : class;
    }
}
