namespace TKingEngine.Abstractions.Infrastructure.Graphics.Backend.Settings
{
    /// <summary>
    ///     🏛️ Abstract base configuration contract for graphics backends passed during surface and context creation.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Serves as the polymorphic base type for backend-specific graphics configurations
    ///         such as OpenGL or Vulkan settings containers.
    ///     </para>
    ///
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="TKingEngine.Abstractions.Infrastructure.Graphics.API.Vulkan.Settings.VulkanSettings"/>
    ///         <seealso cref="TKingEngine.Abstractions.Infrastructure.Graphics.API.OpenGL.Settings.OpenGLSettings"/>
    ///     </para>
    /// </remarks>
    public abstract class GraphicsBackendSettings { }
}
