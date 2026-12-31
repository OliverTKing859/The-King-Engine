using Silk.NET.Vulkan;

using TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkResource.VkDescriptor;

using TKingEngine.Neutral.Graphics.Shader.Binding;
using TKingEngine.Neutral.Graphics.Shader.Pipeline;

using VkDeviceHandle = Silk.NET.Vulkan.Device;

namespace TKingEngine.Infrastructure.Graphics.Integration.Vulkan.VkPipeline;

/// <summary>Owns Vulkan descriptor-set layouts and the pipeline layout derived from neutral contracts.</summary>
internal sealed unsafe class VulkanPipelineLayout : IDisposable
{
    private readonly Vk                    _vk;
    private readonly VkDeviceHandle        _device;
    private readonly DescriptorSetLayout[] _setLayouts;
    private          bool                  _disposed;

    public PipelineLayout Layout { get; }
    public IReadOnlyList<DescriptorSetLayout> SetLayouts => _setLayouts;

    public VulkanPipelineLayout(
        Vk                        vk,
        VkDeviceHandle            device,
        PipelineLayoutDescription description
        )
    {
        _vk     = vk;
        _device = device;
        ArgumentNullException.ThrowIfNull(description);

        _setLayouts = CreateSetLayouts(description.ResourceLayouts);
        try
        {
            Layout = CreatePipelineLayout(description);
        }

        catch
        {
            DestroySetLayouts();
            throw;
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        if (Layout.Handle != 0)
            _vk.DestroyPipelineLayout(
                _device,
                Layout,
                null
                );
        DestroySetLayouts();
    }

    private DescriptorSetLayout[] CreateSetLayouts(IReadOnlyList<GraphicsResourceLayoutDescription> layouts)
    {
        // A layout may contain bindings from multiple logical sets. Build a dense
        // native set array and retain empty positions so Vulkan set numbers remain stable.
        Dictionary<int, List<GraphicsResourceBindingDescription>> bySet = new();
        foreach (GraphicsResourceLayoutDescription layout in layouts)
        {
            if (layout.LogicalSet is int explicitSet && !bySet.ContainsKey(explicitSet))
                bySet.Add(explicitSet, new List<GraphicsResourceBindingDescription>());
            foreach (GraphicsResourceBindingDescription binding in layout.Bindings)
            {
                if (!bySet.TryGetValue(binding.Key.LogicalSet, out List<GraphicsResourceBindingDescription>? bindings))
                {
                    bindings = new List<GraphicsResourceBindingDescription>();
                    bySet.Add(binding.Key.LogicalSet, bindings);
                }
                bindings.Add(binding);
            }
        }

        int maxSet = bySet.Keys.DefaultIfEmpty(-1).Max();
        var result = new DescriptorSetLayout[maxSet + 1];
        for (int set = 0; set <= maxSet; set++)
        {
            List<GraphicsResourceBindingDescription> bindings = bySet.TryGetValue(set, out List<GraphicsResourceBindingDescription>? values)
                ? values
                : new List<GraphicsResourceBindingDescription>();
            DescriptorSetLayoutBinding[] nativeBindings = bindings
                .OrderBy(static binding => binding.Key.Binding)
                .Select(VulkanDescriptorTranslation.ToBinding)
                .ToArray();
            fixed (DescriptorSetLayoutBinding* bindingPtr = nativeBindings)
            {
                DescriptorSetLayoutCreateInfo createInfo = new()
                {
                    SType = StructureType.DescriptorSetLayoutCreateInfo,
                    BindingCount = checked((uint)nativeBindings.Length),
                    PBindings = bindingPtr
                };
                Check(_vk.CreateDescriptorSetLayout(
                    _device,
                    &createInfo,
                    null,
                    out result[set]
                    ),
                    $"Failed to create Vulkan descriptor set layout {set}."
                );
            }
        }

        return result;
    }

    private PipelineLayout CreatePipelineLayout(PipelineLayoutDescription description)
    {
        PushConstantRange[] ranges = description.PushConstants
            .Select(static range => new PushConstantRange
            {
                Offset = checked((uint)range.Offset),
                Size = checked((uint)range.Size),
                StageFlags = range.Visibility.Aggregate(
                    ShaderStageFlags.None,
                    (flags, stage) => flags | VulkanShaderStageTranslation.ToFlags(stage)
                    )
            }
            )
            .OrderBy(static range => range.Offset)
            .ToArray();

        fixed (DescriptorSetLayout* setPtr = _setLayouts)
            fixed (PushConstantRange* rangePtr = ranges)
            {
                PipelineLayoutCreateInfo createInfo = new()
            {
                SType = StructureType.PipelineLayoutCreateInfo,
                SetLayoutCount = checked((uint)_setLayouts.Length),
                PSetLayouts = setPtr,
                PushConstantRangeCount = checked((uint)ranges.Length),
                PPushConstantRanges = rangePtr
            };
                Check(_vk.CreatePipelineLayout(
                    _device,
                    &createInfo,
                    null,
                    out PipelineLayout layout
                    ),
                "Failed to create Vulkan pipeline layout."
                );

                return layout;
            }
    }

    private void DestroySetLayouts()
    {
        foreach (DescriptorSetLayout layout in _setLayouts)
            if (layout.Handle != 0)
                _vk.DestroyDescriptorSetLayout(
                    _device,
                    layout,
                    null
                    );
    }

    private static void Check(Result result, string message)
    {
        if (result != Result.Success)
            throw new InvalidOperationException(
                $"{message} Vulkan result: {result}"
                );
    }
}
