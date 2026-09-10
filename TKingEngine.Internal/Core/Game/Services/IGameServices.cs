using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Module.Material;
using TKingEngine.API.Module.Mesh;
using TKingEngine.API.Module.Shader;
using TKingEngine.API.Module.Texture;
using TKingEngine.API.Module.Texture.Format;
using TKingEngine.API.Module.Cursor;
using TKingEngine.API.Module.Input;

using TKingEngine.Core.Time.Timing;
using TKingEngine.API.Module.Assets;
using TKingEngine.API.Module.Graphics;

namespace TKingEngine.Internal.Core.Game.Services
{
    /// <summary>
    ///     🤝 <b>Contract</b> for the restricted game-facing service context exposing controlled engine subsystems.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Defines the architectural boundary between the engine infrastructure and the gameplay layer
    ///         by exposing a reduced projection of internal runtime systems.
    ///     </para>
    ///     <para>
    ///         This isolation guarantees layer separation, preventing game code from directly accessing internal engine machinery
    ///         such as native window handles or full engine orchestration state.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related interfaces and classes:</i>
    ///         <seealso cref="ILogger"/>
    ///         <seealso cref="IInput"/>
    ///         <seealso cref="ICursor"/>
    ///         <seealso cref="ITime"/>
    ///     </para>
    /// </remarks>
    public interface IGameServices
    {
        /// <summary>🖨️ Central logging service for diagnostic and runtime log output.</summary>
        ILogger Logger { get; }

        /// <summary>🎮 High-level input abstraction for querying device states and user inputs.</summary>
        IInput  Input  { get; }

        /// <summary>🖱️ Optional cursor controller managing platform-specific cursor behavior and visibility.</summary>
        ICursor Cursor { get; }

        /// <summary>🎨 Controlled access to the active graphics subsystem.</summary>
        IGraphics Graphics { get; }

        /// <summary>📦 Controlled access to the asset subsystem.</summary>
        IAssets Assets { get; }

        IMesh CreateMesh(string name, ReadOnlyMemory<byte> vertexData, ReadOnlyMemory<byte> indexData);

        ITexture CreateTexture(string name, uint width, uint height, TextureFormat format, uint mipLevels, ReadOnlyMemory<byte> data);

        IShader LoadShader(string path);

        IMaterial CreateMaterial(string name, IShader shader);

        /// <summary>⌛ Variable-step timing service exposing delta time and frame metrics for gameplay logic.</summary>
        ITime   Time   { get; }

        // ═══ 🚀 Planned specialized rendering interfaces.

        // ═══ IRenderer Renderer { get; }
        // ═══ IShader   Shader   { get; }
        // ═══ ITexture  Texture  { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // PLANNED ENGINE EXTENSIONS
        // ════════════════════════════════════════════════════════════════════════════════
        // ═══ IWorld    World    { get; }
        // ═══ IAudio    Audio    { get; }
    }
}
