namespace TKingEngine.API.Module.Shader;

public sealed record ShaderStageSource
{
    public ShaderStageSource(string path, string entryPoint = "main")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentException.ThrowIfNullOrWhiteSpace(entryPoint);
        Path       = path;
        EntryPoint = entryPoint;
    }

    public string Path { get; }
    public string EntryPoint { get; }
}
