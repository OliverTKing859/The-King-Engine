using TKingEngine.Internal.Shader.Reflection.Types;

namespace TKingEngine.Internal.Shader.Reflection.Resources;

/// <summary>A specialization constant reflected from a shader entry point.</summary>
public sealed class ShaderSpecializationConstant
{
    public int ConstantId { get; }
    public string? Name { get; }
    public ShaderTypeDescription Type { get; }
    public object? DefaultValue { get; }
    public string EntryPoint { get; }
    public ShaderInformationAvailability Availability { get; }

    public ShaderSpecializationConstant(
        int                           constantId,
        ShaderTypeDescription         type,
        string                        entryPoint,
        string?                       name = null,
        object?                       defaultValue = null,
        ShaderInformationAvailability availability = ShaderInformationAvailability.Known
        )
    {
        if (constantId < 0)
            throw new ArgumentOutOfRangeException(nameof(constantId));

        ArgumentException.ThrowIfNullOrWhiteSpace(entryPoint);
        ConstantId   = constantId;
        Type         = type ?? throw new ArgumentNullException(nameof(type));
        EntryPoint   = entryPoint;
        Name         = string.IsNullOrWhiteSpace(name) ? null : name;
        DefaultValue = defaultValue;
        Availability = availability;
    }
}