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
        /// <summary>
        ///     👋 Converts a <see cref="LogCategory"/> value into the
        ///     normalized uppercase category identifier used by the logging system.
        /// </summary>
        /// <param name="category">📑 <i>Log category enum value to convert.</i></param>
        /// <returns>Upper-case string representation of the target category.</returns>
        public static string ToCategoryString(this LogCategory category)
        {
            return category.ToString().ToUpper();
        }
    }
}
