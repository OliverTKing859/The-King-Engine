using System;
using TKingEngine.Abstractions.Core.Engine.Logger;

namespace TKingEngine.Infrastructure.Logger
{
    /// <summary>
    /// Provides console-based logging functionality for the TKingEngine.
    /// Implements the <see cref="ILogger"/> interface to output log messages to the console.
    /// </summary>
    /// <remarks>
    /// This logger supports four log levels: Info, Warn, Error, and Debug.
    /// The Debug level can be enabled/disabled via the <see cref="IsEnableDebug"/> property.
    /// </remarks>
    /// <seealso cref="TKingEngine.Abstractions.Core.Engine.Logger.ILogger"/>
    public class ConsoleLogger : ILogger
    {
        // ═════════════════════════════════════════════════════════════
        // LOGGER CONFIGURATION
        // ═════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public bool IsEnableDebug { get; set; } = true;

        // ═════════════════════════════════════════════════════════════
        // MESSAGE METHODS
        // INFO MESSAGE
        // ═════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Info(string message)
        {
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine(message);
            Console.ResetColor();
        }

        // ════════════════════════════════════════════════════════════
        // WARN MESSAGE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Warn(string message)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine(message);
            Console.ResetColor();
        }

        // ════════════════════════════════════════════════════════════
        // ERROR MESSAGE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Error(string message)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine(message);
            Console.ResetColor();
        }

        // ════════════════════════════════════════════════════════════
        // DEBUG MESSAGE
        // ════════════════════════════════════════════════════════════
        /// <inheritdoc />
        public void Debug(string message)
        {
            if (!IsEnableDebug) return;
            Console.ForegroundColor = ConsoleColor.Gray;
            Console.WriteLine(message);
            Console.ResetColor();
        }
    }
}
