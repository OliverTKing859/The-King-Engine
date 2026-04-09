namespace Create_your_Adventure.Source.KingsEngine.Core
{
    /// <summary>
    /// Marks a system that contributes to the render phase.
    /// Called once per frame during the render phase.
    /// </summary>
    public interface IRenderable
    {
        /// <summary>
        /// Called per frame for rendering logic.
        /// </summary>
        void Render();
    }
}
