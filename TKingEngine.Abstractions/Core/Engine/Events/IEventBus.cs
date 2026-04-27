namespace TKingEngine.Abstractions.Core.Engine.Events
{
    /// <summary>
    /// Provides a lightweight event-based communication system between engine systems.
    /// </summary>
    /// <remarks>
    /// The event bus enables decoupled communication across modules and layers such as
    /// <see cref="TKingEngine.Core"/> and <see cref="TKingEngine.Module"/>.
    /// 
    /// It follows a publish-subscribe pattern using value-type events (<see cref="struct"/>)
    /// to minimize allocations and improve performance.
    /// </remarks>
    public interface IEventBus
    {
        // ════════════════════════════════════════════════════════════
        // SUBSCRIPTION
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Subscribes a handler to a specific event type.
        /// </summary>
        /// <typeparam name="T">The event type.</typeparam>
        /// <param name="handler">The handler to invoke when the event is published.</param>
        void Subscribe<T>(Action<T> handler) where T : struct;

        /// <summary>
        /// Unsubscribes a handler from a specific event type.
        /// </summary>
        /// <typeparam name="T">The event type.</typeparam>
        /// <param name="handler">The handler to remove.</param>
        void Unsubscribe<T>(Action<T> handler) where T : struct;

        // ════════════════════════════════════════════════════════════
        // PUBLISH
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Publishes an event to all subscribed handlers.
        /// </summary>
        /// <typeparam name="T">The event type.</typeparam>
        /// <param name="eventData">The event data.</param>
        /// <remarks>
        /// Publishing should be extremely fast and allocation-free where possible.
        /// Avoid heavy logic inside subscribers to prevent frame spikes.
        /// </remarks>
        void Publish<T>(T eventData) where T : struct;
    }
}
