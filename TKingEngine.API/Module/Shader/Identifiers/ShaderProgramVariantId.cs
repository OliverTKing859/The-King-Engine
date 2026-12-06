namespace TKingEngine.API.Module.Shader;

public readonly record struct ShaderProgramVariantId
{
    public ShaderProgramVariantId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }

    public string Value { get; }
    public bool IsValid => !string.IsNullOrWhiteSpace(Value);
    public static implicit operator ShaderProgramVariantId(string value) => new(value);
    public override string ToString() => Value ?? string.Empty;
}
