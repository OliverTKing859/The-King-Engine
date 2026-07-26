using TKingEngine.Abstractions.Core.Event;

namespace TKingEngine.Core.Events
{
    /// <summary>
    ///     🧱 <b>Concrete synchronous event bus implementation</b> managing struct-keyed subscriptions and event dispatching.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Provides an execution-focused implementation of <see cref="IEventBus"/>, utilizing type-keyed internal mapping 
    ///         to route value-type event notifications directly to their subscribed listeners.
    ///     </para>
    ///     <para>
    ///         To maintain callback safety during iterations, broadcasts create a temporary local snapshot array prior to invocation.
    ///     </para>
    ///     <para>
    ///         ⛔ Main-Thread <b>ONLY</b>.
    ///     </para>
    ///     <para>
    ///         ⚠️ <i>Thread-Safety Notice:</i> This class is not synchronized internally. Concurrent operations on multiple threads must be coordinated externally.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related interfaces:</i>
    ///         <seealso cref="IEventBus"/>
    ///     </para>
    /// </remarks>
    public sealed class EngineEventBus : IEventBus
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📜 <i>Internal lookup table associating event payload Types with their type-erased handler lists.</i></summary>
        private readonly Dictionary<Type, object> handlers = [];

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="EngineEventBus"/> class with an empty subscription state.
        /// </summary>
        public EngineEventBus() { }

        // ════════════════════════════════════════════════════════════════════════════════
        // PUBLISH
        // ════════════════════════════════════════════════════════════════════════════════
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

        // ════════════════════════════════════════════════════════════════════════════════
        // SUBSCRIBE
        // ════════════════════════════════════════════════════════════════════════════════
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

        // ════════════════════════════════════════════════════════════════════════════════
        // UNSUBSCRIBE
        // ════════════════════════════════════════════════════════════════════════════════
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

        // ════════════════════════════════════════════════════════════════════════════════
        // CLEAR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Clears all registered event subscriptions and empties the underlying lookup registry.
        /// </summary>
        public void Clear() => handlers.Clear();
    }
}
