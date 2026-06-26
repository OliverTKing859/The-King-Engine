using Silk.NET.Core.Native;
using Silk.NET.Vulkan;

using System;

using TKingEngine.Abstractions.Infrastructure.Logger;

using TKingEngine.Infrastructure.Graphics.API.Vulkan.VkResource.VkVertex;

namespace TKingEngine.Infrastructure.Graphics.API.Vulkan.VkPipeline.VkGraphicsPipeline
{
    /// <summary>
    ///     Represents a complete Vulkan graphics pipeline including pipeline layout,
    ///     shader stages, fixed-function state, and render pass binding.
    /// </summary>
    /// <remarks>
    ///     This pipeline defines the GPU execution configuration for rendering:
    ///     vertex processing, rasterization, fragment shading, and output blending.
    ///     <para>
    ///         The pipeline is tightly bound to a specific render pass and must be recreated
    ///         when render pass or swapchain configuration changes.
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanGraphicsPipeline : IDisposable
    {
        // ════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════
        // ═══ Console Logger
        private readonly        ILogger     logger;
        // ═══ Logging Category
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;
        // ═══ Logging Context
        private static readonly string LogContext = "GraphicsPipeline";

        // ═══ Silk.NET Vulkan API reference
        private readonly Vk     vkApi;
        // ═══ Logical device for swapchain creation
        private readonly Device vkDevice;

        // ════════════════════════════════════════════════════════════
        // PUBLIC PROPERTIES
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Native Vulkan graphics pipeline handle.
        /// </summary>
        public Pipeline       Handle { get; private set; }
        /// <summary>
        ///     Pipeline layout defining descriptor sets and push constants.
        /// </summary>
        public PipelineLayout Layout { get; private set; }

        // ════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Initializes a new instance of the <see cref="VulkanGraphicsPipeline"/> class
        ///     and creates the Vulkan pipeline layout together with the graphics pipeline.
        /// </summary>
        /// <remarks>
        ///     The created graphics pipeline is bound to the specified render pass and
        ///     shader modules. It defines the fixed-function rendering state used for
        ///     rasterization, blending, viewport handling, and vertex processing.
        ///     <para>
        ///         The pipeline remains valid until <see cref="Dispose"/> is called.
        ///     </para>
        /// </remarks>
        /// <param name="vkApi">
        ///     Vulkan API entry point used for pipeline creation.
        /// </param>
        /// <param name="vkDevice">
        ///     Logical Vulkan device that owns the created resources.
        /// </param>
        /// <param name="renderPass">
        ///     Render pass that this graphics pipeline is compatible with.
        /// </param>
        /// <param name="vertexShader">
        ///     Compiled vertex shader module.
        /// </param>
        /// <param name="fragmentShader">
        ///     Compiled fragment shader module.
        /// </param>
        /// <param name="logger">
        ///     Engine logger used for diagnostics and error reporting.
        /// </param>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when pipeline layout or graphics pipeline creation fails.
        /// </exception>
        public VulkanGraphicsPipeline(
            Vk           vkApi,
            Device       vkDevice,
            RenderPass   renderPass,
            ShaderModule vertexShader,
            ShaderModule fragmentShader,
            ILogger      logger
            )
        {
            this.vkApi    = vkApi;
            this.vkDevice = vkDevice;
            this.logger   = logger;

            logger.Info(
                LogCategory,
                LogContext,
                "Creating Vulkan GraphicsPipeline..."
            );

            CreatePipelineLayout();

            CreateGraphicsPipeline(
                renderPass,
                vertexShader,
                fragmentShader
            );

            logger.Info(
                LogCategory,
                LogContext,
                "Vulkan GraphicsPipeline created successfully."
            );
        }

        // ════════════════════════════════════════════════════════════
        // PIPELINE LAYOUT
        // ════════════════════════════════════════════════════════════
        private void CreatePipelineLayout()
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Creating pipeline layout."
            );

            PipelineLayoutCreateInfo pipelineLayoutCreateInfo = new()
            {
                SType = StructureType.PipelineLayoutCreateInfo
            };

            Result result = vkApi.CreatePipelineLayout(
                vkDevice,
                &pipelineLayoutCreateInfo,
                null,
                out PipelineLayout pipelineLayout
            );

            if (result != Result.Success)
            {
                logger.Error(
                    LogCategory,
                    LogContext,
                    $"Pipeline layout creation failed: {result}"
                );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Pipeline layout creation failed: {result}");
            }

            Layout = pipelineLayout;

            logger.Debug(
                LogCategory,
                LogContext,
                "Pipeline layout created."
            );
        }

        // ════════════════════════════════════════════════════════════
        // GRAPHICS PIPELINE
        // ════════════════════════════════════════════════════════════
        private void CreateGraphicsPipeline(
            RenderPass   renderPass,
            ShaderModule vertexShader,
            ShaderModule fragmentShader
            )
        {
            logger.Debug(
                LogCategory,
                LogContext,
                "Creating graphics pipeline."
            );

            byte* entryPoint = (byte*)SilkMarshal.StringToPtr("main");


            VertexInputBindingDescription bindingDescription =
                VulkanVertexDescription.GetBindingDescription();

            VertexInputAttributeDescription[] attributeDescription =
                VulkanVertexDescription.GetAttributeDescriptions();

            fixed (VertexInputAttributeDescription* attributePtr = attributeDescription)
            {
                PipelineShaderStageCreateInfo vertexStage = new()
                {
                    SType  = StructureType.PipelineShaderStageCreateInfo,
                    Stage  = ShaderStageFlags.VertexBit,
                    Module = vertexShader,
                    PName  = entryPoint
                };

                PipelineShaderStageCreateInfo fragmentStage = new()
                {
                    SType  = StructureType.PipelineShaderStageCreateInfo,
                    Stage  = ShaderStageFlags.FragmentBit,
                    Module = fragmentShader,
                    PName  = entryPoint
                };

                PipelineShaderStageCreateInfo* shaderStages = stackalloc[]
                {
                    vertexStage,
                    fragmentStage
                };

                PipelineVertexInputStateCreateInfo vertexInput = new()
                {
                    SType                           = StructureType.PipelineVertexInputStateCreateInfo,

                    VertexBindingDescriptionCount   = 1,
                    PVertexBindingDescriptions      = &bindingDescription,

                    VertexAttributeDescriptionCount = (uint)attributeDescription.Length,
                    PVertexAttributeDescriptions    = attributePtr
                };

                PipelineInputAssemblyStateCreateInfo inputAssembly = new()
                {
                    SType    = StructureType.PipelineInputAssemblyStateCreateInfo,
                    Topology = PrimitiveTopology.TriangleList
                };

                DynamicState* dynamicStates = stackalloc[]
                {
                    DynamicState.Viewport,
                    DynamicState.Scissor
                };

                PipelineDynamicStateCreateInfo dynamicState = new()
                {
                    SType = StructureType.PipelineDynamicStateCreateInfo,
                    DynamicStateCount = 2,
                    PDynamicStates = dynamicStates
                };

                PipelineViewportStateCreateInfo viewportState = new()
                {
                    SType         = StructureType.PipelineViewportStateCreateInfo,

                    ViewportCount = 1,
                    ScissorCount  = 1
                };

                PipelineRasterizationStateCreateInfo rasterizar = new()
                {
                    SType       = StructureType.PipelineRasterizationStateCreateInfo,

                    PolygonMode = PolygonMode.Fill,
                    CullMode    = CullModeFlags.BackBit,
                    FrontFace   = FrontFace.CounterClockwise,
                    LineWidth   = 1.0f
                };

                PipelineMultisampleStateCreateInfo multisampling = new()
                {
                    SType                = StructureType.PipelineMultisampleStateCreateInfo,

                    RasterizationSamples = SampleCountFlags.Count1Bit
                };

                PipelineColorBlendAttachmentState blendAttachment = new()
                {
                    ColorWriteMask =
                        ColorComponentFlags.RBit |
                        ColorComponentFlags.GBit |
                        ColorComponentFlags.BBit |
                        ColorComponentFlags.ABit
                };

                PipelineColorBlendStateCreateInfo colorBlending = new()
                {
                    SType = StructureType.PipelineColorBlendStateCreateInfo,

                    AttachmentCount = 1,

                    PAttachments = &blendAttachment
                };

                GraphicsPipelineCreateInfo graphicsPipelineCreateInfo = new()
                {
                    SType               = StructureType.GraphicsPipelineCreateInfo,

                    StageCount          = 2,
                    PStages             = shaderStages,

                    PVertexInputState   = &vertexInput,
                    PInputAssemblyState = &inputAssembly,
                    PDynamicState       = &dynamicState,
                    PViewportState      = &viewportState,
                    PRasterizationState = &rasterizar,
                    PMultisampleState   = &multisampling,
                    PColorBlendState    = &colorBlending,

                    Layout              = Layout,
                    RenderPass          = renderPass,
                    Subpass             = 0
                };

                Result result = vkApi.CreateGraphicsPipelines(
                    vkDevice,
                    default,
                    1,
                    &graphicsPipelineCreateInfo,
                    null,
                    out Pipeline pipeline
                    );
                if (result != Result.Success)
                {
                    logger.Error(
                        LogCategory,
                        LogContext,
                        $"Graphics pipeline creation failed: {result}"
                    );

                    throw new InvalidOperationException(
                        $"{LogCategory}:{LogContext} Graphics pipeline creation failed: {result}"
                    );
                }

                Handle = pipeline;

                logger.Debug(
                    LogCategory,
                    LogContext,
                    "Graphics pipeline created."
                );
            }

            SilkMarshal.Free((nint)entryPoint);
        }

        // ════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Dispose()
        {
            if (Handle.Handle != 0)
            vkApi.DestroyPipeline(
                vkDevice,
                Handle,
                null
            );

            if (Layout.Handle != 0)
            vkApi.DestroyPipelineLayout(
                vkDevice,
                Layout,
                null
            );

            Handle = default;
            Layout = default;

            logger.Debug(
                LogCategory,
                LogContext,
                "Graphics pipeline destroyed."
            );
        }

        // ════════════════════════════════════════════════════════════
        // ═══ TODO:
        //
        // ═══ Descriptor Set Layouts
        // ═══ Resource binding definitions for shaders.
        //
        // ═══ Descriptor Pools
        // ═══ Descriptor allocation and lifetime management.
        //
        // ═══ Descriptor Sets
        // ═══ Per-object, per-material and per-frame bindings.
        //
        // ═══ Uniform Buffers
        // ═══ Camera, transform and global shader data.
        //
        // ═══ Storage Buffers
        // ═══ Large GPU data sets and compute workloads.
        //
        // ═══ Texture Binding
        // ═══ Sampled images, texture arrays and samplers.
        //
        // ═══ Material System
        // ═══ Shader resource abstraction for engine materials.
        //
        // ═══ Push Constants
        // ═══ Small per-draw GPU data updates.
        //
        // ═══ Dynamic Viewport & Scissor
        // ═══ Swapchain resize without pipeline recreation.
        //
        // ═══ Depth Testing
        // ═══ Depth attachment and depth-stencil state.
        //
        // ═══ Multisampling (MSAA)
        // ═══ Anti-aliasing support.
        //
        // ═══ Pipeline Cache
        // ═══ Faster startup and pipeline creation.
        //
        // ═══ Multiple Render Passes
        // ═══ Deferred rendering and post-processing.
        //
        // ═══ HDR Rendering
        // ═══ High dynamic range output support.
        // ════════════════════════════════════════════════════════════
    }
}
