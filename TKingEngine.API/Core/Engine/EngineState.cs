namespace TKingEngine.API.Core.Engine
{
    /// <summary>Observable lifecycle state of the engine host.</summary>
    public enum EngineState
    {
        Ready,
        Running,
        ShuttingDown,
        Disposed
    }
}
