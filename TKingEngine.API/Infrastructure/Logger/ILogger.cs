using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Infrastructure.Logger.Level;

namespace TKingEngine.API.Infrastructure.Logger
{
    /// <summary>
    ///     🤝 <b>Contract interface</b> defining structured diagnostic logging operations across engine and game subsystems.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Defines the core logging API utilized by engine infrastructure, modules, and application systems. Supports category 
    ///         tagging, severity-based thresholds, and fine-grained runtime rule suppression.
    ///     </para>
    ///     <para>
    ///         Implementations act as diagnostic gateways for tracking operational lifecycle state, non-fatal anomalies, 
    ///         and critical engine failures.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related types:</i>
    ///         <seealso cref="LogLevel"/>
    ///         <seealso cref="LogCategory"/>
    ///     </para>
    /// </remarks>
    public interface ILogger
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIG
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🎚️ <i>Minimum severity threshold required for log processing.</i></summary>
        LogLevel MinimumLevel { get; set; }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔼 <i>Global switch enabling or suppressing debug-level log emission.</i></summary>
        bool IsEnableDebug { get; set; }

        // ════════════════════════════════════════════════════════════════════════════════
        // LOG METHODS
        // ════════════════════════════════════════════════════════════════════════════════

        /// <summary>
        ///     Returns <see langword="true"/> when messages at <paramref name="level"/> for
        ///     <paramref name="category"/> will be emitted.  Implementations apply all active
        ///     filter rules (minimum level, debug switch, category suppressions).
        ///     The interpolated string handlers call this before evaluating any interpolated holes.
        /// </summary>
        bool IsEnabled(LogCategory category, LogLevel level)
            => MinimumLevel <= level && !(level == LogLevel.Debug && !IsEnableDebug);

        /// <summary>
        ///     Returns <see langword="true"/> when Trace-level messages will be emitted.
        ///     Prefer <see cref="IsEnabled"/> for centralized filtering; this method is
        ///     retained for callers that cannot use the interpolated string handler overloads.
        /// </summary>
        bool IsTraceEnabled(LogCategory category) => IsEnabled(category, LogLevel.Trace);

        /// <summary>
        ///     Returns <see langword="true"/> when Debug-level messages will be emitted.
        ///     Prefer <see cref="IsEnabled"/> for centralized filtering; this method is
        ///     retained for callers that cannot use the interpolated string handler overloads.
        /// </summary>
        bool IsDebugEnabled(LogCategory category) => IsEnabled(category, LogLevel.Debug);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖨️ Emits a high-density <b>trace message</b> for detailed diagnostic tracking.
        /// </summary>
        /// <param name="category">📑 <i>Domain category originating the event.</i></param>
        /// <param name="context">📜 <i>Subsystem or component context name.</i></param>
        /// <param name="message">💬 <i>Diagnostic trace content.</i></param>
        void Trace(LogCategory category, string context, string message);

        /// <summary>
        ///     Emits a <b>trace message</b> from an interpolated string.
        ///     When Trace is disabled the interpolated holes are never evaluated.
        /// </summary>
        void Trace(
            LogCategory category,
            string context,
            [System.Runtime.CompilerServices.InterpolatedStringHandlerArgument("", "category")]
            LogTraceHandler message)
        {
            if (message.IsEnabled)
                Trace(category, context, message.ToStringAndClear());
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖨️ Emits a <b>debug message</b> intended for development and troubleshooting context.
        /// </summary>
        /// <param name="category">📑 <i>Domain category originating the event.</i></param>
        /// <param name="context">📜 <i>Subsystem or component context name.</i></param>
        /// <param name="message">💬 <i>Debug statement payload.</i></param>
        void Debug(LogCategory category, string context, string message);

        /// <summary>
        ///     Emits a <b>debug message</b> from an interpolated string.
        ///     When Debug is disabled the interpolated holes are never evaluated.
        /// </summary>
        void Debug(
            LogCategory category,
            string context,
            [System.Runtime.CompilerServices.InterpolatedStringHandlerArgument("", "category")]
            LogDebugHandler message)
        {
            if (message.IsEnabled)
                Debug(category, context, message.ToStringAndClear());
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖨️ Emits an <b>informational log entry</b> describing routine system events.
        /// </summary>
        /// <param name="category">📑 <i>Domain category originating the event.</i></param>
        /// <param name="context">📜 <i>Subsystem or component context name.</i></param>
        /// <param name="message">💬 <i>Informational statement content.</i></param>
        void Info(LogCategory category, string context, string message);

        /// <summary>
        ///     Emits an <b>informational message</b> from an interpolated string.
        ///     When Info is disabled the interpolated holes are never evaluated.
        /// </summary>
        void Info(
            LogCategory category,
            string context,
            [System.Runtime.CompilerServices.InterpolatedStringHandlerArgument("", "category")]
            LogInfoHandler message)
        {
            if (message.IsEnabled)
                Info(category, context, message.ToStringAndClear());
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖨️ Emits a <b>warning message</b> highlighting unexpected occurrences or non-fatal issues.
        /// </summary>
        /// <param name="category">📑 <i>Domain category originating the event.</i></param>
        /// <param name="context">📜 <i>Subsystem or component context name.</i></param>
        /// <param name="message">💬 <i>Warning description payload.</i></param>
        void Warn(LogCategory category, string context, string message);

        /// <summary>
        ///     Emits a <b>warning message</b> from an interpolated string.
        ///     When Warn is disabled the interpolated holes are never evaluated.
        /// </summary>
        void Warn(
            LogCategory category,
            string context,
            [System.Runtime.CompilerServices.InterpolatedStringHandlerArgument("", "category")]
            LogWarnHandler message)
        {
            if (message.IsEnabled)
                Warn(category, context, message.ToStringAndClear());
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖨️ Emits an <b>error message</b> describing a recoverable subsystem failure.
        /// </summary>
        /// <param name="category">📑 <i>Domain category originating the event.</i></param>
        /// <param name="context">📜 <i>Subsystem or component context name.</i></param>
        /// <param name="message">💬 <i>Operational error details.</i></param>
        void Error(LogCategory category, string context, string message);

        /// <summary>
        ///     Emits an <b>error message</b> from an interpolated string.
        ///     When Error is disabled the interpolated holes are never evaluated.
        /// </summary>
        void Error(
            LogCategory category,
            string context,
            [System.Runtime.CompilerServices.InterpolatedStringHandlerArgument("", "category")]
            LogErrorHandler message)
        {
            if (message.IsEnabled)
                Error(category, context, message.ToStringAndClear());
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖨️ Emits an <b>error message with exception details</b> for caught operational exceptions.
        /// </summary>
        /// <param name="category">📑 <i>Domain category originating the event.</i></param>
        /// <param name="context">📜 <i>Subsystem or component context name.</i></param>
        /// <param name="message">💬 <i>Operational error description.</i></param>
        /// <param name="ex">💥 <i>Exception instance associated with the failure.</i></param>
        void Error(LogCategory category, string context, string message, Exception ex);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖨️ Emits a <b>fatal error log entry</b> describing an unrecoverable subsystem failure.
        /// </summary>
        /// <param name="category">📑 <i>Domain category originating the event.</i></param>
        /// <param name="context">📜 <i>Subsystem or component context name.</i></param>
        /// <param name="message">💬 <i>Critical failure description.</i></param>
        void Fatal(LogCategory category, string context, string message);

        /// <summary>
        ///     Emits a <b>fatal error message</b> from an interpolated string.
        ///     When Fatal is disabled the interpolated holes are never evaluated.
        /// </summary>
        void Fatal(
            LogCategory category,
            string context,
            [System.Runtime.CompilerServices.InterpolatedStringHandlerArgument("", "category")]
            LogFatalHandler message)
        {
            if (message.IsEnabled)
                Fatal(category, context, message.ToStringAndClear());
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖨️ Emits a <b>fatal error log entry with exception details</b> preceding emergency recovery or panic handling.
        /// </summary>
        /// <param name="category">📑 <i>Domain category originating the event.</i></param>
        /// <param name="context">📜 <i>Subsystem or component context name.</i></param>
        /// <param name="message">💬 <i>Critical failure description.</i></param>
        /// <param name="ex">💥 <i>Critical exception triggering the fatal condition.</i></param>
        void Fatal(LogCategory category, string context, string message, Exception ex);

        // ════════════════════════════════════════════════════════════════════════════════
        // RULES / FILTERING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖨️ Re-enables diagnostic output for a specified <b>category name</b>.
        /// </summary>
        /// <param name="category">📄 <i>Target logging category string.</i></param>
        void EnableCategory(string category);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖨️ Suppresses diagnostic output for a specified <b>category name</b>.
        /// </summary>
        /// <param name="category">📄 <i>Target logging category string to suppress.</i></param>
        void DisableCategory(string category);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖨️ Re-enables diagnostic output for a specific <b>category and log severity combination</b>.
        /// </summary>
        /// <param name="category">📄 <i>Target logging category name.</i></param>
        /// <param name="level">🎚️ <i>Log severity level to restore.</i></param>
        void Enable(string category, LogLevel level);

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖨️ Suppresses diagnostic output for a specific <b>category and log severity combination</b>.
        /// </summary>
        /// <param name="category">📄 <i>Target logging category name.</i></param>
        /// <param name="level">🎚️ <i>Log severity level to suppress.</i></param>
        void Disable(string category, LogLevel level);
    }
}
