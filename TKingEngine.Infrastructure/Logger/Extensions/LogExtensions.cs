using System;
using System.Collections.Frozen;
using System.Linq;
using TKingEngine.API.Infrastructure.Logger.Category;

namespace TKingEngine.Infrastructure.Logger.Extensions
{
    /// <summary>
    ///     👋 <b>Extension helper</b> providing standardized conversions for logging-related enumerations.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Standardizes logging string conversions across infrastructure components, ensuring uppercase category output.
    ///     </para>
    /// </remarks>
    internal static class LogExtensions
    {
        /// <summary>Pre-computed uppercase category strings keyed by <see cref="LogCategory"/> value.</summary>
        private static readonly FrozenDictionary<LogCategory, string> _categoryStrings =
            Enum.GetValues<LogCategory>()
                .ToFrozenDictionary(c => c, c => c.ToString().ToUpperInvariant());

        /// <summary>
        ///     👋 Converts a <see cref="LogCategory"/> value into the
        ///     normalized uppercase category identifier used by the logging system.
        ///     Result is cached — no allocation after startup.
        /// </summary>
        /// <param name="category">📑 <i>Log category enum value to convert.</i></param>
        /// <returns>Upper-case string representation of the target category.</returns>
        public static string ToCategoryString(this LogCategory category)
            => _categoryStrings.TryGetValue(category, out string? cached)
                ? cached
                : category.ToString().ToUpperInvariant();
    }
}
