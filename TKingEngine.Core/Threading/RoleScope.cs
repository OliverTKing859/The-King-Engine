namespace TKingEngine.Core.Threading;

/// <summary>
///     Disposable scope token that exits the owning thread's role on dispose.
/// </summary>
internal sealed class RoleScope(RoleFrame frame) : IDisposable
{
    private int _disposed;

    public void Dispose()
    {
        if (Volatile.Read(ref _disposed) != 0)
            return;

        frame.Context.ExitRole(frame);
        Interlocked.Exchange(ref _disposed, 1);
    }
}