using Silk.NET.Vulkan;
using VkDeviceHandle = global::Silk.NET.Vulkan.Device;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.Internal.Shader.Artifacts;

namespace TKingEngine.Graphics.API.SilkNet.Vulkan.VKShader
{
    /// <summary>
    ///     🔩 Owns a native <c>VkShaderModule</c> created from a backend-neutral
    ///     <see cref="CompiledShaderArtifact"/>.
    /// </summary>
    /// <remarks>
    ///     This is the only place in the entire engine where <c>VkShaderModule</c> is created.
    ///     Game code and TKE-internal code never see this type.
    /// </remarks>
    internal sealed unsafe class VulkanShaderBinary : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly ILogger logger;
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        private static readonly string LogContext = nameof(VulkanShaderBinary);

        private readonly Vk vkApi;
        private readonly VkDeviceHandle vkDevice;
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>🔑 Native Vulkan shader module handle.</summary>
        public ShaderModule Handle { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     Creates a <c>VkShaderModule</c> from the backend-neutral <see cref="CompiledShaderArtifact"/> data object.
        /// </summary>
        public VulkanShaderBinary(
            Vk vkApi,
            VkDeviceHandle vkDevice,
            CompiledShaderArtifact shaderBinary,
            ILogger logger)
        {
            this.vkApi = vkApi;
            this.vkDevice = vkDevice;
            this.logger = logger;

            Handle = CreateVkShaderModule(shaderBinary);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PRIVATE
        // ════════════════════════════════════════════════════════════════════════════════

        private ShaderModule CreateVkShaderModule(CompiledShaderArtifact shaderBinary)
        {
            byte[] bytes = shaderBinary.Bytecode.ToArray();

            fixed (byte* ptr = bytes)
            {
                var createInfo = new ShaderModuleCreateInfo
                {
                    SType = StructureType.ShaderModuleCreateInfo,
                    CodeSize = (nuint)bytes.Length,
                    PCode = (uint*)ptr
                };

                Result result = vkApi.CreateShaderModule(
                    vkDevice, &createInfo, null, out ShaderModule module);

                if (result != Result.Success)
                {
                    logger.Error(
                        LogCategory,
                        LogContext,
                        $"vkCreateShaderModule failed for '{shaderBinary.Name}'. Result: {result}"
                    );

                    throw new InvalidOperationException(
                        $"{LogCategory}:{LogContext} vkCreateShaderModule failed " +
                        $"for '{shaderBinary.Name}'. Result: {result}"
                    );
                }

                logger.Debug(
                    LogCategory,
                    LogContext,
                    $"VkShaderModule created: '{shaderBinary.Name}' [{shaderBinary.Stage}]"
                );

                return module;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════

        public void Dispose()
        {
            if (isDisposed) return;
            isDisposed = true;

            if (Handle.Handle != 0)
                vkApi.DestroyShaderModule(vkDevice, Handle, null);
        }
    }
}
