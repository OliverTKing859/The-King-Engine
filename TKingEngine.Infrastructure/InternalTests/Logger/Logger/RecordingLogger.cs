using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Infrastructure.Logger.Level;

namespace TKingEngine.Tests.Infrastructure.Logger
{
    /// <summary>
    ///     Recording <see cref="ILogger"/> test double that captures every emitted entry.
    /// </summary>
    internal sealed class RecordingLogger : ILogger
    {
        public readonly List<(LogLevel Level, string Message)> Entries = [];
        public LogLevel MinimumLevel { get; set; } = LogLevel.Trace;
        public bool     IsEnableDebug { get; set; } = true;

        public void Trace(
            LogCategory cat,
            string      ctx,
            string      msg
        ) => AddEntry(
            LogLevel.Trace,
            cat,
            msg
        );
        public void Debug(
            LogCategory cat,
            string      ctx,
            string      msg
        ) => AddEntry(
            LogLevel.Debug,
            cat,
            msg
        );
        public void Info(
            LogCategory cat,
            string      ctx,
            string      msg
        ) => AddEntry(
            LogLevel.Info,
            cat,
            msg
        );
        public void Warn(
            LogCategory cat,
            string      ctx,
            string      msg
        ) => AddEntry(
            LogLevel.Warn,
            cat,
            msg
        );
        public void Error(
            LogCategory cat,
            string      ctx,
            string      msg
        ) => AddEntry(
            LogLevel.Error,
            cat,
            msg
        );
        public void Error(
            LogCategory cat,
            string      ctx,
            string      msg,
            Exception   ex
        ) => AddEntry(
            LogLevel.Error,
            cat,
            $"{msg}\n{ex}"
        );
        public void Fatal(
            LogCategory cat,
            string      ctx,
            string      msg
        ) => AddEntry(
            LogLevel.Fatal,
            cat,
            msg
        );
        public void Fatal(
            LogCategory cat,
            string      ctx,
            string      msg,
            Exception   ex
        ) => AddEntry(
            LogLevel.Fatal,
            cat,
            $"{msg}\n{ex}"
        );

        public void EnableCategory(string category)
        {
        }
        public void DisableCategory(string category)
        {
        }
        public void Enable(string category, LogLevel level)
        {
        }
        public void Disable(string category, LogLevel level)
        {
        }
        public bool IsEnabled(LogCategory category, LogLevel level)
            => MinimumLevel <= level && !(level == LogLevel.Debug && !IsEnableDebug);

        public bool IsTraceEnabled(LogCategory category) => IsEnabled(category, LogLevel.Trace);

        public bool IsDebugEnabled(LogCategory category) => IsEnabled(category, LogLevel.Debug);

        private void AddEntry(
            LogLevel    level,
            LogCategory cat,
            string      msg
        )
        {
            if (((ILogger)this).IsEnabled(cat, level))
                Entries.Add((level, msg));
        }
    }
}