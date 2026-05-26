namespace TKingEngine.Abstractions.Engine.Core.Event
{
    /// <summary>
    ///     Lightweight publish/subscribe event system for decoupled engine communication.
    /// </summary>
    /// <remarks>
    ///     The event bus enables communication between independent engine systems
    ///     without requiring direct references.
    ///
    ///     It follows a publish-subscribe pattern using value-type events to reduce
    ///     heap allocations and improve runtime performance.
    /// </remarks>
    public interface IEventBus
    {
        // ════════════════════════════════════════════════════════════
        // SUBSCRIPTION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Subscribes a handler to a specific event type.
        /// </summary>
        /// <typeparam name="T">Event payload type.</typeparam>
        /// <param name="handler">Delegate invoked when the event is published.</param>
        void Subscribe<T>(Action<T> handler) where T : struct;

        /// <summary>
        ///     Removes a previously registered event handler.
        /// </summary>
        /// <typeparam name="T">Event payload type.</typeparam>
        /// <param name="handler">Handler to remove from the subscription list.</param>
        void Unsubscribe<T>(Action<T> handler) where T : struct;

        // ════════════════════════════════════════════════════════════
        // PUBLISH
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Publishes an event to all registered subscribers.
        /// </summary>
        /// <typeparam name="T">Event payload type.</typeparam>
        /// <param name="eventData">Event instance to broadcast.</param>
        void Publish<T>(T eventData) where T : struct;
    }
}
