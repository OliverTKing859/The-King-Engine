using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;

using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Infrastructure.Logger.Level;

using TKingEngine.Infrastructure.Logger.Config;
using TKingEngine.Infrastructure.Logger.Extensions;

namespace TKingEngine.Infrastructure.Logger.Console
{
    /// <summary>
    ///     🖨️ <b>Console-based implementation</b> of the central engine logging infrastructure.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Provides real-time diagnostic logging output directly to the system console, featuring color-coded severity 
    ///         formatting, minimum level thresholds, and category-based suppression rules.
    ///     </para>
    ///     <para>
    ///         This logger stores its runtime configuration and suppression rules inside an internal
    ///         <see cref = "LoggerConfig" /> instance.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="ILogger"/>
    ///         <seealso cref="LoggerConfig"/>
    ///         <seealso cref="LogExtensions"/>
    ///     </para>
    /// </remarks>
    internal class ConsoleLogger : ILogger
    {
        private static readonly ConsoleOutputDispatcher Output = new();

        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📦 <i>Internal configuration instance controlling severity thresholds and suppression rules.</i></summary>
        private readonly LoggerConfig _config = new();

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIGURATION
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>🔼 <i>Global switch enabling or disabling debug-level messages.</i></remarks>
        public bool IsEnableDebug
        {
            get => _config.IsEnableDebug;
            set => _config.IsEnableDebug = value;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>🔼 <i>Minimum severity threshold required for log processing.</i></remarks>
        public LogLevel MinimumLevel
        {
            get => _config.MinimumLevel;
            set => _config.MinimumLevel = value;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // LEVEL CHECKS
        // ════════════════════════════════════════════════════════════════════════════════
        public bool IsTraceEnabled(LogCategory category)
        {
            if (_config.MinimumLevel > LogLevel.Trace)
                return false;
            return !IsBlocked(category.ToCategoryString(), LogLevel.Trace);
        }

        public bool IsDebugEnabled(LogCategory category)
        {
            if (!_config.IsEnableDebug || _config.MinimumLevel > LogLevel.Debug)
                return false;
            return !IsBlocked(category.ToCategoryString(), LogLevel.Debug);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CATEGORY CONTROL
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖨️ Disables diagnostic logging output for an <b>entire category</b>.
        /// </summary>
        /// <param name="category">📄 <i>Target logging category name to suppress.</i></param>
        public void DisableCategory(string category)
            => _config.DisabledRules.Add((category.ToUpperInvariant(), null));

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖨️ Disables diagnostic logging output for an <b>entire category</b>
        ///     at a specific log level.
        /// </summary>
        /// <param name="category">📄 <i>Target logging category name to suppress.</i></param>
        /// <param name="level">🎚️ <i>Specific log level severity to disable.</i></param>
        public void DisableCategory(string category, LogLevel level)
            => _config.DisabledRules.Add((category.ToUpperInvariant(), level));

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖨️ Re-enables diagnostic logging output for a previously suppressed <b>category</b>.
        /// </summary>
        /// <param name="category">📄 <i>Target logging category name to restore.</i></param>
        public void EnableCategory(string category)
            => _config.DisabledRules.Remove((category.ToUpperInvariant(), null));

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖨️ Re-enables diagnostic logging output for a category at a specific
        ///     <b>log level</b>.
        /// </summary>
        /// <param name="category">📄 <i>Target logging category name to restore.</i></param>
        /// <param name="level">🎚️ <i>Specific log level severity to re-enable.</i></param>
        public void EnableCategory(string category, LogLevel level)
            => _config.DisabledRules.Remove((category.ToUpperInvariant(), level));

        // ════════════════════════════════════════════════════════════════════════════════
        // RULE CONTROL
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖨️ Suppresses diagnostic output for a specific <b>category</b>
        ///     regardless of severity.
        /// </summary>
        /// <param name="category">📄 <i>Exact logging category name to suppress.</i></param>
        public void Disable(string category)
            => _config.DisabledRules.Add((category.ToUpperInvariant(), null));

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖨️ Suppresses diagnostic output for a specific <b>category and log level</b> combination.
        /// </summary>
        /// <param name="category">📄 <i>Target logging category name.</i></param>
        /// <param name="level">🎚️ <i>Specific log level severity to disable.</i></param>
        public void Disable(string category, LogLevel level)
            => _config.DisabledRules.Add((category.ToUpperInvariant(), level));

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖨️ Restores diagnostic output for a specific <b>category</b>
        ///     regardless of severity.
        /// </summary>
        /// <param name="category">📄 <i>Exact logging category name to restore.</i></param>
        public void Enable(string category)
            => _config.DisabledRules.Remove((category.ToUpperInvariant(), null));
        
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     🖨️ Restores diagnostic output for a specific <b>category and log level</b> combination.
        /// </summary>
        /// <param name="category">📄 <i>Target logging category name.</i></param>
        /// <param name="level">🎚️ <i>Specific log level severity to re-enable.</i></param>
        public void Enable(string category, LogLevel level)
            => _config.DisabledRules.Remove((category.ToUpperInvariant(), level));

        // ════════════════════════════════════════════════════════════════════════════════
        // RULE CHECK
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     👋 Evaluates whether a target log entry is currently suppressed by category or level rules.
        /// </summary>
        /// <param name="category">📄 <i>Formatted category string to evaluate.</i></param>
        /// <param name="level">🎚️ <i>Log severity level to verify.</i></param>
        /// <returns><c>true</c> if output is blocked by configuration; otherwise, <c>false</c>.</returns>
        private bool IsBlocked(string category, LogLevel level)
        {
            category = category.ToUpperInvariant();

            // Exact rule
            if (_config.DisabledRules.Contains((category, null)) ||
                _config.DisabledRules.Contains((category, level)))
                return true;

            // Category rules
            var separator = category.IndexOf(':');

            while (separator >= 0)
            {
                var parentCategory = category[..separator];

                if (_config.DisabledRules.Contains((parentCategory, null)) ||
                    _config.DisabledRules.Contains((parentCategory, level)))
                    return true;

                separator = category.IndexOf(':', separator + 1);
            }

            return false;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // INTERNAL LOG METHOD
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     👋 Internal logging pipeline responsible for filtering, formatting and emitting console log entries.
        /// </summary>
        /// <param name="level">🎚️ <i>Severity level of the log entry.</i></param>
        /// <param name="category">📑 <i>Engine domain category associated with the entry.</i></param>
        /// <param name="context">📜 <i>Specific subsystem context originating the log.</i></param>
        /// <param name="message">💬 <i>Textual payload describing the event.</i></param>
        /// <param name="color">🖥️ <i>Console foreground color mapped to the log severity.</i></param>
        private void Log(
            LogLevel     level,
            LogCategory  category,
            string       context,
            string       message,
            ConsoleColor color
            )
        {
            // ═══ Global debug switch
            if (level == LogLevel.Debug && !IsEnableDebug)
                return;

            // ═══ Minimum level filter
            if (level < _config.MinimumLevel)
                return;

            var finalCategory = $"{category.ToCategoryString()}:{context}";

            // ═══ Rule-based filter
            if (IsBlocked(finalCategory, level))
                return;

            Output.Enqueue(
                $"[{level.ToString().ToUpperInvariant()}][{finalCategory}] {message}",
                color);
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // LOG METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🖨️ Writes high-density <b>trace messages</b> for fine-grained execution diagnostics.
        /// </remarks>
        /// <param name="category">📑 <i>Engine domain category originating the event.</i></param>
        /// <param name="context">📜 <i>Subsystem or component context name.</i></param>
        /// <param name="message">💬 <i>Diagnostic trace payload.</i></param>
        public void Trace(LogCategory category, string context, string message)
        {
            Log(
                LogLevel.Trace,
                category,
                context,
                message,
                ConsoleColor.DarkGray
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🖨️ Writes <b>debug messages</b> useful during active system development.
        /// </remarks>
        /// <param name="category">📑 <i>Engine domain category originating the event.</i></param>
        /// <param name="context">📜 <i>Subsystem or component context name.</i></param>
        /// <param name="message">💬 <i>Debug statement content.</i></param>
        public void Debug(LogCategory category, string context, string message)
        {
            Log(
                LogLevel.Debug,
                category,
                context,
                message,
                ConsoleColor.Gray
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🖨️ Writes high-level <b>informational messages</b> regarding normal engine operations.
        /// </remarks>
        /// <param name="category">📑 <i>Engine domain category originating the event.</i></param>
        /// <param name="context">📜 <i>Subsystem or component context name.</i></param>
        /// <param name="message">💬 <i>Informational message body.</i></param>
        public void Info(LogCategory category, string context, string message)
        {
            Log(
                LogLevel.Info,
                category,
                context,
                message,
                ConsoleColor.White
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🖨️ Writes <b>warning notices</b> for non-fatal irregularities or potential issues.
        /// </remarks>
        /// <param name="category">📑 <i>Engine domain category originating the event.</i></param>
        /// <param name="context">📜 <i>Subsystem or component context name.</i></param>
        /// <param name="message">💬 <i>Warning description payload.</i></param>
        public void Warn(LogCategory category, string context, string message)
        {
            Log(
                LogLevel.Warn,
                category,
                context,
                message,
                ConsoleColor.Yellow
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🖨️ Writes <b>error messages</b> for recoverable operational failures.
        /// </remarks>
        /// <param name="category">📑 <i>Engine domain category originating the event.</i></param>
        /// <param name="context">📜 <i>Subsystem or component context name.</i></param>
        /// <param name="message">💬 <i>Description of the encountered error.</i></param>
        public void Error(LogCategory category, string context, string message)
        {
            Log(
                LogLevel.Error,
                category,
                context,
                message,
                ConsoleColor.Red
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🖨️ Writes <b>error messages with exception details</b> for caught operational failures.
        /// </remarks>
        /// <param name="category">📑 <i>Engine domain category originating the event.</i></param>
        /// <param name="context">📜 <i>Subsystem or component context name.</i></param>
        /// <param name="message">💬 <i>Description of the encountered error.</i></param>
        /// <param name="ex">💥 <i>Caught exception instance associated with the error.</i></param>
        public void Error(LogCategory category, string context, string message, Exception ex)
        {
            Log(
                LogLevel.Error,
                category,
                context,
                $"{message}\n{ex}",
                ConsoleColor.Red
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🖨️ Writes <b>fatal error notifications</b> for unrecoverable subsystem failures.
        /// </remarks>
        /// <param name="category">📑 <i>Engine domain category originating the event.</i></param>
        /// <param name="context">📜 <i>Subsystem or component context name.</i></param>
        /// <param name="message">💬 <i>Critical failure description payload.</i></param>
        public void Fatal(LogCategory category, string context, string message)
        {
            Log(
                LogLevel.Fatal,
                category,
                context,
                message,
                ConsoleColor.DarkRed
            );
        }

        // ════════════════════════════════════════════════════════════════════════════════
        /// <inheritdoc />
        /// <remarks>
        ///     🖨️ Writes <b>fatal error notifications with exception details</b> prior to emergency shutdown or panic handling.
        /// </remarks>
        /// <param name="category">📑 <i>Engine domain category originating the event.</i></param>
        /// <param name="context">📜 <i>Subsystem or component context name.</i></param>
        /// <param name="message">💬 <i>Critical failure description payload.</i></param>
        /// <param name="ex">💥 <i>Critical exception triggering the fatal failure.</i></param>
        public void Fatal(LogCategory category, string context, string message, Exception ex)
        {
            Log(
                LogLevel.Fatal,
                category,
                context,
                $"{message}\n{ex}",
                ConsoleColor.DarkRed
            );
        }
    }

    /// <summary>Serializes console I/O away from engine worker and render threads.</summary>
    internal sealed class ConsoleOutputDispatcher
    {
        private readonly ConcurrentQueue<(string Message, ConsoleColor Color)> _pending = new();
        private readonly AutoResetEvent _wake = new(false);
        private readonly Thread _worker;

        public ConsoleOutputDispatcher()
        {
            _worker = new Thread(Drain)
            {
                IsBackground = true,
                Name = "TKE Console Logger"
            };
            _worker.Start();
        }

        public void Enqueue(string message, ConsoleColor color)
        {
            _pending.Enqueue((message, color));
            _wake.Set();
        }

        private void Drain()
        {
            while (true)
            {
                _wake.WaitOne();
                while (_pending.TryDequeue(out (string Message, ConsoleColor Color) entry))
                {
                    try
                    {
                        System.Console.ForegroundColor = entry.Color;
                        System.Console.WriteLine(entry.Message);
                        System.Console.ResetColor();
                    }
                    catch (IOException)
                    {
                        // Console output can disappear when the host closes its stream.
                    }
                }
            }
        }
    }
}
