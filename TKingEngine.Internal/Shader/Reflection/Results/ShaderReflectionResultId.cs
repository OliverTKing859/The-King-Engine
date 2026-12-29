namespace TKingEngine.Internal.Shader.Reflection.Results;

/// <summary>Identity of a single reflection result.</summary>
public readonly record struct ShaderReflectionResultId
{
    public ShaderReflectionResultId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }

    public string Value { get; }
    public bool IsValid => !string.IsNullOrWhiteSpace(Value);
    public override string ToString() => Value ?? string.Empty;
}