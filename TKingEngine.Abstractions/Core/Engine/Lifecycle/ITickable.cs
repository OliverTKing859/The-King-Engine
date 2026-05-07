namespace TKingEngine.Abstractions.Core.Engine.Lifecycle
{
    /// <summary>
    /// Defines a contract for objects that require per-frame update logic.
    /// </summary>
    /// <remarks>
    /// This interface is part of the core engine lifecycle and is executed
    /// during the main update loop.
    /// 
    /// Implementations should contain time-dependent logic such as:
    /// - Game logic updates
    /// - Physics simulation steps
    /// - AI processing
    /// 
    /// Avoid heavy allocations or blocking operations inside <see cref="Tick(double)"/>.
    /// </remarks>
    public interface ITickable
    {
        /// <summary>
        /// Updates the state of the object using the provided delta time.
        /// </summary>
        /// <param name="deltaTime">
        /// The elapsed time in seconds since the last update tick.
        /// </param>
        void Tick(double deltaTime);
    }
}