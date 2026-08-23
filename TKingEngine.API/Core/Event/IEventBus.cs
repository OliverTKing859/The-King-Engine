namespace TKingEngine.API.Core.Event
{
    /// <summary>
    ///     🤝 <b>Event communication contract</b> defining a lightweight publish/subscribe mechanism for decoupled engine communication.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         ⚙️ Defines the operations required to register, remove, and invoke callbacks
    ///         for strongly typed event payloads.
    ///     </para>
    ///
    ///     <para>
    ///         📦 Event payloads are restricted to value types through the <see langword="struct"/>
    ///         constraint, allowing event data to be represented without requiring reference-type payload objects.
    ///     </para>
    ///
    ///     <para>
    ///         🔗 Implementations determine how subscriptions are stored and how published events
    ///         are dispatched to their registered handlers.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Implemented by:</i>
    ///         <seealso cref="TKingEngine.Core.Events.EventBus"/>
    ///     </para>
    /// </remarks>
    public interface IEventBus
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // SUBSCRIPTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 <b>Registers</b> a callback handler for a specific struct event type.
        /// </summary>
        /// <typeparam name="T">📦 <i>Value-type event payload received by the registered handler.</i></typeparam>
        /// <param name="handler">🎆 <i>Callback invoked when an event of type <typeparamref name="T"/> is published.</i></param>
        void Subscribe<T>(Action<T> handler) where T : struct;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 <b>Removes</b> a previously registered callback handler for a specific struct event type.
        /// </summary>
        /// <typeparam name="T">📦 <i>Value-type event payload associated with the subscription.</i></typeparam>
        /// <param name="handler">🎆 <i>Previously registered callback handler to remove.</i></param>
        void Unsubscribe<T>(Action<T> handler) where T : struct;

        // ════════════════════════════════════════════════════════════════════════════════
        // PUBLISH
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎆 <b>Publishes</b> an event payload to the currently registered handlers for its event type.
        /// </summary>
        /// <typeparam name="T">📦 <i>Value-type event payload being published.</i></typeparam>
        /// <param name="eventData">📦 <i>Event payload instance supplied to the subscribed handlers.</i></param>
        void Publish<T>(T eventData) where T : struct;
    }
}
