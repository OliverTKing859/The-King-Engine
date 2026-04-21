namespace TKingEngine.Abstractions.Engine.Core.Window
{
    public sealed class OpenGLSettings
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets or initializes the major version number of the OpenGL context.
        /// Default: 4 (OpenGL 4.x)
        /// </summary>
        public int GLMajorVersion { get; init; } = 4;

        /// <summary>
        /// Gets or initializes the minor version number of the OpenGL context.
        /// Default: 6 (OpenGL 4.6)
        /// </summary>
        public int GLMinorVersion { get; init; } = 6;

        public bool DebugContext { get; init; }
    }
}