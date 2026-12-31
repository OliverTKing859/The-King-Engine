using System.Runtime.CompilerServices;

using TKingEngine.API.Infrastructure.Logger.Category;

namespace TKingEngine.API.Infrastructure.Logger
{
    /// <summary>
    ///     Interpolated string handler for <see cref="ILogger.Error"/> calls.
    ///     When Error logging is disabled the constructor sets <c>handlerIsValid = false</c>
    ///     and the compiler skips all interpolated-hole evaluations.
    /// </summary>
    [InterpolatedStringHandler]
    public ref struct LogErrorHandler
    {
        private LogHandlerCore _core;

        public bool IsEnabled => _core.IsEnabled;

        public LogErrorHandler(
            int         literalLength,
            int         formattedCount,
            ILogger     logger,
            LogCategory category,
            out bool    handlerIsValid
            )
            => _core = new LogHandlerCore(
                literalLength, formattedCount,
                logger, category, Level.LogLevel.Error,
                out handlerIsValid
                );

        public void AppendLiteral(string value)                                          => _core.AppendLiteral(value);
        public void AppendFormatted<T>(T value)                                          => _core.AppendFormatted(value);
        public void AppendFormatted<T>(T value, string? format)                          => _core.AppendFormatted(value, format);
        public void AppendFormatted<T>(T value, int alignment)                           => _core.AppendFormatted(value, alignment);
        public void AppendFormatted<T>(
            T       value,
            int     alignment,
            string? format
            )           => _core.AppendFormatted(
                value,
                alignment,
                format
                );
        public void AppendFormatted(string? value)                                       => _core.AppendFormatted(value);
        public void AppendFormatted(
            string? value,
            int     alignment,
            string? format = null
            ) => _core.AppendFormatted(
                value,
                alignment,
                format
                );
        public void AppendFormatted(
            object? value,
            int     alignment = 0,
            string? format = null
            ) => _core.AppendFormatted(
                value,
                alignment,
                format
                );

        internal string ToStringAndClear() => _core.ToStringAndClear();
    }
}