using TKingEngine.Abstractions.Engine.Core.Event;

namespace TKingEngine.Core.Events
{
    /// <summary>
    ///     Single-threaded synchronous event dispatcher based on struct-keyed event types.
    /// </summary>
    /// <remarks>
    ///     The event bus provides a lightweight publish/subscribe system optimized
    ///     for low allocation runtime usage.
    ///     
    ///     ⚠️ Main-thread only.
    ///     This event bus is not designed for concurrent publish or subscription access.
    /// </remarks>
    public sealed class EventBus : IEventBus
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Type-based handler registry (erased to object for generic storage)
        private readonly Dictionary<Type, object> handlers = [];

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes an empty event bus.
        /// </summary>
        public EventBus() { }

        // ════════════════════════════════════════════════════════════
        // PUBLISH
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Publish<T>(T eventData) where T : struct
        {
            if (!handlers.TryGetValue(typeof(T), out var obj))
                return;

            var list     = (List<Action<T>>)obj;
            var snapshot = list.ToArray();

            for (int i = 0; i < snapshot.Length; i++)
                snapshot[i](eventData);
        }

        // ════════════════════════════════════════════════════════════
        // SUBSCRIBE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Subscribe<T>(Action<T> handler) where T : struct
        {
            if (!handlers.TryGetValue(typeof(T), out var obj))
            {
                obj                 = new List<Action<T>>();
                handlers[typeof(T)] = obj;
            }

            var list = (List<Action<T>>)obj;

            if (!list.Contains(handler))
                list.Add(handler);
        }

        // ════════════════════════════════════════════════════════════
        // UNSUBSCRIBE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            if (!handlers.TryGetValue(typeof(T), out var obj))
                return;

            var list = (List<Action<T>>)obj;

            list.Remove(handler);

            // ═══ Prune the entry when the last handler is removed.
            if (list.Count == 0)
                handlers.Remove(typeof(T));
        }

        // ════════════════════════════════════════════════════════════
        // CLEAR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Clears all registered event subscriptions.
        /// </summary>
        public void Clear() => handlers.Clear();
    }
}
