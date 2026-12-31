using System.Runtime.CompilerServices;

using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Infrastructure.Logger.Level;

namespace TKingEngine.API.Infrastructure.Logger
{
    /// <summary>
    ///     Shared implementation core used by all level-specific log handler types.
    ///     Evaluates the filter decision once in the constructor; subsequent Append calls
    ///     are no-ops when the level is disabled.
    /// </summary>
    internal ref struct LogHandlerCore
    {
        private          DefaultInterpolatedStringHandler _inner;
        private readonly bool                             _enabled;

        internal bool IsEnabled => _enabled;

        internal LogHandlerCore(
            int          literalLength,
            int          formattedCount,
            ILogger      logger,
            LogCategory  category,
            LogLevel     level,
            out bool     handlerIsValid
            )
        {
            _enabled       = logger.IsEnabled(category, level);
            handlerIsValid = _enabled;
            _inner         = _enabled
                ? new DefaultInterpolatedStringHandler(literalLength, formattedCount)
                : default;
        }

        internal void AppendLiteral(string value)
        {
            if (_enabled)
                _inner.AppendLiteral(value);
        }

        internal void AppendFormatted<T>(T value)
        {
            if (_enabled)
                _inner.AppendFormatted(value);
        }

        internal void AppendFormatted<T>(T value, string? format)
        {
            if (_enabled)
                _inner.AppendFormatted(value, format);
        }

        internal void AppendFormatted<T>(T value, int alignment)
        {
            if (_enabled)
                _inner.AppendFormatted(value, alignment);
        }

        internal void AppendFormatted<T>(
            T       value,
            int     alignment,
            string? format
            )
        {
            if (_enabled)
                _inner.AppendFormatted(
                value,
                alignment,
                format
                );
        }

        internal void AppendFormatted(string? value)
        {
            if (_enabled)
                _inner.AppendFormatted(value);
        }

        internal void AppendFormatted(
            string? value,
            int     alignment,
            string? format = null
            )
        {
            if (_enabled)
                _inner.AppendFormatted(
                value,
                alignment,
                format
                );
        }

        internal void AppendFormatted(
            object? value,
            int     alignment = 0,
            string? format = null
            )
        {
            if (_enabled)
                _inner.AppendFormatted(
                value,
                alignment,
                format
                );
        }

        internal string ToStringAndClear()
            => _enabled ? _inner.ToStringAndClear() : string.Empty;
    }
}
