using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Backend.Settings;

namespace TKingEngine.Abstractions.Engine.Infrastructure.Graphics.API.OpenGL.Settings
{
    /// <summary>
    /// Defines configuration settings for the OpenGL context.
    /// </summary>
    /// <remarks>
    /// This configuration is consumed during window/context creation in the <see cref="TKingEngine.Infrastructure"/> layer.
    /// It allows fine-grained control over the graphics API version and debugging capabilities.
    /// </remarks>
    public sealed class OpenGLSettings : GraphicsBackendSettings
    {
        // ════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        /// Gets the requested major OpenGL version.
        /// </summary>
        /// <example>4 for OpenGL 4.x</example>
        public int GLMajorVersion { get; init; } = 4;

        /// <summary>
        /// Gets the requested minor OpenGL version.
        /// </summary>
        /// <example>6 for OpenGL 4.6</example>
        public int GLMinorVersion { get; init; } = 6;

        /// <summary>
        /// Gets a value indicating whether a debug context should be created.
        /// </summary>
        /// <remarks>
        /// When enabled, additional validation and debug callbacks can be used.
        /// This may reduce performance and should only be used during development.
        /// </remarks>
        public bool DebugContext { get; init; }
    }
}
