using Silk.NET.Vulkan;

using System;
using System.IO;
using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkShader.VkShaderModule
{
    /// <summary>
    ///     🧱 Creates and manages the lifetime of a native Vulkan
    ///     <see cref="ShaderModule"/> from a precompiled SPIR-V binary.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         💻 This class manages a single Vulkan shader module handle
    ///         created from a valid SPIR-V binary and destroys it during disposal.
    ///     </para>
    ///
    ///     <para>
    ///         The created shader module contains SPIR-V bytecode.
    ///         The shader stage assignment is defined later during graphics
    ///         or compute pipeline creation.
    ///     </para>
    ///
    ///     <para>
    ///         ⚠️ <i>Restrictions:</i> Shader compilation must be performed externally before loading. 
    ///         This component only accepts valid, precompiled SPIR-V binaries.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="Vk"/>
    ///         <seealso cref="Device"/>
    ///         <seealso cref="ShaderModule"/>
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanShaderModule : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console logger instance for diagnostic reporting.</i></summary>
        private readonly        ILogger     logger;
        /// <summary>📦 <i>Logging category for Vulkan graphics operations.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        /// <summary>🧭 <i>Logging context identifier for shader module execution.</i></summary>
        private static readonly string      LogContext  = "ShaderModule";

        /// <summary>🛠️ <i>Silk.NET Vulkan API function entry point.</i></summary>
        private readonly Vk     vkApi;
        /// <summary>🔌 <i>Logical Vulkan device handle used for module creation and destruction.</i></summary>
        private readonly Device vkDevice;

        /// <summary>🔽 <i>Disposal guard state flag.</i></summary>
        private bool isDisposed;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     💻 Gets the native Vulkan <see cref="ShaderModule"/> handle.
        /// </summary>
        /// <value>
        ///     The underlying <see cref="ShaderModule"/> object valid until <see cref="Dispose"/> is executed.
        /// </value>
        public ShaderModule Handle { get; private set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="VulkanShaderModule"/> class
        ///     by loading SPIR-V binary data and creating a Vulkan shader module.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         The constructor immediately triggers the internal loading phase and allocates the native
        ///         Vulkan resource on the specified logical device.
        ///     </para>
        /// </remarks>
        /// <param name="vkApi">🛠️ <i>Vulkan API function pointer container.</i></param>
        /// <param name="vkDevice">🔌 <i>Logical Vulkan device instance.</i></param>
        /// <param name="shaderPath">📂 <i>File path pointing to the precompiled SPIR-V binary.</i></param>
        /// <param name="logger">🖨️ <i>Logging service instance used for diagnostic messages.</i></param>
        /// <exception cref="FileNotFoundException">
        ///     💥 Thrown when the target shader binary does not exist at <paramref name="shaderPath"/>.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when the native Vulkan shader module creation call fails.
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

        // ════════════════════════════════════════════════════════════════════════════════
        // CREATE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     💻 Reads the SPIR-V binary from disk and invokes the native Vulkan API
        ///     to instantiate the underlying <see cref="ShaderModule"/>.
        /// </summary>
        /// <param name="shaderPath">📂 <i>File path to the compiled SPIR-V binary.</i></param>
        /// <exception cref="FileNotFoundException">
        ///     💥 Thrown when the target shader binary file cannot be found.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when Vulkan API returns a non-success result code during module creation.
        /// </exception>
        /// <exception cref="ArgumentNullException">
        ///     💥 Thrown when required constructor arguments are null.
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

            byte[] shaderCode = File.ReadAllBytes(shaderPath);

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

            // ════════════════════════════════════════════════════════════════════════════════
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
            // ════════════════════════════════════════════════════════════════════════════════
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Destroys the unmanaged native Vulkan <see cref="ShaderModule"/> handle
        ///     and releases associated resources.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         This method is idempotent. Calling it multiple times will not trigger 
        ///         redundant destruction calls on the Vulkan device.
        ///     </para>
        /// </remarks>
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
