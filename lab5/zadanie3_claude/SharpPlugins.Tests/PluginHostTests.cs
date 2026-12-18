using System.Globalization;
using Xunit;

namespace SharpPlugins.Tests;

public class PluginHostTests
{
    private static readonly IReadOnlyList<PluginInfo> Plugins =
        PluginInspector.FindPlugins(typeof(PluginHostTests).Assembly);

    private static CommandResult Run(string line) => PluginHost.Execute(Plugins, line);

    [Theory]
    [InlineData("calc add 2 3", "5")]
    [InlineData("calc scale 2.5 2", "5")]
    [InlineData("greet hello Ala", "Hello, Ala!")]
    [InlineData("greet repeat ab 3", "ababab")]
    [InlineData("  greet   ping ", "")]
    public void ExecutesCommands(string line, string expected)
    {
        var result = Run(line);

        Assert.True(result.IsSuccess);
        Assert.Equal(expected, result.Output);
    }

    [Fact]
    public void UsesInvariantCultureForOutput() =>
        Assert.Equal(Math.PI.ToString(CultureInfo.InvariantCulture), Run("calc pi").Output);

    [Theory]
    [InlineData("calc", "Usage: <plugin> <command> [arguments].")]
    [InlineData("foo add 1 2", "Unknown plugin: foo.")]
    [InlineData("calc foo", "Unknown command: foo.")]
    [InlineData("calc log x", "Unknown command: log.")]
    [InlineData("calc add 1", "Wrong number of arguments: expected 2, got 1.")]
    [InlineData("calc pi 1", "Wrong number of arguments: expected 0, got 1.")]
    [InlineData("calc add 1 x", "Invalid argument b: x.")]
    [InlineData("calc div 1 0", "Command failed: Attempted to divide by zero.")]
    public void ReportsErrors(string line, string expectedError)
    {
        var result = Run(line);

        Assert.False(result.IsSuccess);
        Assert.Equal(expectedError, result.Error);
    }
}
