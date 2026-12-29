using System.Text;

using Xunit;

using TKingEngine.Infrastructure.Configuration.Sources;
using TKingEngine.Infrastructure.Text.Configuration;
using TKingEngine.Infrastructure.Text.Formats.TOML;

namespace TKingEngine.Tests.Infrastructure.Text.Formats.TOML;

public sealed class TomlConfigurationAdapterTests
{
    private static readonly ConfigurationSource Source =
        new("memory.toml");

    [Fact]
    public void ParsesPrimitiveTomlValuesWithTheirTypes()
    {
        ConfigurationDocument document = Parse(
            "Title = \"Game\"\n"
            + "Enabled = true\n"
            + "Count = 42\n"
            + "Ratio = 3.14\n"
        );

        Assert.Equal("Game", Scalar(document, "Title"));
        Assert.Equal(true, Scalar(document, "Enabled"));
        Assert.IsType<long>(Scalar(document, "Count"));
        Assert.Equal(42L, Scalar(document, "Count"));
        Assert.IsType<double>(Scalar(document, "Ratio"));
        Assert.Equal(3.14d, Scalar(document, "Ratio"));
    }

    [Fact]
    public void ParsesTablesNestedTablesArraysAndInlineTables()
    {
        ConfigurationDocument document = Parse(
            "[Window]\n"
            + "Title = \"Game\"\n"
            + "Width = 1920\n"
            + "Height = 1080\n\n"
            + "[Graphics.Rendering]\n"
            + "VSync = true\n\n"
            + "Values = [1, 2, 3]\n"
            + "Position = { X = 10, Y = 20 }\n"
        );

        var window = Assert.IsType<ConfigurationTable>(
            document.Root.Values["Window"]
        );
        Assert.Equal("Game", Scalar(window, "Title"));
        Assert.Equal(1920L, Scalar(window, "Width"));
        Assert.Equal(1080L, Scalar(window, "Height"));

        var graphics = Assert.IsType<ConfigurationTable>(
            document.Root.Values["Graphics"]
        );
        var rendering = Assert.IsType<ConfigurationTable>(
            graphics.Values["Rendering"]
        );
        Assert.Equal(true, Scalar(rendering, "VSync"));

        var values = Assert.IsType<ConfigurationArray>(
            rendering.Values["Values"]
        );
        Assert.Equal(3, values.Values.Count);
        Assert.Equal(1L, Scalar(values.Values[0]));
        Assert.Equal(2L, Scalar(values.Values[1]));
        Assert.Equal(3L, Scalar(values.Values[2]));

        var position = Assert.IsType<ConfigurationTable>(
            rendering.Values["Position"]
        );
        Assert.Equal(10L, Scalar(position, "X"));
        Assert.Equal(20L, Scalar(position, "Y"));
    }

    [Fact]
    public void RejectsTomlynSpecificDateTimeValues()
    {
        Assert.Throws<FormatException>(
            () => Parse("Timestamp = 1979-05-27T07:32:00Z\n")
        );
    }

    [Fact]
    public void WritesAndReadsBackEquivalentDocument()
    {
        var root = new ConfigurationTable(
            new Dictionary<string, ConfigurationValue>
            {
                ["Window"] = new ConfigurationTable(
                    new Dictionary<string, ConfigurationValue>
                    {
                        ["Title"] = new ConfigurationScalar("Game"),
                        ["Width"] = new ConfigurationScalar(1920L),
                        ["Modes"] = new ConfigurationArray(
                            new ConfigurationValue[]
                            {
                                new ConfigurationScalar("Windowed"),
                                new ConfigurationScalar("Fullscreen")
                            }
                        )
                    }
                ),
                ["Enabled"] = new ConfigurationScalar(true)
            }
        );
        var expected = new ConfigurationDocument(Source, root);

        string text = Write(expected);
        ConfigurationDocument actual = Parse(text);

        AssertEquivalent(expected.Root, actual.Root);
    }

    [Fact]
    public void RejectsInvalidToml()
    {
        Assert.Throws<FormatException>(
            () => Parse("[Window\nWidth = 1920\n")
        );
    }

    [Fact]
    public void RejectsNullScalarWhenWritingToml()
    {
        var document = new ConfigurationDocument(
            Source,
            new ConfigurationTable(
                new Dictionary<string, ConfigurationValue>
                {
                    ["Value"] = new ConfigurationScalar(null)
                }
            )
        );

        Assert.Throws<FormatException>(() => Write(document));
    }

    private static ConfigurationDocument Parse(string text)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));

        return new TomlConfigurationParser().Parse(Source, stream);
    }

    private static string Write(ConfigurationDocument document)
    {
        using var stream = new MemoryStream();
        new TomlConfigurationWriter().Write(document, stream);

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static object? Scalar(
        ConfigurationDocument document,
        string                key
    )
        => Scalar(document.Root.Values[key]);

    private static object? Scalar(
        ConfigurationTable table,
        string             key
    )
        => Scalar(table.Values[key]);

    private static object? Scalar(ConfigurationValue value)
        => Assert.IsType<ConfigurationScalar>(value).Value;

    private static void AssertEquivalent(
        ConfigurationValue expected,
        ConfigurationValue actual
    )
    {
        switch (expected)
        {
            case ConfigurationScalar expectedScalar:
                var actualScalar = Assert.IsType<ConfigurationScalar>(actual);
                Assert.Equal(expectedScalar.Value, actualScalar.Value);
                Assert.Equal(
                    expectedScalar.Value?.GetType(),
                    actualScalar.Value?.GetType()
                );
                return;

            case ConfigurationTable expectedTable:
                var actualTable = Assert.IsType<ConfigurationTable>(actual);
                Assert.Equal(
                    expectedTable.Values.Keys.OrderBy(key => key),
                    actualTable.Values.Keys.OrderBy(key => key)
                );
                foreach (string key in expectedTable.Values.Keys)
                    AssertEquivalent(expectedTable.Values[key], actualTable.Values[key]);
                return;

            case ConfigurationArray expectedArray:
                var actualArray = Assert.IsType<ConfigurationArray>(actual);
                Assert.Equal(expectedArray.Values.Count, actualArray.Values.Count);
                for (int index = 0; index < expectedArray.Values.Count; index++)
                    AssertEquivalent(expectedArray.Values[index], actualArray.Values[index]);
                return;

            default:
                throw new InvalidOperationException(
                    $"Unsupported test value '{expected.GetType().FullName}'."
                );
        }
    }
}
