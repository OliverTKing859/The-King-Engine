using System.Collections.Generic;
using System.Linq;
using TKingEngine.Infrastructure.Configuration.Models;
using TKingEngine.Composition.Configuration.Registration;

namespace TKingEngine.Composition.Configuration.Results
{
    /// <summary>Result of loading the configuration sources for one runtime.</summary>
    internal sealed class ConfigurationLoadResult
    {
        private readonly IReadOnlyList<LoadedConfigurationSource> sources;

        public ConfigurationLoadResult(IEnumerable<LoadedConfigurationSource> sources)
        {
            ArgumentNullException.ThrowIfNull(sources);
            this.sources = sources.ToArray();
        }

        public IReadOnlyList<LoadedConfigurationSource> Sources => sources;

        public ConfigurationDocument? Get(
            ConfigurationOwner owner,
            ConfigurationKind kind)
            => sources.FirstOrDefault(source =>
                source.Registration.Owner == owner &&
                source.Registration.Kind == kind)?.Document;
    }

    internal sealed record LoadedConfigurationSource(
        ConfigurationFileRegistration Registration,
        ConfigurationDocument Document);
}
