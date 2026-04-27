using TKingEngine.Abstractions.Core.Engine.Events;

namespace TKingEngine.Core.Events
{
    /// <summary>
    ///     Synchronous, single-threaded publish/subscribe event bus keyed by event struct type.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Events must be <see langword="struct"/> types. Value-type events avoid heap
    ///         allocations on the publish path — the generic <see cref="Publish{T}"/> call
    ///         boxes only if the handler list lookup misses, which is a no-op return.
    ///     </para>
    ///     <para>
    ///         Handlers execute in registration order. <see cref="Publish{T}"/> takes a
    ///         snapshot of the handler list before iteration so handlers may safely call
    ///         <see cref="Unsubscribe{T}"/> from within their body without causing
    ///         collection-mutation exceptions.
    ///     </para>
    ///     <para>
    ///         This implementation is not thread-safe. All calls must originate from the
    ///         main engine thread.
    ///     </para>
    ///     <para>
    ///         Implements <see cref="IEventBus"/> from <c>TKingEngine.Abstractions</c>.
    ///         Layer: <c>TKingEngine.Core</c>.
    ///     </para>
    /// </remarks>
    public sealed class EventBus : IEventBus
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Type-keyed registry; values are List<Action<T>> erased to object.
        private readonly Dictionary<Type, object> handlers = [];

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>Initialises an empty <see cref="EventBus"/> with no registered handlers.</summary>
        public EventBus() { }

        // ════════════════════════════════════════════════════════════
        // PUBLISH
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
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
        /// <inheritdoc />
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

        /// <summary>
        ///     Removes all subscriptions for all event types.
        ///     Useful during scene unloads or full engine shutdown.
        /// </summary>
        public void Clear() => handlers.Clear();
    }
}
