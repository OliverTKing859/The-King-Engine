namespace TKingEngine.API.Module.Window
{
    /// <summary>Lifecycle state of one window instance.</summary>
    public enum WindowState
    {
        Created,
        Configured,
        Ready,
        Active,
        Suspended,
        Closing,
        Closed,
        Disposed
    }
}
