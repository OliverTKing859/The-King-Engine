namespace TKingEngine.Abstractions.Core.Engine.Lifecycle
{
    /// <summary>
    /// Defines logic that is executed before the main update tick.
    /// </summary>
    /// <remarks>
    /// <see cref="IPreTickable"/> is invoked before <see cref="ITickable"/>.
    /// 
    /// Typical use cases:
    /// - Input collection
    /// - State preparation
    /// - Resetting frame-specific data
    /// </remarks>
    public interface IPreTickable
    {
        /// <summary>
        /// Executes logic before the main tick update.
        /// </summary>
        /// <param name="delta">
        /// The elapsed time in seconds since the last frame.
        /// </param>
        void TickPre(double delta);
    }
}
