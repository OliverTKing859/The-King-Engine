using Silk.NET.Vulkan;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Shader.Artifacts;

using VkDeviceHandle = Silk.NET.Vulkan.Device;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VKShader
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
        private readonly ILogger _logger;
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        private static readonly string LogContext = nameof(VulkanShaderBinary);

        private readonly Vk _vkApi;
        private readonly VkDeviceHandle _vkDevice;
        private bool _isDisposed;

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
            this._vkApi = vkApi;
            this._vkDevice = vkDevice;
            this._logger = logger;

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

                Result result = _vkApi.CreateShaderModule(
                    _vkDevice, &createInfo, null, out ShaderModule module);

                if (result != Result.Success)
                {
                    _logger.Error(
                        LogCategory,
                        LogContext,
                        $"vkCreateShaderModule failed for '{shaderBinary.Name}'. Result: {result}"
                    );

                    throw new InvalidOperationException(
                        $"{LogCategory}:{LogContext} vkCreateShaderModule failed " +
                        $"for '{shaderBinary.Name}'. Result: {result}"
                    );
                }

                _logger.Debug(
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
            if (_isDisposed) return;
            _isDisposed = true;

            if (Handle.Handle != 0)
                _vkApi.DestroyShaderModule(_vkDevice, Handle, null);
        }
    }
}
