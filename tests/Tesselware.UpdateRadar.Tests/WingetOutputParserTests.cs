using Tesselware.UpdateRadar.Core.Parsing;
using Xunit;

namespace Tesselware.UpdateRadar.Tests;

public sealed class WingetOutputParserTests
{
    [Fact]
    public void ParsesRowsWithSpacedApplicationNames()
    {
        const string output = """
            Имя                    ИД                        Версия  Доступно Источник
            --------------------------------------------------------------------------
            Antigravity 2.42.0     Google.Antigravity        2.42.0  2.43.1   winget
            Python 3.15.2 (64-bit)  Python.Python.3.15        3.15.2  3.15.3   winget
            Доступны обновления: 2.
            """;

        var result = WingetOutputParser.Parse(output);

        Assert.Equal(2, result.Count);
        Assert.Equal("Antigravity 2.42.0", result[0].Name);
        Assert.Equal("Google.Antigravity", result[0].Id);
        Assert.Equal("2.43.1", result[0].AvailableVersion);
        Assert.Equal("Python 3.15.2 (64-bit)", result[1].Name);
    }

    [Fact]
    public void IgnoresHeadersAndSummaryLines()
    {
        var result = WingetOutputParser.Parse("Имя ИД Версия Доступно Источник\n----\nДоступны обновления: 0.");

        Assert.Empty(result);
    }

    [Fact]
    public void KeepsUnknownVersionAsDisplayed()
    {
        const string output = "OpenAL                 CreativeTechnology.OpenAL Unknown 1.1      winget";

        var result = WingetOutputParser.Parse(output);

        Assert.Single(result);
        Assert.Equal("Unknown", result[0].InstalledVersion);
        Assert.Equal("1.1", result[0].AvailableVersion);
    }

    [Fact]
    public void ParsesTheRussianFixtureFromDisk()
    {
        var fixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "winget-upgrade-ru.txt");
        var output = File.ReadAllText(fixturePath);

        var result = WingetOutputParser.Parse(output);

        Assert.Equal(3, result.Count);
        Assert.Equal("CreativeTechnology.OpenAL", result[2].Id);
    }
}
