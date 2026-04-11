namespace Create_your_Adventure.Source.KingsEngine.Core
{
    // ══════════════════════════════════════════════════
    // IGAME — interface between Engine and Game layer
    // ══════════════════════════════════════════════════
    /// <summary>
    /// Defines the contract for a game running on KingsEngine.
    /// The engine calls these methods at the appropriate lifecycle points.
    /// All game-specific logic (world, chunks, blocks, etc.) lives here.
    /// </summary>
    public interface IGame
    {
        /// <summary>
        /// Called once after all engine managers are initialized.
        /// Load game resources, create game systems, register lifecycle hooks.
        /// </summary>
        void OnLoad(EngineContext engine);

        /// <summary>
        /// Called every frame between Lifecycle.TickUpdate and Lifecycle.TickPostUpdate.
        /// Game logic: world updates, interaction, origin shift, etc.
        /// </summary>
        void OnUpdate(EngineContext engine, double deltaTime);

        /// <summary>
        /// Called every frame inside Renderer.BeginFrame / EndFrame.
        /// Game rendering: shader setup, atlas binding, mesh drawing, etc.
        /// </summary>
        void OnRender(EngineContext engine, double deltaTime);

        /// <summary>
        /// Called when the window closes, before engine systems are disposed.
        /// Dispose game-specific resources here.
        /// </summary>
        void OnClose();
    }
}
