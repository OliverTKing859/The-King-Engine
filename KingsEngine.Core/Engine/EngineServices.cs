using TKingEngine.Abstractions.Core.Engine.Services;

namespace TKingEngine.Core.Engine
{
    /// <summary>
    ///     Lightweight, type-keyed service locator used as the manual dependency-injection
    ///     container for the engine runtime.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Services are keyed by their <see cref="Type"/> token; only one instance per
    ///         type can be registered at a time. A subsequent <see cref="Add{T}"/> call for
    ///         the same type silently replaces the previous registration.
    ///     </para>
    ///     <para>
    ///         Implements <see cref="IEngineServices"/> so consumers in higher layers
    ///         depend only on the abstraction, never on this concrete class.
    ///     </para>
    ///     <para>
    ///         Layer: <c>TKingEngine.Core</c> — must not reference Infrastructure or Modules.
    ///     </para>
    /// </remarks>
    public sealed class EngineServices : IEngineServices
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Type-keyed registry — single instance per service type.
        private readonly Dictionary<Type, object> services = new();

        // ════════════════════════════════════════════════════════════
        // REGISTRATION
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Add<T>(T service) where T : notnull
            => services[typeof(T)] = service;

        // ════════════════════════════════════════════════════════════
        // RESOLUTION
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public T Get<T>() where T : notnull
            => (T)services[typeof(T)];

        /// <inheritdoc />
        public bool TryGet<T>(out T service)
        {
            if (services.TryGetValue(typeof(T), out var obj))
            {
                service = (T)obj;
                return true;
            }

            service = default!;
            return false;
        }
    }
}
