using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Infrastructure.Logger.Level;

using TKingEngine.Infrastructure.Logger;

namespace TKingEngine.Tests.Infrastructure.Logger
{
    /// <summary>
    ///     A concrete logger extending <see cref="LoggerBase"/> that records every
    ///     message that passes the filter, without producing console output.
    ///     Inherits the full three-stage filter from <see cref="LoggerBase.IsEnabled"/>.
    /// </summary>
    internal sealed class FilteredTestLogger : LoggerBase
    {
        public readonly List<(LogLevel Level, LogCategory Category, string Context, string Message)> Entries = [];

        public override void Trace(
            LogCategory cat,
            string      ctx,
            string      msg
        ) => Emit(
            LogLevel.Trace,
            cat,
            ctx,
            msg
        );
        public override void Debug(
            LogCategory cat,
            string      ctx,
            string      msg
        ) => Emit(
            LogLevel.Debug,
            cat,
            ctx,
            msg
        );
        public override void Info(
            LogCategory cat,
            string      ctx,
            string      msg
        ) => Emit(
            LogLevel.Info,
            cat,
            ctx,
            msg
        );
        public override void Warn(
            LogCategory cat,
            string      ctx,
            string      msg
        ) => Emit(
            LogLevel.Warn,
            cat,
            ctx,
            msg
        );
        public override void Error(
            LogCategory cat,
            string      ctx,
            string      msg
        ) => Emit(
            LogLevel.Error,
            cat,
            ctx,
            msg
        );
        public override void Error(
            LogCategory cat,
            string      ctx,
            string      msg,
            Exception   ex
        ) => Emit(
            LogLevel.Error,
            cat,
            ctx,
            $"{msg}\n{ex}"
        );
        public override void Fatal(
            LogCategory cat,
            string      ctx,
            string      msg
        ) => Emit(
            LogLevel.Fatal,
            cat,
            ctx,
            msg
        );
        public override void Fatal(
            LogCategory cat,
            string      ctx,
            string      msg,
            Exception   ex
        ) => Emit(
            LogLevel.Fatal,
            cat,
            ctx,
            $"{msg}\n{ex}"
        );

        private void Emit(
            LogLevel    level,
            LogCategory cat,
            string      ctx,
            string      msg
        )
        {
            if (IsEnabled(cat, level))
                Entries.Add((level, cat, ctx, msg));
        }
    }
}