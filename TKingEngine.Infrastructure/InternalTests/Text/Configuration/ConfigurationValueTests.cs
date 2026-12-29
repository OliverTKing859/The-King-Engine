using Xunit;

using TKingEngine.Infrastructure.Configuration.Sources;
using TKingEngine.Infrastructure.Text.Configuration;

namespace TKingEngine.Tests.Infrastructure.Text.Configuration;

public sealed class ConfigurationValueTests
{
    [Fact]
    public void SupportsPrimitiveValuesWithoutChangingTheirTypes()
    {
        var values = new ConfigurationValue[]
        {
            new ConfigurationScalar(null),
            new ConfigurationScalar("Game"),
            new ConfigurationScalar(true),
            new ConfigurationScalar(42),
            new ConfigurationScalar(3.14f)
        };

        Assert.Null(((ConfigurationScalar)values[0]).Value);
        Assert.IsType<string>(((ConfigurationScalar)values[1]).Value);
        Assert.IsType<bool>(((ConfigurationScalar)values[2]).Value);
        Assert.IsType<int>(((ConfigurationScalar)values[3]).Value);
        Assert.IsType<float>(((ConfigurationScalar)values[4]).Value);
    }

    [Fact]
    public void RejectsUnsupportedScalarTypes()
    {
        Assert.Throws<ArgumentException>(
            () => new ConfigurationScalar(new object())
        );
    }

    [Fact]
    public void SupportsNestedObjectsAndArrays()
    {
        var nested = new ConfigurationTable(
            new Dictionary<string, ConfigurationValue>
            {
                ["Modes"] = new ConfigurationArray(
                    new ConfigurationValue[]
                    {
                        new ConfigurationScalar("Windowed"),
                        new ConfigurationTable(
                            new Dictionary<string, ConfigurationValue>
                            {
                                ["Width"] = new ConfigurationScalar(1920)
                            }
                        )
                    }
                )
            }
        );

        var modes = Assert.IsType<ConfigurationArray>(nested.Values["Modes"]);
        Assert.Equal(2, modes.Values.Count);
        Assert.Equal("Windowed", Assert.IsType<ConfigurationScalar>(modes.Values[0]).Value);

        var modeObject = Assert.IsType<ConfigurationTable>(modes.Values[1]);
        Assert.Equal(1920, Assert.IsType<ConfigurationScalar>(modeObject.Values["Width"]).Value);
    }

    [Fact]
    public void CopiesTableAndArrayCollections()
    {
        var sourceValues = new Dictionary<string, ConfigurationValue>
        {
            ["Enabled"] = new ConfigurationScalar(true)
        };
        var sourceArray = new List<ConfigurationValue>
        {
            new ConfigurationScalar(1)
        };

        var table = new ConfigurationTable(sourceValues);
        var array = new ConfigurationArray(sourceArray);

        sourceValues["Enabled"] = new ConfigurationScalar(false);
        sourceArray.Add(new ConfigurationScalar(2));

        Assert.True(Assert.IsType<ConfigurationScalar>(table.Values["Enabled"]).Value is true);
        Assert.Single(array.Values);
    }

    [Fact]
    public void DocumentContainsOnlyNeutralRootDataAndSourceMetadata()
    {
        var root = new ConfigurationTable(
            new Dictionary<string, ConfigurationValue>
            {
                ["Window"] = new ConfigurationTable(
                    new Dictionary<string, ConfigurationValue>
                    {
                        ["Title"] = new ConfigurationScalar("Game")
                    }
                )
            }
        );

        var document = new ConfigurationDocument(
            new ConfigurationSource("config.example"),
            root
        );

        Assert.EndsWith("config.example", document.Source.Path);
        Assert.IsType<ConfigurationTable>(document.Root.Values["Window"]);
    }
}
