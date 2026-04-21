namespace TKingEngine.Abstractions.Engine.Core.Events
{
    /// <summary>
    /// Central event bus interface for decoupled system-to-system communication.
    /// Systems publish events without knowing who listens.
    /// Systems subscribe to events without knowing who publishes.
    /// All event types should be structs for zero-allocation publishing.
    /// </summary>
    public interface IEventBus
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Subscribes a handler to events of type T.
        /// </summary>
        /// <typeparam name="T">The event struct type to listen for.</typeparam>
        /// <param name="handler">The callback invoked when T is published.</param>
        void Subscribe<T>(Action<T> handler) where T : struct;

        /// <summary>
        /// Unsubscribes a previously registered handler.
        /// </summary>
        /// <typeparam name="T">The event struct type.</typeparam>
        /// <param name="handler">The callback to remove.</param>
        void Unsubscribe<T>(Action<T> handler) where T : struct;

        /// <summary>
        /// Publishes an event to all registered handlers of type T.
        /// Handlers are invoked synchronously in registration order.
        /// </summary>
        /// <typeparam name="T">The event struct type.</typeparam>
        /// <param name="eventData">The event data to distribute.</param>
        void Publish<T>(T eventData) where T : struct;
    }
}
