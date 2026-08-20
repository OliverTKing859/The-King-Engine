using System.Collections.Frozen;
using System.Collections.Generic;

namespace TKingEngine.Infrastructure.Input.Backend.Converter.Helper
{
    /// <summary>
    ///     🏗️ Provides shared construction logic for immutable converter lookup tables.
    /// </summary>
    internal class ConverterBuilder
    {
        /// <summary>
        ///     🧱 Builds a frozen dictionary from the supplied conversion mappings.
        /// </summary>
        /// <typeparam name="TSource">
        ///     🔑 The source type used as the lookup key.
        /// </typeparam>
        /// <typeparam name="TTarget">
        ///     🎯 The target type produced by the conversion.
        /// </typeparam>
        /// <param name="mappings">
        ///     🗺️ The source-to-target conversion mappings.
        /// </param>
        /// <returns>
        ///     📦 A frozen dictionary containing the supplied conversion mappings.
        /// </returns>
        internal static FrozenDictionary<TSource, TTarget> Build<TSource, TTarget>(
            IEnumerable<(TSource Key, TTarget Value)> mappings)
            where TSource : notnull
        {
            var dictionary = new Dictionary<TSource, TTarget>();

            foreach (var (key, value) in mappings)
                dictionary[key] = value;

            return dictionary.ToFrozenDictionary();
        }
    }
}
