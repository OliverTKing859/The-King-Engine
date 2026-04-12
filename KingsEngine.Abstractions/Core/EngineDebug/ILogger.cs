namespace TKingEngine.Abstractions.Core.EngineDebug
{
    public interface ILogger
    {
        bool IsEnableDebug { get; }

        void Info(string message);

        void Warn(string message);

        void Error(string message);

        void Debug(string message);
    }
}
