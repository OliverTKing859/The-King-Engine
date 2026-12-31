using System.Collections.ObjectModel;

using TKingEngine.Internal.Shader.Reflection.Resources;
using TKingEngine.Internal.Shader.Reflection.Types;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Internal.Shader.Reflection.EntryPoints;

/// <summary>Complete reflection state of a single shader entry point.</summary>
public sealed class ShaderEntryPointReflection
{
    public string Name { get; }
    public ShaderStage Stage { get; }
    public IReadOnlyList<ShaderInterfaceVariable> Inputs { get; }
    public IReadOnlyList<ShaderInterfaceVariable> Outputs { get; }
    public IReadOnlyList<ShaderResourceBinding> Resources { get; }
    public IReadOnlyList<ShaderSpecializationConstant> SpecializationConstants { get; }
    public ShaderWorkgroupSize? WorkgroupSize { get; }

    public ShaderEntryPointReflection(
        string                                     name,
        ShaderStage                                stage,
        IEnumerable<ShaderInterfaceVariable>?      inputs = null,
        IEnumerable<ShaderInterfaceVariable>?      outputs = null,
        IEnumerable<ShaderResourceBinding>?        resources = null,
        IEnumerable<ShaderSpecializationConstant>? specializationConstants = null,
        ShaderWorkgroupSize?                       workgroupSize = null
        )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name                    = name;
        Stage                   = stage;
        Inputs                  = new ReadOnlyCollection<ShaderInterfaceVariable>((inputs ?? Enumerable.Empty<ShaderInterfaceVariable>()).ToArray());
        Outputs                 = new ReadOnlyCollection<ShaderInterfaceVariable>((outputs ?? Enumerable.Empty<ShaderInterfaceVariable>()).ToArray());
        Resources               = new ReadOnlyCollection<ShaderResourceBinding>((resources ?? Enumerable.Empty<ShaderResourceBinding>()).ToArray());
        SpecializationConstants = new ReadOnlyCollection<ShaderSpecializationConstant>((specializationConstants ?? Enumerable.Empty<ShaderSpecializationConstant>()).ToArray());
        WorkgroupSize           = workgroupSize;
    }
}