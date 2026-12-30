using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Infrastructure.Logger.Level;

using TKingEngine.Infrastructure.Logger.Extensions;

namespace TKingEngine.Infrastructure.Logger.Console
{
    /// <summary>
    ///     Console-based implementation of the engine logging infrastructure.
    ///     Provides real-time diagnostic logging output directly to the system console,
    ///     featuring color-coded severity formatting, minimum level thresholds, and
    ///     category-based suppression rules.
    /// </summary>
    /// <remarks>
    ///     All filtering is delegated to <see cref="LoggerBase.IsEnabled"/> so that
    ///     handler checks and output checks remain consistent.
    /// </remarks>
    internal class ConsoleLogger : LoggerBase
    {
        private static readonly ConsoleOutputDispatcher Output = new();

        // ════════════════════════════════════════════════════════════════════════════════
        // OUTPUT METHODS
        // ════════════════════════════════════════════════════════════════════════════════
        public override void Trace(
            LogCategory category,
            string      context,
            string      message
            )
            => Log(
                LogLevel.Trace,
                category,
                context,
                message,
                ConsoleColor.DarkGray
                );

        public override void Debug(
            LogCategory category,
            string      context,
            string      message
            )
            => Log(
                LogLevel.Debug,
                category,
                context,
                message,
                ConsoleColor.Gray
                );

        public override void Info(
            LogCategory category,
            string      context,
            string      message
            )
            => Log(
                LogLevel.Info,
                category,
                context,
                message,
                ConsoleColor.White
                );

        public override void Warn(
            LogCategory category,
            string      context,
            string      message
            )
            => Log(
                LogLevel.Warn,
                category,
                context,
                message,
                ConsoleColor.Yellow
                );

        public override void Error(
            LogCategory category,
            string      context,
            string      message
            )
            => Log(
                LogLevel.Error,
                category,
                context,
                message,
                ConsoleColor.Red
                );

        public override void Error(
            LogCategory category,
            string      context,
            string      message,
            Exception   ex
            )
            => Log(
                LogLevel.Error,
                category,
                context,
                $"{message}\n{ex}",
                ConsoleColor.Red
                );

        public override void Fatal(
            LogCategory category,
            string      context,
            string      message
            )
            => Log(
                LogLevel.Fatal,
                category,
                context,
                message,
                ConsoleColor.DarkRed
                );

        public override void Fatal(
            LogCategory category,
            string      context,
            string      message,
            Exception   ex
            )
            => Log(
                LogLevel.Fatal,
                category,
                context,
                $"{message}\n{ex}",
                ConsoleColor.DarkRed
                );

        // ════════════════════════════════════════════════════════════════════════════════
        // INTERNAL LOG DISPATCH
        // ════════════════════════════════════════════════════════════════════════════════
        private void Log(
            LogLevel     level,
            LogCategory  category,
            string       context,
            string       message,
            ConsoleColor color
            )
        {
            if (!IsEnabled(category, level))
                return;

            var finalCategory = $"{category.ToCategoryString()}:{context}";
            Output.Enqueue(
                $"[{level.ToString().ToUpperInvariant()}][{finalCategory}] {message}",
                color
                );
        }
    }
}