namespace TKingEngine.API.Core.Game
{
    /// <summary>Observable lifecycle state of one game instance.</summary>
    public enum GameInstanceState
    {
        Created,
        Validated,
        Running,
        Closing,
        Disposed,
        Failed
    }
}
