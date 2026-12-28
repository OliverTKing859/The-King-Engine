namespace TKingEngine.Modules.Shader.HotReload;

internal sealed class SubjectState
{
    public long                     Value;
    public CancellationTokenSource? Cancellation;
}