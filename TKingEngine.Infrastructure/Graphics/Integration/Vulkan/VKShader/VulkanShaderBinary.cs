using Silk.NET.Vulkan;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Internal.Shader.Artifacts;
using TKingEngine.Internal.Shader.Domain;
using TKingEngine.Internal.Shader.Stage;

using TKingEngine.Neutral.Graphics.Shader;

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
        private readonly        ILogger     _logger;
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        private static readonly string      LogContext = nameof(VulkanShaderBinary);

        private readonly Vk             _vkApi;
        private readonly VkDeviceHandle _vkDevice;
        private          bool           _isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>🔑 Native Vulkan shader module handle.</summary>
        public ShaderModule Handle { get; private set; }

        public ShaderArtifactId ArtifactId { get; }

        public ShaderStage Stage { get; }

        public string EntryPoint { get; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     Creates a <c>VkShaderModule</c> from the backend-neutral <see cref="CompiledShaderArtifact"/> data object.
        /// </summary>
        public VulkanShaderBinary(
            Vk                     vkApi,
            VkDeviceHandle         vkDevice,
            CompiledShaderArtifact shaderBinary,
            ILogger                logger
            )
        {
            this._vkApi    = vkApi;
            this._vkDevice = vkDevice;
            this._logger   = logger;

            ArgumentNullException.ThrowIfNull(shaderBinary);
            ArtifactId = shaderBinary.Id;
            Stage      = shaderBinary.Stage;
            EntryPoint = shaderBinary.EntryPoint;

            Handle = CreateVkShaderModule(shaderBinary);
        }

        /// <summary>
        /// Creates a native module from the contract/artifact pair and verifies that
        /// the immutable description has not drifted from the artifact metadata.
        /// </summary>
        public VulkanShaderBinary(
            Vk                              vkApi,
            VkDeviceHandle                  vkDevice,
            GraphicsShaderModuleDescription description,
            CompiledShaderArtifact          shaderBinary,
            ILogger                         logger
            )
            : this(vkApi, vkDevice, Validate(description, shaderBinary), logger)
        {
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════

        public void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;

            if (Handle.Handle != 0)
                _vkApi.DestroyShaderModule(
                    _vkDevice,
                    Handle,
                    null
                    );
        }

        private static CompiledShaderArtifact Validate(
            GraphicsShaderModuleDescription description,
            CompiledShaderArtifact          artifact
            )
        {
            ArgumentNullException.ThrowIfNull(description);
            ArgumentNullException.ThrowIfNull(artifact);
            if (description.Artifact != artifact.Id)
                throw new InvalidOperationException(
                    "The shader module description does not reference the supplied artifact."
                    );

            if (description.Stage != artifact.Stage)
                throw new InvalidOperationException(
                    "The shader module description stage does not match the supplied artifact."
                    );

            if (!string.Equals(
                description.EntryPoint,
                artifact.EntryPoint,
                StringComparison.Ordinal
                ))
                throw new InvalidOperationException(
                    "The shader module description entry point does not match the supplied artifact."
                    );

            if (!string.Equals(
                description.Format.Value,
                artifact.Format.Value,
                StringComparison.OrdinalIgnoreCase
                ))
                throw new InvalidOperationException(
                    "The shader module description format does not match the supplied artifact."
                    );

            return artifact;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // PRIVATE
        // ════════════════════════════════════════════════════════════════════════════════

        private ShaderModule CreateVkShaderModule(CompiledShaderArtifact shaderBinary)
        {
            byte[] bytes = shaderBinary.Bytecode.ToArray();

            if (bytes.Length == 0 || bytes.Length % sizeof(uint) != 0)
                throw new InvalidOperationException(
                    "Vulkan shader module bytecode must be non-empty and 32-bit word aligned."
                    );

            if (!string.Equals(
                shaderBinary.BinaryFormat,
                "SPIR-V",
                StringComparison.OrdinalIgnoreCase
                ))
                throw new NotSupportedException(
                    $"The Vulkan backend only accepts SPIR-V shader artifacts, not '{shaderBinary.BinaryFormat}'."
                    );

            fixed (byte* ptr = bytes)
            {
                var createInfo = new ShaderModuleCreateInfo
                {
                    SType = StructureType.ShaderModuleCreateInfo,
                    CodeSize = (nuint)bytes.Length,
                    PCode = (uint*)ptr
                };

                Result result = _vkApi.CreateShaderModule(
                    _vkDevice, &createInfo, null, out ShaderModule module
                    );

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
    }
}
