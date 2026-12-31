namespace TKingEngine.Internal.Shader.Source.References;

/// <summary>A resolved or unresolved reference to shader source content.</summary>
public readonly record struct ShaderSourceReference
{
    public ShaderSourceReference(string value, ShaderSourceReferenceKind kind)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
        Kind  = kind;
    }

    public string Value { get; }

    public ShaderSourceReferenceKind Kind { get; }
}