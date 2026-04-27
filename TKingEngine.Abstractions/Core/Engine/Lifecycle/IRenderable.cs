namespace TKingEngine.Abstractions.Core.Engine.Lifecycle
{
    /// <summary>
    /// Defines a contract for objects that participate in the rendering pipeline.
    /// </summary>
    /// <remarks>
    /// This interface is called during the render phase of the engine loop.
    /// 
    /// The <see cref="Render(double)"/> method may be called independently of
    /// <see cref="ITickable"/> updates to support interpolation.
    /// 
    /// Implementations should:
    /// - Avoid modifying game state
    /// - Only perform rendering-related logic
    /// - Use interpolation where applicable
    /// </remarks>
    public interface IRenderable
    {
        /// <summary>
        /// Renders the object using an interpolation factor.
        /// </summary>
        /// <param name="alpha">
        /// Interpolation factor between the previous and current state (0.0 - 1.0).
        /// </param>
        void Render(double alpha);
    }
}
