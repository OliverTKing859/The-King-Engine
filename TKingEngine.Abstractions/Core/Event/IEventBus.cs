namespace TKingEngine.Abstractions.Core.Event
{
    /// <summary>
    ///     🤝 <b>Contract</b> for a lightweight publish/subscribe event system enabling decoupled engine communication.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The event bus abstraction provides a pub/sub messaging interface that allows independent
    ///         engine modules to communicate without establishing direct physical dependencies.
    ///     </para>
    ///     <para>
    ///         By restricting event payloads to value types (structs), implementations minimize heap allocations
    ///         and avoid unnecessary garbage collection pressure during frequent execution loops.
    ///     </para>
    /// </remarks>
    public interface IEventBus
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // SUBSCRIPTION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 Registers a target callback delegate to receive broadcasts of a specific struct event type.
        /// </summary>
        /// <typeparam name="T">The value-type event payload to listen for.</typeparam>
        /// <param name="handler">🎆 <i>Delegate invoked whenever the matching event type is published.</i></param>
        void Subscribe<T>(Action<T> handler) where T : struct;

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 Unregisters a previously added delegate subscription from a specific struct event type.
        /// </summary>
        /// <typeparam name="T">The value-type event payload to unsubscribe from.</typeparam>
        /// <param name="handler">🎆 <i>The active callback handler instance to remove.</i></param>
        void Unsubscribe<T>(Action<T> handler) where T : struct;

        // ════════════════════════════════════════════════════════════════════════════════
        // PUBLISH
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🎆 Synchronously broadcasts an event payload instance to all currently active subscribers.
        /// </summary>
        /// <typeparam name="T">The value-type event payload type to broadcast.</typeparam>
        /// <param name="eventData">📦 <i>The event instance containing state data for subscribers.</i></param>
        void Publish<T>(T eventData) where T : struct;
    }
}
