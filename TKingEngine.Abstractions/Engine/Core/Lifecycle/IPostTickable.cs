namespace TKingEngine.Abstractions.Engine.Core.Lifecycle
{
    /// <summary>
    /// Defines logic that is executed after the main update tick.
    /// </summary>
    /// <remarks>
    /// <see cref="IPostTickable"/> is invoked after <see cref="ITickable"/>.
    /// 
    /// Typical use cases:
    /// - Cleanup operations
    /// - State synchronization
    /// - Event dispatching
    /// </remarks>
    public interface IPostTickable
    {
        /// <summary>
        /// Executes logic after the main tick update.
        /// </summary>
        /// <param name="delta">
        /// The elapsed time in seconds since the last frame.
        /// </param>
        void TickPost(double delta);
    }
}
