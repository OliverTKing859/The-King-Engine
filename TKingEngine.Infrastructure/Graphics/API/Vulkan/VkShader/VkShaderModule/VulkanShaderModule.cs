using Silk.NET.Vulkan;

using System;
using System.IO;

using TKingEngine.Abstractions.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkShader.VkShaderModule
{
    /// <summary>
    ///     Loads a compiled SPIR-V shader from disk and creates
    ///     a native Vulkan <c>VkShaderModule</c>.
    /// </summary>
    /// <remarks>
    ///     This class owns exactly one Vulkan shader module handle.
    ///
    ///     Supported shader types include:
    ///     <list type="bullet">
    ///         <item><description>Vertex shaders</description></item>
    ///         <item><description>Fragment shaders</description></item>
    ///         <item><description>Geometry shaders</description></item>
    ///         <item><description>Compute shaders</description></item>
    ///     </list>
    ///
    ///     Shader compilation is performed externally.
    ///     This class only loads precompiled SPIR-V binaries.
    /// </remarks>
    internal sealed unsafe class VulkanShaderModule : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string      LogContext  = "ShaderModule";

        // ═══ Silk.NET Vulkan API reference
        private readonly Vk     vkApi;
        // ═══ Logical device for swapchain creation
        private readonly Device vkDevice;

        // ═══ Disposal guard
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════
        // PUBLIC PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Gets the native Vulkan <c>VkShaderModule</c> handle.
        ///     Valid until <see cref="Dispose"/> is called.
        /// </summary>
        public ShaderModule Handle { get; private set; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of <see cref="VulkanShaderModule"/>
        ///     and creates a Vulkan shader module from a SPIR-V file.
        /// </summary>
        /// <param name="vkApi">
        ///     Vulkan API entry point.
        /// </param>
        /// <param name="vkDevice">
        ///     Logical Vulkan device.
        /// </param>
        /// <param name="shaderPath">
        ///     Path to the compiled SPIR-V shader file.
        /// </param>
        /// <param name="logger">
        ///     Engine logger.
        /// </param>
        /// <exception cref="FileNotFoundException">
        ///     Thrown when the shader file does not exist.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when Vulkan shader module creation fails.
        /// </exception>
        public VulkanShaderModule(
            Vk      vkApi,
            Device  vkDevice,
            string  shaderPath,
            ILogger logger
            )
        {
            this.vkApi    = vkApi;
            this.vkDevice = vkDevice;
            this.logger   = logger;

            Create(shaderPath);

            logger.Info(
                LogCategory,
                LogContext,
                $"Shader module loaded successfully: {Path.GetFileName(shaderPath)}"
            );
        }

        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Loads a SPIR-V binary from disk and creates
        ///     the Vulkan shader module.
        /// </summary>
        /// <param name="shaderPath">
        ///     Path to the compiled SPIR-V shader.
        /// </param>
        /// <exception cref="FileNotFoundException">
        ///     Thrown when the shader file cannot be found.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when Vulkan fails to create the shader module.
        /// </exception>
        private void Create(string shaderPath)
        {
            logger.Debug(
                LogCategory,
                LogContext,
                $"Loading shader: {shaderPath}"
            );

            if (!File.Exists(shaderPath))
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"Shader file not found: {shaderPath}"
                );

                throw new FileNotFoundException(
                    $"{LogCategory}:{LogContext} Shader file not found.",
                    shaderPath
                );
            }

            byte[] shaderCode =
                File.ReadAllBytes(shaderPath);

            fixed (byte* shaderCodePtr = shaderCode)
            {
                ShaderModuleCreateInfo shaderModuleCreateInfo = new()
                {
                    SType = StructureType.ShaderModuleCreateInfo,

                    CodeSize = (nuint)shaderCode.Length,

                    PCode = (uint*)shaderCodePtr
                };

                if (vkApi.CreateShaderModule(
                    vkDevice,
                    &shaderModuleCreateInfo,
                    null,
                    out ShaderModule shaderModule) != Result.Success)
                {
                    logger.Error(
                        LogCategory,
                        LogContext,
                        $"Failed to create shader module: {shaderPath}"
                    );

                    throw new InvalidOperationException(
                        $"{LogCategory}:{LogContext} Failed to create shader module: {shaderPath}"
                    );
                }

                Handle = shaderModule;

                logger.Debug(
                    LogCategory,
                    LogContext,
                    $"Loaded shader file ({shaderCode.Length} bytes)."
                );
            }

            logger.Debug(
                LogCategory,
                LogContext,
                $"VkShaderModule created: {shaderPath}"
            );

            // ════════════════════════════════════════════════════════════
            // ═══ TODO:
            //
            // ═══ Shader Reflection
            // ═══ Automatic descriptor discovery from SPIR-V.
            //
            // ═══ Shader Hot Reloading
            // ═══ Rebuild pipelines when shader files change.
            //
            // ═══ Shader Cache
            // ═══ Avoid redundant disk reads.
            //
            // ═══ Shader Variant System
            // ═══ Compile material and feature permutations.
            //
            // ═══ Compute Shader Support
            // ═══ Dedicated compute pipelines.
            //
            // ═══ Pipeline Library Integration
            // ═══ Faster graphics pipeline creation.
            // ════════════════════════════════════════════════════════════
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Dispose()
        {
            if (isDisposed)
                return;

            if (Handle.Handle != 0)
            {
                vkApi.DestroyShaderModule(
                    vkDevice,
                    Handle,
                    null
                );

                Handle = default;
            }

            isDisposed = true;

            logger.Debug(
                LogCategory,
                LogContext,
                "Destroyed Vulkan shader module."
            );
        }
    }
}
