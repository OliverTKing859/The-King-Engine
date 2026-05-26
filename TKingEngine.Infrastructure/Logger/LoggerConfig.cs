using System.Collections.Generic;
using TKingEngine.Abstractions.Engine.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Logger
{
    /// <summary>
    ///     Configuration container that defines runtime behavior of the engine logger.
    /// </summary>
    /// <remarks>
    ///     Controls global logging settings such as minimum severity level,
    ///     debug output, and category-based filtering rules.
    ///     
    ///     This configuration is typically owned by the engine bootstrap layer
    ///     and passed into the concrete logger implementation.
    /// </remarks>
    public sealed class LoggerConfig
    {
        // ════════════════════════════════════════════════════════════
        // GLOBAL SETTINGS
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Enables or disables debug-level logging globally.
        /// </summary>
        public bool IsEnableDebug { get; set; } = true;

        /// <summary>
        ///     Minimum severity level required for a log entry to be processed.
        /// </summary>
        public LogLevel MinimumLevel { get; set; } = LogLevel.Debug;

        // ════════════════════════════════════════════════════════════
        // FILTERING
        // ════════════════════════════════════════════════════════════
        /// <summary>
        ///     Set of categories that are completely disabled from logging output.
        /// </summary>
        public HashSet<string> DisabledCategories { get; } = new();

        /// <summary>
        ///     Set of specific category + log level rules that are suppressed.
        /// </summary>
        /// <remarks>
        ///     If <c>LogLevel</c> is null, the entire category rule is disabled.
        ///     Otherwise only the specified level is filtered out.
        /// </remarks>
        public HashSet<(string Category, LogLevel? level)> DisabledRules { get; } = new();
    }
}
