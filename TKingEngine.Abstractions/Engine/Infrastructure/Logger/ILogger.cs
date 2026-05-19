namespace TKingEngine.Abstractions.Engine.Infrastructure.Logger
{
    public interface ILogger
    {
        // ════════════════════════════════════════════════════════════
        // CONFIG
        // ════════════════════════════════════════════════════════════
        LogLevel MinimumLevel { get; set; }

        bool IsEnableDebug { get; set; }

        // ════════════════════════════════════════════════════════════
        // LOG METHODS
        // ════════════════════════════════════════════════════════════
        void Trace(string category, string message);

        void Debug(string category, string message);

        void Info(string category, string message);

        void Warn(string category, string message);


        void Error(string category, string message);

        void Error(string category, string message, Exception ex);


        void Fatal(string category, string message);

        void Fatal(string category, string message, Exception ex);

        // ════════════════════════════════════════════════════════════
        // RULES
        // ════════════════════════════════════════════════════════════
        void EnableCategory(string category);

        void DisableCategory(string category);

        void Enable(string category, LogLevel level);
        void Disable(string category, LogLevel level);
    }
}
