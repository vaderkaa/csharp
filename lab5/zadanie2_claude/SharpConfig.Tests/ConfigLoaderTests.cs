using Xunit;

namespace SharpConfig.Tests;

public class ConfigLoaderTests
{
    public class Sample : SharpConfigBase
    {
        [Setting("name")] public string Name { get; set; } = "default";
        [Setting("count")] public int Count { get; set; }
        [Setting("flag")] public bool Flag { get; set; }

        [Rule(2, "Name is empty.")] public bool HasName() => Name.Length > 0;
        [Rule(1, "Count is negative.")] public bool IsCountValid() => Count >= 0;
    }

    [Fact]
    public void LoadsValues()
    {
        var result = ConfigLoader.Load<Sample>(["# comment", "", " name = a=b ", "count=5", "flag=true"]);

        Assert.True(result.IsSuccess);
        Assert.Equal("a=b", result.Config!.Name);
        Assert.Equal(5, result.Config.Count);
        Assert.True(result.Config.Flag);
    }

    [Fact]
    public void MissingKeyKeepsInitialValue() =>
        Assert.Equal("default", ConfigLoader.Load<Sample>([]).Config!.Name);

    [Fact]
    public void CollectsParsingErrors()
    {
        var result = ConfigLoader.Load<Sample>(["oops", "size=1", "count=abc"]);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Config);
        Assert.Equal(
            ["Invalid line: oops.", "Unknown key: size.", "Invalid value for key count: abc."],
            result.Errors);
    }

    [Fact]
    public void ReportsBrokenRulesInOrder()
    {
        var result = ConfigLoader.Load<Sample>(["name=", "count=-1"]);

        Assert.Equal(["Count is negative.", "Name is empty."], result.Errors);
    }
}
