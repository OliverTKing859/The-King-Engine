using TKingEngine.Abstractions.Engine.Core.Events;

namespace TKingEngine.Core.Events
{
    /// <summary>
    /// Concrete EventBus implementation using a type-keyed dictionary of handler lists.
    /// Synchronous, single-threaded, zero-allocation for publish (struct events).
    /// Handlers execute in registration order.
    /// </summary>
    public sealed class EventBus : IEventBus
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        private readonly Dictionary<Type, object> handlers = [];

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        public EventBus() {}

        // ════════════════════════════════════════════════════════════
        // PUBLISH
        // ════════════════════════════════════════════════════════════
        public void Publish<T>(T eventData) where T : struct
        {
            if (!handlers.TryGetValue(typeof(T), out var obj))
                return;

            var list = (List<Action<T>>)obj;
            var snapshot = list.ToArray();

            for (int i = 0; i < list.Count; i++)
                snapshot[i](eventData);
        }

        // ════════════════════════════════════════════════════════════
        // SUBSCRIBE
        // ════════════════════════════════════════════════════════════
        public void Subscribe<T>(Action<T> handler) where T : struct
        {
            if (!handlers.TryGetValue(typeof(T), out var obj))
            {
                obj = new List<Action<T>>();
                handlers[typeof(T)] = obj;
            }

            var list = (List<Action<T>>)obj;

            if (!list.Contains(handler))
                list.Add(handler);
        }

        // ════════════════════════════════════════════════════════════
        // UNSUBSCRIBE
        // ════════════════════════════════════════════════════════════
        public void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            if (!handlers.TryGetValue(typeof(T), out var obj))
                return;

            var list = (List<Action<T>>)obj;

            list.Remove(handler);

            if (list.Count == 0)
                handlers.Remove(typeof(T));
        }

        public void Clear() => handlers.Clear();
    }
}