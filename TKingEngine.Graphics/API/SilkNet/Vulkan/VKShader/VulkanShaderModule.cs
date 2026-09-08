using Silk.NET.Vulkan;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using InternalShaderModule = TKingEngine.Internal.Graphics.Shader.ShaderBinary;

namespace TKingEngine.Graphics.API.SilkNet.Vulkan.VKShader
{
    /// <summary>
    ///     🔩 Owns a native <c>VkShaderModule</c> created from a TKE-internal
    ///     <see cref="TKingEngine.Internal.Module.Shader.ShaderModule"/>.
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
        private readonly Device vkDevice;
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
        ///     Creates a <c>VkShaderModule</c> from a TKE-internal <see cref="InternalShaderModule"/>.
        ///     Reads <c>SpirvBytes</c> via <c>InternalsVisibleTo</c> on <c>TKingEngine.Internal</c>.
        /// </summary>
        public VulkanShaderBinary(
            Vk vkApi,
            Device vkDevice,
            InternalShaderModule shaderModule,
            ILogger logger)
        {
            this.vkApi = vkApi;
            this.vkDevice = vkDevice;
            this.logger = logger;

            Handle = CreateVkShaderModule(shaderModule);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PRIVATE
        // ════════════════════════════════════════════════════════════════════════════════

        private ShaderModule CreateVkShaderModule(InternalShaderModule shaderModule)
        {
            // SpirvBytes is internal – accessible here via InternalsVisibleTo
            byte[] bytes = shaderModule.SpirvBytes.ToArray();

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
                        $"vkCreateShaderModule failed for '{shaderModule.Name}'. Result: {result}"
                    );

                    throw new InvalidOperationException(
                        $"{LogCategory}:{LogContext} vkCreateShaderModule failed " +
                        $"for '{shaderModule.Name}'. Result: {result}"
                    );
                }

                logger.Debug(
                    LogCategory,
                    LogContext,
                    $"VkShaderModule created: '{shaderModule.Name}' [{shaderModule.Stage}]"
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
