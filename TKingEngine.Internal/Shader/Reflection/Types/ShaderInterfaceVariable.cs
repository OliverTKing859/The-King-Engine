using System.Collections.ObjectModel;

using TKingEngine.Internal.Shader.Stage;

namespace TKingEngine.Internal.Shader.Reflection.Types;

/// <summary>A single input or output variable of a reflected shader interface.</summary>
public sealed class ShaderInterfaceVariable
{
    public string Name { get; }
    public ShaderInterfaceDirection Direction { get; }
    public ShaderTypeDescription Type { get; }
    public ShaderStage Stage { get; }
    public string EntryPoint { get; }
    public int? Location { get; }
    public int? Component { get; }
    public string? BuiltIn { get; }
    public IReadOnlyList<string> Qualifiers { get; }
    public int? ArrayLength { get; }

    public ShaderInterfaceVariable(
        string                   name,
        ShaderInterfaceDirection direction,
        ShaderTypeDescription    type,
        ShaderStage              stage,
        string                   entryPoint,
        int?                     location = null,
        int?                     component = null,
        string?                  builtIn = null,
        IEnumerable<string>?     qualifiers = null,
        int?                     arrayLength = null
        )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(entryPoint);
        Name        = name;
        Direction   = direction;
        Type        = type ?? throw new ArgumentNullException(nameof(type));
        Stage       = stage;
        EntryPoint  = entryPoint;
        Location    = location;
        Component   = component;
        BuiltIn     = builtIn;
        Qualifiers  = new ReadOnlyCollection<string>((qualifiers ?? Enumerable.Empty<string>()).ToArray());
        ArrayLength = arrayLength;
    }
}