using TKingEngine.Modules.Texture.Contracts;

namespace TKingEngine.Modules.Texture.Manager;

internal sealed class TextureSamplerPreparation : ITextureSamplerPreparationState
{
    private int     _state;
    private string? _error;

    public bool IsCompleted => Volatile.Read(ref _state) != 0;
    public bool Succeeded => Volatile.Read(ref _state) == 1;
    public string? Error => Volatile.Read(ref _state) == 2 ? Volatile.Read(ref _error) : null;

    public void Complete()
        => Interlocked.CompareExchange(
            ref _state,
            1,
            0
            );

    public void Fail(string error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        Volatile.Write(ref _error, error);
        Interlocked.CompareExchange(
            ref _state,
            2,
            0
            );
    }
}
