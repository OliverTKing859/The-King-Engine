using System.Collections.ObjectModel;

using TKingEngine.Internal.Shader.Reflection.Types;
using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Internal.Shader.Reflection.Resources;

/// <summary>A reflected resource binding of a shader entry point.</summary>
public sealed class ShaderResourceBinding
{
    public string Name { get; }
    public ShaderResourceKind Kind { get; }
    public ShaderTypeDescription Type { get; }
    public string EntryPoint { get; }
    public IReadOnlySet<ShaderStage> Stages { get; }
    public int? LogicalSet { get; }
    public int? Binding { get; }
    public int? ArrayCount { get; }
    public bool RuntimeArray { get; }
    public ShaderResourceAccess Access { get; }
    public ShaderInformationAvailability Availability { get; }
    public ShaderResourceLayout? Layout { get; }

    public ShaderResourceBinding(
        string                        name,
        ShaderResourceKind            kind,
        ShaderTypeDescription         type,
        string                        entryPoint,
        IEnumerable<ShaderStage>      stages,
        int?                          logicalSet = null,
        int?                          binding = null,
        int?                          arrayCount = null,
        bool                          runtimeArray = false,
        ShaderResourceAccess          access = ShaderResourceAccess.Read,
        ShaderInformationAvailability availability = ShaderInformationAvailability.Known,
        ShaderResourceLayout?         layout = null
        )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(entryPoint);
        Name         = name;
        Kind         = kind;
        Type         = type ?? throw new ArgumentNullException(nameof(type));
        EntryPoint   = entryPoint;
        Stages       = new ReadOnlySet<ShaderStage>(stages ?? throw new ArgumentNullException(nameof(stages)));
        LogicalSet   = logicalSet;
        Binding      = binding;
        ArrayCount   = arrayCount;
        RuntimeArray = runtimeArray;
        Access       = access;
        Availability = availability;
        Layout       = layout;
    }
}