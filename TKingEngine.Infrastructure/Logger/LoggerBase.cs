using TKingEngine.API.Infrastructure.Logger;
using TKingEngine.API.Infrastructure.Logger.Category;
using TKingEngine.API.Infrastructure.Logger.Level;

using TKingEngine.Infrastructure.Logger.Config;
using TKingEngine.Infrastructure.Logger.Extensions;

namespace TKingEngine.Infrastructure.Logger
{
    /// <summary>
    ///     Reusable abstract base for engine loggers.
    ///     Centralizes the standard filter rules (minimum level, debug switch, and
    ///     category-specific suppression) so that concrete loggers — console, file,
    ///     remote, or debug-window — only need to implement the output path.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The single <see cref="IsEnabled"/> override is the sole place where all
    ///         filter rules are evaluated. Both the interpolated string handlers and the
    ///         concrete log methods call through this path, ensuring consistent behavior.
    ///     </para>
    ///     <para>
    ///         Subclasses provide category-level disable overloads if they expose richer
    ///         configuration to callers; the base already stores those rules in
    ///         <see cref="Config"/>.
    ///     </para>
    /// </remarks>
    internal abstract class LoggerBase : ILogger
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIGURATION STORAGE
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Runtime configuration for this logger; holds level thresholds and all
        ///     category suppression rules.
        /// </summary>
        protected readonly LoggerConfig Config = new();

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIGURATION PROPERTIES
        // ════════════════════════════════════════════════════════════════════════════════
        public LogLevel MinimumLevel
        {
            get => Config.MinimumLevel;
            set => Config.MinimumLevel = value;
        }

        public bool IsEnableDebug
        {
            get => Config.IsEnableDebug;
            set => Config.IsEnableDebug = value;
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CENTRAL FILTER
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Returns <see langword="true"/> when a message at the given level and category
        ///     should be emitted.  Applies all three filter stages:
        ///     <list type="number">
        ///       <item>Debug global switch (<see cref="ILogger.IsEnableDebug"/>)</item>
        ///       <item>Minimum level threshold (<see cref="ILogger.MinimumLevel"/>)</item>
        ///       <item>Category-specific suppression rules</item>
        ///     </list>
        ///     Interpolated string handlers call this before evaluating any holes.
        ///     Concrete log methods call this before producing any output.
        /// </summary>
        public bool IsEnabled(LogCategory category, LogLevel level)
        {
            if (level == LogLevel.Debug && !Config.IsEnableDebug)
                return false;

            if (level < Config.MinimumLevel)
                return false;

            return !IsBlocked(category.ToCategoryString(), level);
        }

        /// <summary>
        ///     Returns <see langword="true"/> when Trace-level messages will be emitted.
        /// </summary>
        public bool IsTraceEnabled(LogCategory category) => IsEnabled(category, LogLevel.Trace);

        /// <summary>
        ///     Returns <see langword="true"/> when Debug-level messages will be emitted.
        /// </summary>
        public bool IsDebugEnabled(LogCategory category) => IsEnabled(category, LogLevel.Debug);

        // ════════════════════════════════════════════════════════════════════════════════
        // CATEGORY RULES
        // ════════════════════════════════════════════════════════════════════════════════
        public void EnableCategory(string category)
            => Config.DisabledRules.Remove((category.ToUpperInvariant(), null));

        public void DisableCategory(string category)
            => Config.DisabledRules.Add((category.ToUpperInvariant(), null));

        public void Enable(string category, LogLevel level)
            => Config.DisabledRules.Remove((category.ToUpperInvariant(), level));

        public void Disable(string category, LogLevel level)
            => Config.DisabledRules.Add((category.ToUpperInvariant(), level));

        // ════════════════════════════════════════════════════════════════════════════════
        // ADDITIONAL CATEGORY OVERLOADS
        // ════════════════════════════════════════════════════════════════════════════════
        // ═══ Not on ILogger; available to callers with the concrete type.
        /// <summary>Suppresses messages for <paramref name="category"/> at a specific level.</summary>
        public void DisableCategory(string category, LogLevel level)
            => Config.DisabledRules.Add((category.ToUpperInvariant(), level));

        /// <summary>Re-enables messages for <paramref name="category"/> at a specific level.</summary>
        public void EnableCategory(string category, LogLevel level)
            => Config.DisabledRules.Remove((category.ToUpperInvariant(), level));

        // ════════════════════════════════════════════════════════════════════════════════
        // ABSTRACT OUTPUT
        // ════════════════════════════════════════════════════════════════════════════════
        // ═══ Implemented by concrete loggers.
        public abstract void Trace(
            LogCategory category,
            string      context,
            string      message
            );
        public abstract void Debug(
            LogCategory category,
            string      context,
            string      message
            );
        public abstract void Info(
            LogCategory category,
            string      context,
            string      message
            );
        public abstract void Warn(
            LogCategory category,
            string      context,
            string      message
            );
        public abstract void Error(
            LogCategory category,
            string      context,
            string      message
            );
        public abstract void Error(
            LogCategory category,
            string      context,
            string      message,
            Exception   ex
            );
        public abstract void Fatal(
            LogCategory category,
            string      context,
            string      message
            );
        public abstract void Fatal(
            LogCategory category,
            string      context,
            string      message,
            Exception   ex
            );

        // ════════════════════════════════════════════════════════════════════════════════
        // PRIVATE FILTER HELPERS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     Checks whether <paramref name="category"/> (or any of its parent segments)
        ///     is currently suppressed for the given <paramref name="level"/>.
        /// </summary>
        private bool IsBlocked(string category, LogLevel level)
        {
            category = category.ToUpperInvariant();

            // ═══ Exact category rule
            if (Config.DisabledRules.Contains((category, null)) ||
                Config.DisabledRules.Contains((category, level)))
                return true;

            // ═══ Walk up the category hierarchy (e.g. "VULKAN:RENDERER" → "VULKAN")
            int separator = category.IndexOf(':');
            while (separator >= 0)
            {
                string parentCategory = category[..separator];
                if (Config.DisabledRules.Contains((parentCategory, null)) ||
                    Config.DisabledRules.Contains((parentCategory, level)))
                    return true;

                separator = category.IndexOf(':', separator + 1);
            }

            return false;
        }
    }
}
