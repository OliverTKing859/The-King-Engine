namespace Create_your_Adventure.Source.KingsEngine.Core
{
    /// <summary>
    /// Marks a system that requires one-time initialization after construction.
    /// Called during the engine's load phase, after all dependencies are wired.
    /// </summary>
    public interface IInitializable
    {
        /// <summary>
        /// Called once during the initialization phase.
        /// Use this to set up resources that depend on other systems.
        /// </summary>
        void Initialize();
    }
}
