namespace TKingEngine.API.Module.Shader;

public readonly record struct ShaderResourceId(string Value)
{
    public bool IsValid => !string.IsNullOrWhiteSpace(Value);
    public static implicit operator ShaderResourceId(string value) => new(value);
    public override string ToString() => Value ?? string.Empty;
}
