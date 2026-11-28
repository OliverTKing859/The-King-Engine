using TKingEngine.Internal.Graphics.Settings;

namespace TKingEngine.Infrastructure.Graphics.Integration.OpenGL.Settings
{
    /// <summary>
    ///     📦 Configuration settings container for initializing the OpenGL graphics context.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Consumed during graphics context and surface initialization.
    ///         Allows fine-grained control over API target versions and diagnostic debug contexts.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="GraphicsSettings"/>
    ///     </para>
    /// </remarks>
    internal sealed class OpenGLSettings : GraphicsSettings
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 Requested major OpenGL API version.</summary>
        public int GLMajorVersion { get; init; } = 4;
        /// <summary>📦 Requested minor OpenGL API version.</summary>
        public int GLMinorVersion { get; init; } = 6;

        /// <summary>🎚️ Enables or disables the creation of an OpenGL diagnostic debug context.</summary>
        public bool DebugContext  { get; init; }
    }
}
