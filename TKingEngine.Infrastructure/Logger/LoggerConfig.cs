using System.Collections.Generic;
using TKingEngine.Abstractions.Infrastructure.Logger;

namespace TKingEngine.Infrastructure.Logger
{
    /// <summary>
    ///     📦 <b>Configuration container</b> storing runtime logging settings,
    ///     severity thresholds, and suppression rules used by logging implementations.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Stores threshold preferences and rule sets evaluated by concrete logging implementations such as <see cref="ConsoleLogger"/>.
    ///     </para>
    ///     <para>
    ///         🧱 <i>Related classes:</i>
    ///         <seealso cref="ConsoleLogger"/>
    ///         <seealso cref="LogLevel"/>
    ///     </para>
    /// </remarks>
    public sealed class LoggerConfig
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // GLOBAL SETTINGS
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>🔼 <i>Global switch enabling or suppressing debug-level log processing.</i></summary>
        public bool IsEnableDebug { get; set; } = true;

        /// <summary>🎚️ <i>Minimum severity level required for log entries to be emitted.</i></summary>
        public LogLevel MinimumLevel { get; set; } = LogLevel.Debug;

        // ════════════════════════════════════════════════════════════════════════════════
        // FILTERING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>📜 <i>Set of log categories completely suppressed from output.</i></summary>
        public HashSet<string> DisabledCategories { get; } = new();

        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>
        ///     📜 <i>Set of specific category and log severity suppression rules.</i>
        /// </summary>
        /// <remarks>
        ///     If <c>level</c> is <c>null</c>, output for the entire category is suppressed regardless of severity.
        /// </remarks>
        public HashSet<(string Category, LogLevel? level)> DisabledRules { get; } = new();
    }
}
