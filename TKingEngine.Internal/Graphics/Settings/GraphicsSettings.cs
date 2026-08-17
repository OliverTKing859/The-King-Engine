namespace TKingEngine.Internal.Graphics.Settings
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
    ///         <seealso cref="Graphics.API.Vulkan.Settings.VulkanSettings"/>
    ///         <seealso cref="Graphics.API.OpenGL.Settings.OpenGLSettings"/>
    ///     </para>
    /// </remarks>
    public abstract class GraphicsSettings { }
}
