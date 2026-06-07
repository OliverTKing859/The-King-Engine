using System;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Logger
{
    /// <summary>
    ///     Console-based implementation of the engine logger.
    /// </summary>
    /// <remarks>
    ///     Provides real-time logging output to the system console using colored
    ///     formatting, severity filtering, and category-based rules.
    ///     
    ///     This logger is intended for development and debugging environments.
    ///     It is not designed for production-grade file or remote logging.
    /// </remarks>
    public class ConsoleLogger : ILogger
    {
        // ═════════════════════════════════════════════════════════════
        // FIELDS
        // ═════════════════════════════════════════════════════════════
        /// <summary>
        ///     Internal configuration object controlling filtering and output behavior.
        /// </summary>
        private readonly LoggerConfig config = new();

        // ═════════════════════════════════════════════════════════════
        // CONFIGURATION
        // ═════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsEnableDebug
        {
            get => config.IsEnableDebug;
            set => config.IsEnableDebug = value;
        }

        /// <inheritdoc />
        public LogLevel MinimumLevel
        {
            get => config.MinimumLevel;
            set => config.MinimumLevel = value;
        }

        // ════════════════════════════════════════════════════════════
        // RULE CONTROL
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Disables logging output for an entire category.
        /// </summary>
        public void DisableCategory(string category)
        {
            config.DisabledRules.Add(
                (category.ToUpper(), null)
            );
        }

        /// <summary>
        ///     Re-enables logging output for an entire category.
        /// </summary>
        public void EnableCategory(string category)
        {
            config.DisabledRules.Remove(
                (category.ToUpper(), null)
            );
        }

        /// <summary>
        ///     Disables logging for a specific category and log level combination.
        /// </summary>
        public void Disable(string category, LogLevel level)
        {
            config.DisabledRules.Add(
                (category.ToUpper(), level)
            );
        }

        /// <summary>
        ///     Re-enables logging for a specific category and log level combination.
        /// </summary>
        public void Enable(string category, LogLevel level)
        {
            config.DisabledRules.Remove(
                (category.ToUpper(), level)
            );
        }

        // ═════════════════════════════════════════════════════════════
        // RULE CHECK
        // ═════════════════════════════════════════════════════════════
        /// <summary>
        ///     Determines whether a log entry is blocked by category or level rules.
        /// </summary>
        private bool IsBlocked(string category, LogLevel level)
        {
            category = category.ToUpper();

            // Entire category disabled
            if (config.DisabledRules.Contains((category, null)))
                return true;

            // Specific level disabled
            if (config.DisabledRules.Contains((category, level)))
                return true;

            return false;
        }

        // ═════════════════════════════════════════════════════════════
        // INTERNAL LOG METHOD
        // ═════════════════════════════════════════════════════════════
        /// <summary>
        ///     Internal logging pipeline that applies filtering and outputs to console.
        /// </summary>
        private void Log(
            LogLevel level,
            LogCategory category,
            string context,
            string message,
            ConsoleColor color
            )
        {
            // ═══ Global debug switch
            if (level == LogLevel.Debug && !IsEnableDebug)
                return;

            // ═══ Minimum level filter
            if (level < config.MinimumLevel)
                return;

            var finalCategory = $"{category.ToCategoryString()}:{context}";

            // ═══ Rule-based filter
            if (IsBlocked(finalCategory, level))
                return;

            Console.ForegroundColor = color;

            Console.WriteLine($"[{level.ToString().ToUpper()}][{finalCategory}] {message}");

            Console.ResetColor();
        }


        // ════════════════════════════════════════════════════════════
        // LOG METHODS
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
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

        /// <inheritdoc />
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

        /// <inheritdoc />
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

        /// <inheritdoc />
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

        /// <inheritdoc />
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

        /// <inheritdoc />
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

        /// <inheritdoc />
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

        /// <inheritdoc />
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
}
