using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Mesh;

using TKingEngine.Mathematics.Albredo;

namespace TKingEngine.API.Module.Renderer
{
    /// <summary>
    ///     Public renderer abstraction for the game.
    /// </summary>
    public interface IRenderer
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // RENDER SUBMISSION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Submits a mesh/material pair as a render intent for the current frame.
        /// </summary>
        void Submit(IMesh mesh, IMaterial material);

        void Submit(
            IMesh         mesh,
            IMaterial     material,
            Mat4x4<float> model
            );
    }
}
