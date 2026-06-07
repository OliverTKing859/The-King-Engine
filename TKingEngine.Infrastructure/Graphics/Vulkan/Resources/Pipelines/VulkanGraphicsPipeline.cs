using Silk.NET.Vulkan;

using System;
using TKingEngine.Abstractions.Engine.Infrastructure.Graphics.Vertex;

namespace TKingEngine.Infrastructure.Graphics.Vulkan.Pipelines
{
    public sealed unsafe class VulkanGraphicsPipeline : IDisposable
    {
        private readonly Vk vkApi;
        private readonly Device vkDevice;

        public Pipeline Handle { get; private set; }

        public PipelineLayout Layout { get; private set; }

        public VulkanGraphicsPipeline(
            Vk vkApi,
            Device vkDevice,
            RenderPass renderPass,
            ShaderModule vertexShader,
            ShaderModule fragmentShader
            )
        {
            this.vkApi = vkApi;
            this.vkDevice = vkDevice;

            CreatePipelineLayout();

            CreateGraphicsPipeline(
                renderPass,
                vertexShader,
                fragmentShader
            );
        }

        private void CreatePipelineLayout()
        {
            PipelineLayoutCreateInfo pipelineLayoutCreateInfo = new()
            {
                SType = StructureType.PipelineLayoutCreateInfo
            };

            if (vkApi.CreatePipelineLayout(
                vkDevice,
                &pipelineLayoutCreateInfo,
                null,
                out PipelineLayout pipelineLayout) != Result.Success
                )
            {
                throw new InvalidOperationException(
                    "Failed to create pipeline layout.");
            }

            Layout = pipelineLayout;
        }

        private void CreateGraphicsPipeline(
            RenderPass renderPass,
            ShaderModule vertexShader,
            ShaderModule fragmentShader
            )
        {
            byte[] entryPointBytes = "main\0"u8.ToArray();

            VertexInputBindingDescription bindingDescription =
                Vertex.GetBindingDescription();

            VertexInputAttributeDescription[] attributeDescription =
                Vertex.GetAttributeDescriptions();

            fixed (byte* entryPointPtr = entryPointBytes)
            fixed (VertexInputAttributeDescription* attributePtr = attributeDescription)
            {
                PipelineShaderStageCreateInfo vertexStage = new()
                {
                    SType = StructureType.PipelineShaderStageCreateInfo,
                    Stage = ShaderStageFlags.VertexBit,
                    Module = vertexShader,
                    PName = entryPointPtr
                };

                PipelineShaderStageCreateInfo fragmentStage = new()
                {
                    SType = StructureType.PipelineShaderStageCreateInfo,
                    Stage = ShaderStageFlags.FragmentBit,
                    Module = fragmentShader,
                    PName = entryPointPtr
                };

                PipelineShaderStageCreateInfo* shaderStages = stackalloc[]
                {
                    vertexStage,
                    fragmentStage
                };

                PipelineVertexInputStateCreateInfo pipelineVertexInput = new()
                {
                    SType = StructureType.PipelineVertexInputStateCreateInfo,

                    VertexBindingDescriptionCount = 1,
                    PVertexBindingDescriptions = &bindingDescription,

                    VertexAttributeDescriptionCount = (uint)attributeDescription.Length,
                    PVertexAttributeDescriptions = attributePtr
                };

                PipelineInputAssemblyStateCreateInfo pipelineInputAssemblyState = new()
                {
                    SType = StructureType.PipelineInputAssemblyStateCreateInfo,
                    Topology = PrimitiveTopology.TriangleList,
                    PrimitiveRestartEnable = false
                };

                Viewport viewport = new()
                {
                    X = 0,
                    Y = 0,
                    Width = 1600,
                    Height = 1200,
                    MinDepth = 0.0f,
                    MaxDepth = 1.0f
                };

                Rect2D scissor = new()
                {
                    Offset = new Offset2D(0, 0),
                    Extent = new Extent2D(1600, 1200)
                };

                PipelineViewportStateCreateInfo pipelineViewportState = new()
                {
                    SType = StructureType.PipelineViewportStateCreateInfo,

                    ViewportCount = 1,
                    PViewports = &viewport,

                    ScissorCount = 1,
                    PScissors = &scissor
                };

                PipelineRasterizationStateCreateInfo pipelineRasterizar = new()
                {
                    SType = StructureType.PipelineRasterizationStateCreateInfo,

                    DepthClampEnable = false,
                    RasterizerDiscardEnable = false,

                    PolygonMode = PolygonMode.Fill,

                    LineWidth = 1.0f,

                    CullMode = CullModeFlags.BackBit,

                    FrontFace = FrontFace.CounterClockwise,

                    DepthBiasEnable = false
                };

                PipelineMultisampleStateCreateInfo pipelineMultisampling = new()
                {
                    SType = StructureType.PipelineMultisampleStateCreateInfo,

                    SampleShadingEnable = false,

                    RasterizationSamples =
                        SampleCountFlags.Count1Bit
                };

                PipelineColorBlendAttachmentState colorBlendAttachment = new()
                {
                    ColorWriteMask =
                        ColorComponentFlags.RBit |
                        ColorComponentFlags.GBit |
                        ColorComponentFlags.BBit |
                        ColorComponentFlags.ABit,

                    BlendEnable = false
                };

                PipelineColorBlendStateCreateInfo pipelineColorBlending = new()
                {
                    SType = StructureType.PipelineColorBlendStateCreateInfo,

                    LogicOpEnable = false,

                    AttachmentCount = 1,

                    PAttachments = &colorBlendAttachment
                };

                GraphicsPipelineCreateInfo graphicsPipelineCreateInfo = new()
                {
                    SType = StructureType.GraphicsPipelineCreateInfo,

                    StageCount = 2,
                    PStages = shaderStages,

                    PVertexInputState = &pipelineVertexInput,
                    PInputAssemblyState = &pipelineInputAssemblyState,

                    PViewportState = &pipelineViewportState,

                    PRasterizationState = &pipelineRasterizar,

                    PMultisampleState = &pipelineMultisampling,

                    PColorBlendState = &pipelineColorBlending,

                    Layout = Layout,

                    RenderPass = renderPass,

                    Subpass = 0
                };

                if (vkApi.CreateGraphicsPipelines(
                    vkDevice,
                    default,
                    1,
                    &graphicsPipelineCreateInfo,
                    null,
                    out Pipeline pipeline) != Result.Success)
                {
                    throw new InvalidOperationException(
                        "Failed to create graphics pipeline.");
                }

                Handle = pipeline;
            }
        }

        public void Dispose()
        {
            vkApi.DestroyPipeline(
                vkDevice,
                Handle,
                null
            );

            vkApi.DestroyPipelineLayout(
                vkDevice,
                Layout,
                null
            );
        }
    }
}
