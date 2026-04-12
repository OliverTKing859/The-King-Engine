using Create_your_Adventure.Source.DevDebug;

namespace Create_your_Adventure.Source.KingsEngine.Core.Events
{
    /// <summary>
    /// Concrete EventBus implementation using a type-keyed dictionary of handler lists.
    /// Synchronous, single-threaded, zero-allocation for publish (struct events).
    /// Handlers execute in registration order.
    /// </summary>
    public sealed class EventBus : IEventBus
    {
        // ══════════════════════════════════════════════════
        // HANDLER STORAGE
        // ══════════════════════════════════════════════════
        private readonly Dictionary<Type, List<Delegate>> handlers = [];

        // ══════════════════════════════════════════════════
        // SUBSCRIBE
        // ══════════════════════════════════════════════════

        /// <inheritdoc/>
        public void Subscribe<T>(Action<T> handler) where T : struct
        {
            var key = typeof(T);

            if (!handlers.TryGetValue(key, out var list))
            {
                list = [];
                handlers[key] = list;
            }

            list.Add(handler);
            ConsoleLogger.Info($"[EVENTBUS] Subscribed {handler.Target?.GetType().Name ?? "static"} to {key.Name}");
        }

        // ══════════════════════════════════════════════════
        // UNSUBSCRIBE
        // ══════════════════════════════════════════════════

        /// <inheritdoc/>
        public void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            var key = typeof(T);

            if (!handlers.TryGetValue(key, out var list))
                return;

            list.Remove(handler);

            if (list.Count == 0)
                handlers.Remove(key);
        }

        // ══════════════════════════════════════════════════
        // PUBLISH
        // ══════════════════════════════════════════════════

        /// <inheritdoc/>
        public void Publish<T>(T eventData) where T : struct
        {
            var key = typeof(T);

            if (!handlers.TryGetValue(key, out var list))
                return;

            // ═══ Iterate by index to avoid allocating an enumerator
            for (int i = 0; i < list.Count; i++)
            {
                ((Action<T>)list[i]).Invoke(eventData);
            }
        }
    }
}
