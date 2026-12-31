using TKingEngine.Infrastructure.Configuration.Sources;
using TKingEngine.Infrastructure.Text.Configuration;
using TKingEngine.Infrastructure.Text.Formats.TOML;

namespace TKingEngine.Infrastructure.Configuration.Loader
{
    /// <summary>
    /// Loads one or more configuration sources through a supplied parser.
    /// </summary>
    /// <remarks>
    /// The loader owns source access and parser orchestration only. It does not
    /// know whether a source represents Engine, Game, Config, or Settings data.
    /// </remarks>
    public sealed class ConfigLoader
    {
        // ════════════════════════════════════════════════════════════════════════════════
        // FIELDS
        // ════════════════════════════════════════════════════════════════════════════════
        private readonly IConfigurationSourceReader _sourceReader;

        // ════════════════════════════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ════════════════════════════════════════════════════════════════════════════════
        public ConfigLoader() : this(new FileConfigurationSourceReader())
        {
        }

        public ConfigLoader(IConfigurationSourceReader sourceReader)
        {
            this._sourceReader = sourceReader ?? throw new ArgumentNullException(nameof(sourceReader));
        }

        // ════════════════════════════════════════════════════════════════════════════════
        // CONFIGURATION DOCUMENT LOADING
        // ════════════════════════════════════════════════════════════════════════════════
        /// <summary>Loads one source using TKE's standard TOML parser.</summary>
        public ConfigurationDocument Load(ConfigurationSource source)
            => Load(source, new TomlConfigurationParser());

        public ConfigurationDocument Load(
            ConfigurationSource  source,
            IConfigurationParser parser
            )
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(parser);

            using Stream content = _sourceReader.OpenRead(source);

            return parser.Parse(source, content) ?? throw new InvalidOperationException(
                "A configuration parser returned no document."
                );
        }
    }
}
