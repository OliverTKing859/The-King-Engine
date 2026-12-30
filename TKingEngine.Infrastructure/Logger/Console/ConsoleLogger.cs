using System.Collections.Concurrent;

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

    /// <summary>Serializes console I/O away from engine worker and render threads.</summary>
    internal sealed class ConsoleOutputDispatcher
    {
        private readonly ConcurrentQueue<(string Message, ConsoleColor Color)> _pending = new();
        private readonly AutoResetEvent                                        _wake = new(false);
        private readonly Thread                                                _worker;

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