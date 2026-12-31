using System.Runtime.CompilerServices;

using TKingEngine.API.Infrastructure.Logger.Category;

namespace TKingEngine.API.Infrastructure.Logger
{
    /// <summary>
    ///     Interpolated string handler for <see cref="ILogger.Trace"/> calls.
    ///     Created by the compiler when a <c>$"..."</c> argument is passed to a
    ///     <see cref="ILogger.Trace"/> overload that accepts this type.
    ///     When Trace is disabled the constructor sets <c>handlerIsValid = false</c>
    ///     and the compiler skips all interpolated-hole evaluations.
    /// </summary>
    [InterpolatedStringHandler]
    public ref struct LogTraceHandler
    {
        private LogHandlerCore _core;

        /// <inheritdoc cref="LogHandlerCore.IsEnabled"/>
        public bool IsEnabled => _core.IsEnabled;

        /// <param name="literalLength">Total characters in literal parts (compiler-supplied).</param>
        /// <param name="formattedCount">Number of interpolated holes (compiler-supplied).</param>
        /// <param name="logger">Logger used to evaluate the filter; forwarded by <c>[InterpolatedStringHandlerArgument]</c>.</param>
        /// <param name="category">Log category; forwarded by <c>[InterpolatedStringHandlerArgument]</c>.</param>
        /// <param name="handlerIsValid">Set to <c>false</c> by the constructor when the level is disabled.</param>
        public LogTraceHandler(
            int         literalLength,
            int         formattedCount,
            ILogger     logger,
            LogCategory category,
            out bool    handlerIsValid
            )
            => _core = new LogHandlerCore(
                literalLength, formattedCount,
                logger, category, Level.LogLevel.Trace,
                out handlerIsValid
                );

        /// <inheritdoc cref="LogHandlerCore.AppendLiteral"/>
        public void AppendLiteral(string value) => _core.AppendLiteral(value);

        /// <inheritdoc cref="LogHandlerCore.AppendFormatted{T}(T)"/>
        public void AppendFormatted<T>(T value) => _core.AppendFormatted(value);

        /// <inheritdoc cref="LogHandlerCore.AppendFormatted{T}(T,string?)"/>
        public void AppendFormatted<T>(T value, string? format) => _core.AppendFormatted(value, format);

        /// <inheritdoc cref="LogHandlerCore.AppendFormatted{T}(T,int)"/>
        public void AppendFormatted<T>(T value, int alignment) => _core.AppendFormatted(value, alignment);

        /// <inheritdoc cref="LogHandlerCore.AppendFormatted{T}(T,int,string?)"/>
        public void AppendFormatted<T>(
            T       value,
            int     alignment,
            string? format
            ) => _core.AppendFormatted(
                value,
                alignment,
                format
                );

        /// <inheritdoc cref="LogHandlerCore.AppendFormatted(string?)"/>
        public void AppendFormatted(string? value) => _core.AppendFormatted(value);

        /// <inheritdoc cref="LogHandlerCore.AppendFormatted(string?,int,string?)"/>
        public void AppendFormatted(
            string? value,
            int     alignment,
            string? format = null
            ) => _core.AppendFormatted(
                value,
                alignment,
                format
                );

        /// <inheritdoc cref="LogHandlerCore.AppendFormatted(object?,int,string?)"/>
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
