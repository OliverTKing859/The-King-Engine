namespace TKingEngine.Modules.Window.State
{
    /// <summary>Internal lifecycle state of one engine-managed window.</summary>
    internal enum WindowState
    {
        Created,
        Ready,
        Active,
        Closing,
        Closed
    }
}
