namespace TKingEngine.Internal.Shader.Reflection.Results;

/// <summary>Schema version of the reflection contract format.</summary>
public readonly record struct ShaderReflectionSchemaVersion(int Major, int Minor)
{
    public bool IsValid => Major >= 0 && Minor >= 0;
    public override string ToString() => $"{Major}.{Minor}";
}