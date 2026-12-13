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
        /// <summary>Gets or sets triangle-edge overlay generated from mesh vertices (F9).</summary>
        bool VerticesEnabled { get; set; }

        /// <summary>Gets or sets index-referenced vertex marker visualization (F10).</summary>
        bool IndicesEnabled { get; set; }

        /// <summary>Gets or sets normal material and texture sampling (F8).</summary>
        bool TexturesEnabled { get; set; }

        /// <summary>Toggles triangle-edge overlay rendering.</summary>
        void ToggleVertices();

        /// <summary>Toggles index-referenced vertex marker visualization.</summary>
        void ToggleIndices();

        /// <summary>Toggles normal material and texture sampling.</summary>
        void ToggleTextures();
    }
}
