namespace TKingEngine.API.Module.Shader;

public interface IShaderAsset
{
    string Path { get; }
    string EntryPoint { get; }
}
