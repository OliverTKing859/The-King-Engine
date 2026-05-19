using System;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Logger
{
    public class ConsoleLogger : ILogger
    {
        // ═════════════════════════════════════════════════════════════
        // FIELDS
        // ═════════════════════════════════════════════════════════════
        private readonly LoggerConfig config = new();

        // ═════════════════════════════════════════════════════════════
        // CONFIGURATION
        // ═════════════════════════════════════════════════════════════
        public bool IsEnableDebug
        {
            get => config.IsEnableDebug;
            set => config.IsEnableDebug = value;
        }

        public LogLevel MinimumLevel
        {
            get => config.MinimumLevel;
            set => config.MinimumLevel = value;
        }

        // ════════════════════════════════════════════════════════════
        // RULE CONTROL
        // ════════════════════════════════════════════════════════════
        public void DisableCategory(string category)
        {
            config.DisabledRules.Add(
                (category.ToUpper(), null)
            );
        }

        public void EnableCategory(string category)
        {
            config.DisabledRules.Remove(
                (category.ToUpper(), null)
            );
        }
        public void Disable(string category, LogLevel level)
        {
            config.DisabledRules.Add(
                (category.ToUpper(), level)
            );
        }

        public void Enable(string category, LogLevel level)
        {
            config.DisabledRules.Remove(
                (category.ToUpper(), level)
            );
        }

        // ═════════════════════════════════════════════════════════════
        // RULE CHECK
        // ═════════════════════════════════════════════════════════════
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
        private void Log(
            LogLevel level,
            string category,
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

            // ═══ Rule-based filter
            if (IsBlocked(category, level))
                return;

            Console.ForegroundColor = color;

            Console.WriteLine($"[{level.ToString().ToUpper()}][{category}] {message}");

            Console.ResetColor();
        }

        // ════════════════════════════════════════════════════════════
        // TRACE MESSAGE
        // ════════════════════════════════════════════════════════════
        public void Trace(string category, string message)
        {
            Log(LogLevel.Trace, category, message, ConsoleColor.DarkGray);
        }

        // ════════════════════════════════════════════════════════════
        // DEBUG MESSAGE
        // ════════════════════════════════════════════════════════════
        public void Debug(string category, string message)
        {
            Log(LogLevel.Debug, category, message, ConsoleColor.Gray);
        }

        // ═════════════════════════════════════════════════════════════
        // INFO MESSAGE
        // ═════════════════════════════════════════════════════════════

        public void Info(string category, string message)
        {
            Log(LogLevel.Info, category, message, ConsoleColor.White);
        }

        // ════════════════════════════════════════════════════════════
        // WARN MESSAGE
        // ════════════════════════════════════════════════════════════

        public void Warn(string category, string message)
        {
            Log(LogLevel.Warn, category, message, ConsoleColor.Yellow);
        }

        // ════════════════════════════════════════════════════════════
        // ERROR MESSAGE
        // ════════════════════════════════════════════════════════════
        public void Error(string category, string message)
        {
            Log(LogLevel.Error, category, message, ConsoleColor.Red);
        }
        public void Error(string category, string message, Exception ex)
        {
            Log(
                LogLevel.Error,
                category,
                $"{message}\n{ex}",
                ConsoleColor.Red
            );
        }

        // ════════════════════════════════════════════════════════════
        // FATAL MESSAGE
        // ════════════════════════════════════════════════════════════
        public void Fatal(string category, string message)
        {
            Log(LogLevel.Fatal, category, message, ConsoleColor.DarkRed);
        }

        public void Fatal(string category, string message, Exception ex)
        {
            Log(
                LogLevel.Fatal,
                category,
                $"{message}\n{ex}",
                ConsoleColor.DarkRed
            );
        }
    }
}
