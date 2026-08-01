using TKingEngine.Abstractions.Core.Time;
using TKingEngine.Abstractions.Infrastructure.Logger;
using TKingEngine.Abstractions.Module.Cursor.API;
using TKingEngine.Abstractions.Module.Input.API;

namespace TKingEngine.Abstractions.Core.Game.Context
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
        ILogger  Logger { get; }

        /// <summary>🎮 High-level input abstraction for querying device states and user inputs.</summary>
        IInput   Input  { get; }

        /// <summary>🖱️ Optional cursor controller managing platform-specific cursor behavior and visibility.</summary>
        ICursor? Cursor { get; }

        /// <summary>⌛ Variable-step timing service exposing delta time and frame metrics for gameplay logic.</summary>
        ITime    Time   { get; }

        // ═══ 🚀 Planned rendering interface (currently disabled / under design).

        // ═══ IRenderer Renderer { get; }
        // ═══ IShader   Shader   { get; }
        // ═══ ITexture  Texture  { get; }
        // ═══ IMesh     Mesh     { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // PLANNED ENGINE EXTENSIONS
        // ════════════════════════════════════════════════════════════════════════════════
        // ═══ IWorld    World    { get; }
        // ═══ IAudio    Audio    { get; }
    }
}
