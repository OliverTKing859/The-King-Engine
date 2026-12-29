using Xunit;

using TKingEngine.Infrastructure.Configuration.Sources;
using TKingEngine.Infrastructure.Text.Configuration;
using TKingEngine.Infrastructure.Text.Formats.TOML;

namespace TKingEngine.Tests.Infrastructure.Text.Configuration;

public sealed class ConfigurationDocumentFileWriterTests : IDisposable
{
    private readonly string _rootPath = Path.Combine(
        Path.GetTempPath(),
        "TKingEngine.ConfigurationDocumentWriter.Tests",
        Guid.NewGuid().ToString("N")
    );

    [Fact]
    public void WritesAConfigurationDocumentAtomicallyThroughTheFormatWriter()
    {
        var source = new ConfigurationSource(
            Path.Combine(
                _rootPath,
                "nested",
                "Game.toml"
            )
        );
        var document = new ConfigurationDocument(
            source,
            new ConfigurationTable(
                new Dictionary<string, ConfigurationValue>
                {
                    ["Graphics"] = new ConfigurationTable(
                        new Dictionary<string, ConfigurationValue>
                        {
                            ["VSync"] = new ConfigurationScalar(false)
                        }
                    )
                }
            )
        );

        new ConfigurationDocumentFileWriter().WriteToFile(
            document,
            source,
            new TomlConfigurationWriter()
        );

        Assert.True(File.Exists(source.Path));
        Assert.False(File.Exists(source.Path + ".tmp"));
        Assert.Contains("VSync = false", File.ReadAllText(source.Path));
    }

    public void Dispose()
    {
        if (Directory.Exists(_rootPath))
            Directory.Delete(_rootPath, recursive: true);
    }
}
