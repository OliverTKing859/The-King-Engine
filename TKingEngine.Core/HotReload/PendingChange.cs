namespace TKingEngine.Core.HotReload
{
    /// <summary>
    ///     Pairs a pending resource change with its cancellation source.
    /// </summary>
    internal sealed class PendingChange
    {
        public ResourceChange          Change      { get; }

        public CancellationTokenSource TokenSource { get; }

        public PendingChange(
            ResourceChange          change,
            CancellationTokenSource tokenSource
            )
        {
            Change      = change;
            TokenSource = tokenSource;
        }
    }
}