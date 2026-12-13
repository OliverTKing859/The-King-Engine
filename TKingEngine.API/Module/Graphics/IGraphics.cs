namespace TKingEngine.API.Module.Graphics
{
    /// <summary>Render debug visualization mode.</summary>
    /// <summary>
    ///     🎨 Public game-facing graphics service contract.
    /// </summary>
    public interface IGraphics
    {
        /// <summary>
        ///     Gets or sets the active render debug visualization mode.
        ///     Toggling this from the game thread is safe; the render thread reads it atomically.
        /// </summary>
        /// <summary>Gets or sets vertex marker rendering (F9).</summary>
        bool VerticesEnabled { get; set; }

        /// <summary>Gets or sets index-defined wireframe rendering (F10).</summary>
        bool WireframeEnabled { get; set; }

        /// <summary>Gets or sets normal material and texture sampling (F8).</summary>
        bool TexturesEnabled { get; set; }

        /// <summary>Toggles vertex marker rendering.</summary>
        void ToggleVertices();

        /// <summary>Toggles index-defined wireframe rendering.</summary>
        void ToggleWireframe();

        /// <summary>Toggles normal material and texture sampling.</summary>
        void ToggleTextures();
    }
}
