namespace Create_your_Adventure.Source.KingsEngine.Core
{
    /// <summary>
    /// Marks a system that needs per-frame update logic.
    /// Called once per frame during the update phase.
    /// </summary>
    public interface ITickable
    {
        /// <summary>
        /// Called once per frame for update logic.
        /// </summary>
        /// <param name="deltaTime">Time elapsed since last frame in seconds.</param>
        void Tick(double deltaTime);
    }
}
