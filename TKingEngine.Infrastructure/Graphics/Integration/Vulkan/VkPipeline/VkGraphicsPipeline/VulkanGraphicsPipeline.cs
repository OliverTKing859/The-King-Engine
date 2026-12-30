using Silk.NET.Core.Native;
using Silk.NET.Vulkan;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;

using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkResource.VkVertex;

using TKingEngine.Neutral.Graphics.Pipeline;
using TKingEngine.Neutral.Graphics.Shader.Pipeline.State;

using VkDeviceHandle = Silk.NET.Vulkan.Device;
using VulkanPipeline = Silk.NET.Vulkan.Pipeline;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkPipeline.VkGraphicsPipeline
{
    /// <summary>
    ///     🐍 Encapsulates a native Vulkan graphics pipeline state object,
    ///     managing shader stages, fixed-function configuration,
    ///     and pipeline resource layout definitions.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This class coordinates the complete GPU execution pipeline for rendering operations,
    ///         including vertex input layout processing, rasterization settings, fragment shading,
    ///         dynamic state tracking, and output color blending.
    ///     </para>
    ///     <para>
    ///         The pipeline is compatible with a specific render pass and subpass.
    ///         It must be recreated when incompatible render pass configurations
    ///         or pipeline states change.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="VulkanVertexDescription"/>
    ///         <seealso cref="RenderPass"/>
    ///         <seealso cref="ShaderModule"/>
    ///     </para>
    /// </remarks>
    internal sealed unsafe class VulkanGraphicsPipeline : IDisposable
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🖨️ <i>Console Logger.</i></summary>
        private readonly ILogger                   _logger;
        private readonly bool                      _blendedPipeline;
        private readonly bool                      _alphaBlend;
        private readonly bool                      _cullBack;
        private readonly bool                      _ownsPipelineLayout = true;
        private readonly GraphicsPolygonMode       _polygonMode;
        private readonly GraphicsPrimitiveTopology _topology;
        private          int                       _recordingUsers;

        /// <summary>📦 <i>Logging Category.</i></summary>
        private static readonly LogCategory LogCategory = LogCategory.Vulkan;

        /// <summary>🧭 <i>Logging Context.</i></summary>
        private static readonly string LogContext = "GraphicsPipeline";

        /// <summary>🛠️ <i>Silk.NET Vulkan API function table reference.</i></summary>
        private readonly Vk     _vkApi;

        /// <summary>🔌 <i>Logical Vulkan device owning pipeline resources.</i></summary>
        private readonly VkDeviceHandle _vkDevice;

        // ════════════════════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🐍 Native Vulkan graphics pipeline handle.</summary>
        public VulkanPipeline Handle { get; private set; }
        public bool IsValid => Handle.Handle != 0;
        public bool IsDisposed { get; private set; }

        /// <summary>📖 Pipeline layout handle defining resource bindings and push constants.</summary>
        public PipelineLayout Layout { get; private set; }
        public VulkanPipelineLayout? ContractLayout { get; }
        public DescriptorSetLayout? ContractDescriptorSetLayout
            => ContractLayout is { SetLayouts.Count: > 0 } layout ? layout.SetLayouts[0] : null;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐣 Initializes a new instance of the <see cref="VulkanGraphicsPipeline"/> class
        ///     and constructs the underlying Vulkan pipeline layout and graphics pipeline state.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         Links shader stages, pipeline layout,
        ///         vertex input configuration and render pass compatibility
        ///         into a single Vulkan graphics pipeline object.
        ///     </para>
        ///     <para>
        ///         The allocated pipeline state remains active and valid until explicitly freed via <see cref="Dispose"/>.
        ///     </para>
        /// </remarks>
        /// <param name="vkApi">🛠️ <i>Vulkan API entry point used for pipeline creation.</i></param>
        /// <param name="vkDevice">🔌 <i>Logical device responsible for owning the allocated GPU state.</i></param>
        /// <param name="renderPass">🛣️ <i>Render pass instance compatible with this graphics pipeline.</i></param>
        /// <param name="vertexShader">💻 <i>Compiled vertex shader module for geometry processing.</i></param>
        /// <param name="fragmentShader">💻 <i>Compiled fragment shader module for pixel shading.</i></param>
        /// <param name="logger">🖨️ <i>Logging service instance used for operational diagnostics.</i></param>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when pipeline layout creation or graphics pipeline instantiation fails.
        /// </exception>
        public VulkanGraphicsPipeline(
            Vk                        vkApi,
            VkDeviceHandle            vkDevice,
            RenderPass                renderPass,
            ShaderModule              vertexShader,
            ShaderModule              fragmentShader,
            GraphicsVertexLayout      vertexLayout,
            DescriptorSetLayout       descriptorSetLayout,
            ILogger                   logger,
            bool                      blendedPipeline = false,
            string                    vertexEntryPoint = "main",
             string                   fragmentEntryPoint = "main",
            GraphicsPolygonMode       polygonMode = GraphicsPolygonMode.Fill,
            bool                      cullBack = true,
            bool                      alphaBlend = false,
            GraphicsPrimitiveTopology topology = GraphicsPrimitiveTopology.TriangleList
            )
        {
            this._vkApi           = vkApi;
            this._vkDevice        = vkDevice;
            this._logger          = logger;
            this._blendedPipeline = blendedPipeline;
            this._alphaBlend      = blendedPipeline || alphaBlend;
            this._cullBack        = cullBack;
            this._topology        = topology;
            this._polygonMode     = polygonMode;
            ContractLayout        = null;

            ArgumentNullException.ThrowIfNull(vertexLayout);

            logger.Info(
                LogCategory,
                LogContext,
                "Creating Vulkan GraphicsPipeline..."
                );

            CreatePipelineLayout(descriptorSetLayout);

            CreateGraphicsPipeline(
                renderPass,
                vertexShader,
                fragmentShader,
                vertexLayout,
                vertexEntryPoint,
                fragmentEntryPoint
                );

            logger.Info(
                LogCategory,
                LogContext,
                "Vulkan GraphicsPipeline created successfully."
                );
        }

        /// <summary>
        /// Creates a graphics pipeline with a pipeline layout translated from the
        /// backend-neutral shader contracts. The supplied layout remains owned by
        /// the caller so it can be shared with a compute pipeline.
        /// </summary>
        public VulkanGraphicsPipeline(
            Vk                   vkApi,
            VkDeviceHandle       vkDevice,
            RenderPass           renderPass,
            ShaderModule         vertexShader,
            ShaderModule         fragmentShader,
            GraphicsVertexLayout vertexLayout,
            VulkanPipelineLayout pipelineLayout,
            ILogger              logger,
            string               vertexEntryPoint,
             string              fragmentEntryPoint,
             bool                blendedPipeline = false,
             GraphicsPolygonMode polygonMode = GraphicsPolygonMode.Fill,
            bool                 alphaBlend = false
            )
        {
            _vkApi              = vkApi;
            _vkDevice           = vkDevice;
            _logger             = logger          ?? throw new ArgumentNullException(nameof(logger));
            _blendedPipeline    = blendedPipeline;
            _alphaBlend         = blendedPipeline || alphaBlend;
            _cullBack           = true;
            _topology           = GraphicsPrimitiveTopology.TriangleList;
            _polygonMode        = polygonMode;
            _ownsPipelineLayout = false;
            ArgumentNullException.ThrowIfNull(vertexLayout);
            ArgumentNullException.ThrowIfNull(pipelineLayout);

            Layout         = pipelineLayout.Layout;
            ContractLayout = pipelineLayout;
            CreateGraphicsPipeline(
                renderPass,
                vertexShader,
                fragmentShader,
                vertexLayout,
                vertexEntryPoint,
                fragmentEntryPoint
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // DISPOSE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🧹 Destroys native Vulkan pipeline and pipeline layout handles and releases underlying GPU resources.
        /// </summary>
        /// <remarks>
        ///     Destruction order follows Vulkan ownership rules:
        ///     Graphics pipeline is destroyed before pipeline layout.
        /// </remarks>
        public void Dispose()
        {
            if (IsDisposed)
                return;

            IsDisposed = true;

            var spin = new SpinWait();
            while (Volatile.Read(ref _recordingUsers) != 0)
                spin.SpinOnce();

            if (Handle.Handle != 0)
                _vkApi.DestroyPipeline(
                _vkDevice,
                Handle,
                null
                );

            if (_ownsPipelineLayout && Layout.Handle != 0)
                _vkApi.DestroyPipelineLayout(
                _vkDevice,
                Layout,
                null
                );

            Handle = default;
            Layout = default;

            _logger.Debug(
                LogCategory,
                LogContext,
                "Graphics pipeline destroyed."
                );
        }

        internal bool TryBeginRecordingUse()
        {
            if (IsDisposed || !IsValid)
                return false;

            Interlocked.Increment(ref _recordingUsers);
            if (IsDisposed || !IsValid)
            {
                Interlocked.Decrement(ref _recordingUsers);

                return false;
            }

            return true;
        }

        internal void EndRecordingUse()
            => Interlocked.Decrement(ref _recordingUsers);

        // ════════════════════════════════════════════════════════════════════════════════
        // PIPELINE LAYOUT
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📖 Creates the Vulkan pipeline layout used for descriptor set
        ///     and push constant bindings.
        /// </summary>
        /// <remarks>
        ///     Scene pipelines declare a 192-byte vertex-stage push constant range for
        ///     model/view/projection matrices. Blended pipelines (used for transparent
        ///     geometry such as UI overlays) do not use push constants and declare none.
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when the native Vulkan API fails to create the pipeline layout.
        /// </exception>
        private void CreatePipelineLayout(DescriptorSetLayout descriptorSetLayout)
        {
            _logger.Debug(
                LogCategory,
                LogContext,
                "Creating pipeline layout."
                );

            // Stack-allocate the push constant range; it is only referenced when
            // _blendedPipeline is false, within the same stack frame.
            PushConstantRange pushConstants = new()
            {
                StageFlags = ShaderStageFlags.VertexBit,
                Offset = 0,
                Size = 208
            };

            PipelineLayoutCreateInfo pipelineLayoutCreateInfo = new()
            {
                SType = StructureType.PipelineLayoutCreateInfo,
                SetLayoutCount = 1,
                PSetLayouts = &descriptorSetLayout,
                PushConstantRangeCount = _blendedPipeline ? 0u : 1u,
            };

            if (!_blendedPipeline)
                pipelineLayoutCreateInfo.PPushConstantRanges = &pushConstants;

            Result result = _vkApi.CreatePipelineLayout(
                _vkDevice,
                &pipelineLayoutCreateInfo,
                null,
                out PipelineLayout pipelineLayout
                );

            if (result != Result.Success)
            {
                _logger.Error(
                    LogCategory,
                    LogContext,
                    $"Pipeline layout creation failed: {result}"
                    );

                throw new InvalidOperationException(
                    $"{LogCategory}:{LogContext} Pipeline layout creation failed: {result}"
                    );
            }

            Layout = pipelineLayout;

            _logger.Debug(
                LogCategory,
                LogContext,
                "Pipeline layout created."
                );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // GRAPHICS PIPELINE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🐍 Creates the native Vulkan graphics pipeline object
        ///     from predefined shader modules and pipeline state descriptions.
        /// </summary>
        /// <remarks>
        ///     Currently uses a minimal forward rendering configuration:
        ///     - No depth testing
        ///     - No MSAA
        ///     - Single color attachment blending
        ///     Future versions may extend this with additional pipeline states.
        /// </remarks>
        /// <param name="renderPass">🛣️ <i>Render pass configuration bound to this pipeline execution state.</i></param>
        /// <param name="vertexShader">💻 <i>Shader module handling vertex transformations.</i></param>
        /// <param name="fragmentShader">💻 <i>Shader module handling pixel fragment evaluations.</i></param>
        /// <exception cref="InvalidOperationException">
        ///     💥 Thrown when the native Vulkan API fails to compile the graphics pipeline.
        /// </exception>
        private void CreateGraphicsPipeline(
            RenderPass           renderPass,
            ShaderModule         vertexShader,
            ShaderModule         fragmentShader,
            GraphicsVertexLayout vertexLayout,
            string               vertexEntryPoint,
            string               fragmentEntryPoint
            )
        {
            _logger.Debug(
                LogCategory,
                LogContext,
                "Creating graphics pipeline."
                );

            ArgumentException.ThrowIfNullOrWhiteSpace(vertexEntryPoint);
            ArgumentException.ThrowIfNullOrWhiteSpace(fragmentEntryPoint);
            byte* vertexEntryPointPointer = (byte*)SilkMarshal.StringToPtr(vertexEntryPoint);
            byte* fragmentEntryPointPointer = (byte*)SilkMarshal.StringToPtr(fragmentEntryPoint);

            VertexInputBindingDescription bindingDescription = VulkanVertexDescription.GetBindingDescription(vertexLayout);

            VertexInputAttributeDescription[] attributeDescription = VulkanVertexDescription.GetAttributeDescriptions(vertexLayout);

            fixed (VertexInputAttributeDescription* attributePtr = attributeDescription)
            {
                PipelineShaderStageCreateInfo vertexStage = new()
                {
                    SType  = StructureType.PipelineShaderStageCreateInfo,
                    Stage  = ShaderStageFlags.VertexBit,
                    Module = vertexShader,
                    PName  = vertexEntryPointPointer
                };

                PipelineShaderStageCreateInfo fragmentStage = new()
                {
                    SType  = StructureType.PipelineShaderStageCreateInfo,
                    Stage  = ShaderStageFlags.FragmentBit,
                    Module = fragmentShader,
                    PName  = fragmentEntryPointPointer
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
                    Topology = _topology switch
                    {
                        GraphicsPrimitiveTopology.PointList => PrimitiveTopology.PointList,
                        GraphicsPrimitiveTopology.LineList => PrimitiveTopology.LineList,
                        GraphicsPrimitiveTopology.LineStrip => PrimitiveTopology.LineStrip,
                        GraphicsPrimitiveTopology.TriangleStrip => PrimitiveTopology.TriangleStrip,
                        _ => PrimitiveTopology.TriangleList
                    }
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

                    PolygonMode = _polygonMode switch
                    {
                        GraphicsPolygonMode.Line  => PolygonMode.Line,
                        GraphicsPolygonMode.Point => PolygonMode.Point,
                        _                         => PolygonMode.Fill
                    },
                    CullMode    = _blendedPipeline || !_cullBack
                        ? CullModeFlags.None
                        : CullModeFlags.BackBit,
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
                        ColorComponentFlags.ABit,
                    BlendEnable = _alphaBlend,
                    SrcColorBlendFactor = BlendFactor.SrcAlpha,
                    DstColorBlendFactor = BlendFactor.OneMinusSrcAlpha,
                    ColorBlendOp = BlendOp.Add,
                    SrcAlphaBlendFactor = BlendFactor.One,
                    DstAlphaBlendFactor = BlendFactor.OneMinusSrcAlpha,
                    AlphaBlendOp = BlendOp.Add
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

                Result result = _vkApi.CreateGraphicsPipelines(
                    _vkDevice,
                    default,
                    1,
                    &graphicsPipelineCreateInfo,
                    null,
                    out VulkanPipeline pipeline
                    );
                if (result != Result.Success)
                {
                    _logger.Error(
                        LogCategory,
                        LogContext,
                        $"Graphics pipeline creation failed: {result}"
                        );

                    throw new InvalidOperationException(
                        $"{LogCategory}:{LogContext} Graphics pipeline creation failed: {result}"
                        );
                }

                Handle = pipeline;

                _logger.Debug(
                    LogCategory,
                    LogContext,
                    "Graphics pipeline created."
                    );
            }

            SilkMarshal.Free((nint)vertexEntryPointPointer);
            SilkMarshal.Free((nint)fragmentEntryPointPointer);
        }

        // ════════════════════════════════════════════════════════════════════════════════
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
