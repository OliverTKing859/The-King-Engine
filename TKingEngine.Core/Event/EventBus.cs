using TKingEngine.API.Core.Event;

namespace TKingEngine.Core.Events
{
    /// <summary>
    ///     🧱 <b>Synchronous event bus implementation</b> managing struct-based event subscriptions and dispatching.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Implements <see cref="IEventBus"/> using an internal type-keyed registry
    ///         to associate each struct event type with its registered callback handlers.
    ///     </para>
    ///
    ///     <para>
    ///         🎆 Published events are dispatched synchronously to the handlers registered
    ///         for the corresponding event payload type.
    ///     </para>
    ///
    ///     <para>
    ///         🛡️ During publication, the registered handler collection is copied into a temporary
    ///         snapshot before invocation, allowing the active handler collection to remain separate
    ///         from the collection being iterated.
    ///     </para>
    ///
    ///     <para>
    ///         🧹 When the final handler for an event type is removed, its corresponding registry
    ///         entry is removed as well.
    ///     </para>
    ///
    ///     <para>
    ///         ⚠️ <i>Thread-Safety Notice:</i> The implementation does not synchronize access internally.
    ///         Concurrent operations must therefore be coordinated externally.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Implemented interface:</i>
    ///         <seealso cref="IEventBus"/>
    ///     </para>
    /// </remarks>
    internal sealed class EventBus : IEventBus
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📜 <i>Type-keyed registry storing the handler collection associated with each event payload type.</i></summary>
        private readonly Dictionary<Type, object> _handlers = [];

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 <b>Initializes a new instance</b> of the <see cref="EventBus"/> class with an empty subscription registry.
        /// </summary>
        public EventBus()
        {
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PUBLISH
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Publish<T>(T eventData) where T : struct
        {
            if (!_handlers.TryGetValue(typeof(T), out var obj))
                return;

            var list     = (List<Action<T>>)obj;
            var snapshot = list.ToArray();

            for (int i = 0; i < snapshot.Length; i++)
                snapshot[i](eventData);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // SUBSCRIBE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Subscribe<T>(Action<T> handler) where T : struct
        {
            ArgumentNullException.ThrowIfNull(handler);

            if (!_handlers.TryGetValue(typeof(T), out var obj))
            {
                obj                 = new List<Action<T>>();
                _handlers[typeof(T)] = obj;
            }

            var list = (List<Action<T>>)obj;

            if (!list.Contains(handler))
                list.Add(handler);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // UNSUBSCRIBE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            ArgumentNullException.ThrowIfNull(handler);

            if (!_handlers.TryGetValue(typeof(T), out var obj))
                return;

            var list = (List<Action<T>>)obj;

            list.Remove(handler);

            // ═══ Prune the entry when the last handler is removed.
            if (list.Count == 0)
                _handlers.Remove(typeof(T));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CLEAR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 <b>Clears</b> all registered event subscriptions and removes all event type entries from the registry.
        /// </summary>
        public void Clear()
            => _handlers.Clear();
    }
}
