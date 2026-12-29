using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Infrastructure.Logger.Level;

using TKingEngine.Infrastructure.Logger;

namespace TKingEngine.Tests.Infrastructure.Logger
{
    /// <summary>
    ///     A <see cref="LoggerBase"/> subclass that adds an extra custom rule on top of
    ///     the standard filters, to verify that the extension point works correctly.
    /// </summary>
    internal sealed class CustomFilterLogger : LoggerBase
    {
        public readonly List<string> Entries = [];

        /// <summary>When set, messages with a context equal to this value are suppressed.</summary>
        public string? BlockedContext { get; set; }

        public new bool IsEnabled(LogCategory category, LogLevel level)
        {
            // ═══ Apply standard filtering first, then the custom rule.
            if (!base.IsEnabled(category, level))
                return false;

            return true; // custom per-message filtering happens at output time
        }

        public override void Trace(
            LogCategory cat,
            string      ctx,
            string      msg
        ) => Emit(
            cat,
            LogLevel.Trace,
            ctx,
            msg
        );
        public override void Debug(
            LogCategory cat,
            string      ctx,
            string      msg
        ) => Emit(
            cat,
            LogLevel.Debug,
            ctx,
            msg
        );
        public override void Info(
            LogCategory cat,
            string      ctx,
            string      msg
        ) => Emit(
            cat,
            LogLevel.Info,
            ctx,
            msg
        );
        public override void Warn(
            LogCategory cat,
            string      ctx,
            string      msg
        ) => Emit(
            cat,
            LogLevel.Warn,
            ctx,
            msg
        );
        public override void Error(
            LogCategory cat,
            string      ctx,
            string      msg
        ) => Emit(
            cat,
            LogLevel.Error,
            ctx,
            msg
        );
        public override void Error(
            LogCategory cat,
            string      ctx,
            string      msg,
            Exception   ex
        ) => Emit(
            cat,
            LogLevel.Error,
            ctx,
            $"{msg}\n{ex}"
        );
        public override void Fatal(
            LogCategory cat,
            string      ctx,
            string      msg
        ) => Emit(
            cat,
            LogLevel.Fatal,
            ctx,
            msg
        );
        public override void Fatal(
            LogCategory cat,
            string      ctx,
            string      msg,
            Exception   ex
        ) => Emit(
            cat,
            LogLevel.Fatal,
            ctx,
            msg
        );

        private void Emit(
            LogCategory cat,
            LogLevel    level,
            string      ctx,
            string      msg
        )
        {
            if (base.IsEnabled(cat, level) && ctx != BlockedContext)
                Entries.Add(msg);
        }
    }
}