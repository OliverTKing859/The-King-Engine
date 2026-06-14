namespace TKingEngine.Abstractions.Engine.Infrastructure.Logger
{
    /// <summary>
    ///     Provides structured logging functionality for engine and game systems.
    /// </summary>
    /// <remarks>
    ///     The logger supports multiple severity levels, category-based filtering,
    ///     and runtime configuration of enabled log output.
    ///     
    ///     It is designed for real-time engine diagnostics and should be used
    ///     for both development feedback and runtime issue tracking.
    /// </remarks>
    public interface ILogger
    {
        // ════════════════════════════════════════════════════════════
        // CONFIG
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Minimum log level that will be processed by the logger.
        /// </summary>
        LogLevel MinimumLevel { get; set; }

        /// <summary>
        ///     Enables or disables debug-level logging globally.
        /// </summary>
        bool IsEnableDebug { get; set; }

        // ════════════════════════════════════════════════════════════
        // LOG METHODS
        // ════════════════════════════════════════════════════════════
        /// <summary>Writes a trace-level log entry.</summary>
        void Trace(LogCategory category, string context, string message);

        /// <summary>Writes a debug-level log entry.</summary>
        void Debug(LogCategory category, string context, string message);

        /// <summary>Writes an informational log entry.</summary>
        void Info(LogCategory category, string context, string message);

        /// <summary>Writes a warning log entry.</summary>
        void Warn(LogCategory category, string context, string message);


        /// <summary>Writes an error log entry.</summary>
        void Error(LogCategory category, string context, string message);

        /// <summary>Writes an error log entry with exception details.</summary>
        void Error(LogCategory category, string context, string message, Exception ex);


        /// <summary>Writes a fatal log entry indicating a critical engine failure.</summary>
        void Fatal(LogCategory category, string context, string message);

        /// <summary>Writes a fatal log entry with exception details.</summary>
        void Fatal(LogCategory category, string context, string message, Exception ex);

        // ════════════════════════════════════════════════════════════
        // RULES / FILTERING
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Enables logging output for a specific category.
        /// </summary>
        void EnableCategory(string category);

        /// <summary>
        ///     Disables logging output for a specific category.
        /// </summary>
        void DisableCategory(string category);

        /// <summary>
        ///     Enables logging for a category at a specific log level.
        /// </summary>
        void Enable(string category, LogLevel level);

        /// <summary>
        ///     Disables logging for a category at a specific log level.
        /// </summary>
        void Disable(string category, LogLevel level);
    }
}
