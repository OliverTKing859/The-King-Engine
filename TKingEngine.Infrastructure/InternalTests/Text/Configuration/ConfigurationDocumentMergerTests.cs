using Xunit;

using TKingEngine.Infrastructure.Configuration.Sources;
using TKingEngine.Infrastructure.Text.Configuration;

namespace TKingEngine.Tests.Infrastructure.Text.Configuration;

public sealed class ConfigurationDocumentMergerTests
{
    private static readonly ConfigurationSource EngineSource =
        new("Engine.toml");

    private static readonly ConfigurationSource GameSource =
        new("Game.toml");

    [Fact]
    public void GameValuesOverrideEngineValuesWithoutReplacingTheWholeTable()
    {
        ConfigurationDocument engine = Document(
            EngineSource,
            new Dictionary<string, ConfigurationValue>
            {
                ["Window"] = Table(
                    ("Title", Scalar("Engine Default")),
                    ("Width", Scalar(1920L)),
                    ("Height", Scalar(1080L))
                )
            }
        );
        ConfigurationDocument game = Document(
            GameSource,
            new Dictionary<string, ConfigurationValue>
            {
                ["Window"] = Table(("Title", Scalar("My Game")))
            }
        );

        ConfigurationDocument merged =
            ConfigurationDocumentMerger.Merge(engine, game)!;
        var window = Assert.IsType<ConfigurationTable>(
            merged.Root.Values["Window"]
        );

        Assert.Equal("My Game", Value(window, "Title"));
        Assert.Equal(1920L, Value(window, "Width"));
        Assert.Equal(1080L, Value(window, "Height"));
        Assert.Equal(GameSource.Path, merged.Source.Path);
    }

    [Fact]
    public void NestedTablesMergeRecursively()
    {
        ConfigurationDocument engine = Document(
            EngineSource,
            new Dictionary<string, ConfigurationValue>
            {
                ["Graphics"] = Table(
                    ("Rendering", Table(("VSync", Scalar(true))))
                )
            }
        );
        ConfigurationDocument game = Document(
            GameSource,
            new Dictionary<string, ConfigurationValue>
            {
                ["Graphics"] = Table(
                    ("Rendering", Table(("MSAA", Scalar(4L))))
                )
            }
        );

        ConfigurationDocument merged =
            ConfigurationDocumentMerger.Merge(engine, game)!;
        var rendering = Assert.IsType<ConfigurationTable>(
            Assert.IsType<ConfigurationTable>(merged.Root.Values["Graphics"])
                .Values["Rendering"]
        );

        Assert.Equal(true, Value(rendering, "VSync"));
        Assert.Equal(4L, Value(rendering, "MSAA"));
    }

    [Fact]
    public void GameArraysReplaceEngineArrays()
    {
        ConfigurationDocument engine = Document(
            EngineSource,
            new Dictionary<string, ConfigurationValue>
            {
                ["Values"] = new ConfigurationArray(
                    new ConfigurationValue[] { Scalar(1L), Scalar(2L) }
                )
            }
        );
        ConfigurationDocument game = Document(
            GameSource,
            new Dictionary<string, ConfigurationValue>
            {
                ["Values"] = new ConfigurationArray(
                    new ConfigurationValue[] { Scalar(3L) }
                )
            }
        );

        ConfigurationDocument merged =
            ConfigurationDocumentMerger.Merge(engine, game)!;
        var values = Assert.IsType<ConfigurationArray>(
            merged.Root.Values["Values"]
        );

        Assert.Single(values.Values);
        Assert.Equal(3L, Assert.IsType<ConfigurationScalar>(values.Values[0]).Value);
    }

    [Fact]
    public void MissingSourcesDoNotCreateSyntheticValues()
    {
        Assert.Null(ConfigurationDocumentMerger.Merge(null, null));
        ConfigurationDocument game = Document(GameSource, new Dictionary<string, ConfigurationValue>());
        Assert.Same(game, ConfigurationDocumentMerger.Merge(null, game));
    }

    private static ConfigurationDocument Document(
        ConfigurationSource                             source,
        IReadOnlyDictionary<string, ConfigurationValue> values
    )
        => new(source, new ConfigurationTable(values));

    private static ConfigurationTable Table(
        params (string Key, ConfigurationValue Value)[] values
    )
        => new(values.ToDictionary(item => item.Key, item => item.Value));

    private static ConfigurationScalar Scalar(object? value)
        => new(value);

    private static object? Value(ConfigurationTable table, string key)
        => Assert.IsType<ConfigurationScalar>(table.Values[key]).Value;
}
