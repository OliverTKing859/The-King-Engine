using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TKingEngine.Infrastructure.Configuration.Formats.Toml;
using TKingEngine.Infrastructure.Configuration.Models;
using TKingEngine.Infrastructure.Configuration.Parser;
using TKingEngine.Infrastructure.Configuration.Sources;

namespace TKingEngine.Infrastructure.Configuration.Loader
{
    /// <summary>
    /// Loads one or more configuration sources through a supplied parser.
    /// </summary>
    /// <remarks>
    /// The loader owns source access and parser orchestration only. It does not
    /// know whether a source represents Engine, Game, Config, or Settings data.
    /// </remarks>
    internal sealed class ConfigLoader
    {
        private readonly IConfigurationSourceReader sourceReader;

        public ConfigLoader()
            : this(new FileConfigurationSourceReader())
        {
        }

        public ConfigLoader(IConfigurationSourceReader sourceReader)
        {
            this.sourceReader = sourceReader
                ?? throw new ArgumentNullException(nameof(sourceReader));
        }

        /// <summary>Loads one source using TKE's standard TOML parser.</summary>
        public ConfigurationDocument Load(ConfigurationSource source)
            => Load(source, new TomlConfigurationParser());

        public ConfigurationDocument Load(
            ConfigurationSource source,
            IConfigurationParser parser)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(parser);

            using Stream content = sourceReader.OpenRead(source);
            return parser.Parse(source, content)
                ?? throw new InvalidOperationException(
                    "A configuration parser returned no document.");
        }

        public IReadOnlyList<ConfigurationDocument> LoadMany(
            IEnumerable<ConfigurationSource> sources,
            IConfigurationParser parser)
        {
            ArgumentNullException.ThrowIfNull(sources);
            ArgumentNullException.ThrowIfNull(parser);

            return sources
                .Select(source => Load(source, parser))
                .ToArray();
        }

        /// <summary>Loads multiple sources using TKE's standard TOML parser.</summary>
        public IReadOnlyList<ConfigurationDocument> LoadMany(
            IEnumerable<ConfigurationSource> sources)
            => LoadMany(sources, new TomlConfigurationParser());
    }
}
