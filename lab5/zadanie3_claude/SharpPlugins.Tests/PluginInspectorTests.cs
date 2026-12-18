using Xunit;

namespace SharpPlugins.Tests;

// Przykładowe wtyczki używane także przez PluginHostTests.
[Plugin("calc", Priority = 5, Description = "Calculator")]
public class Calculator
{
    [Command("add", Help = "Adds two numbers.")]
    public int Add(int a, int b) => a + b;

    [Command("div")]
    public int Divide(int a, int b) => a / b;

    [Command("scale")]
    public double Scale(double value, double factor) => value * factor;

    [Command("pi")]
    public double Pi() => Math.PI;

    [Command("log")]
    public void Log(object value) { }

    [Command("out")]
    public void Out(out int value) => value = 0;

    [Command("static")]
    public static int StaticCommand() => 1;

    [Command("hidden")]
    private int Hidden() => 1;

    public int NotACommand() => 1;
}

[Plugin("greet", Priority = 5)]
public class Greeter
{
    [Command("hello")]
    public string Hello(string name) => $"Hello, {name}!";

    [Command("repeat")]
    public string Repeat(string text, int times) => string.Concat(Enumerable.Repeat(text, times));

    [Command("ping")]
    public void Ping() { }
}

[Plugin("alpha")]
public class Alpha;

[Plugin("low", Priority = -1)]
public class LowPriority;

[Plugin("noctor")]
public class NoDefaultConstructor(int value)
{
    public int Value { get; } = value;
}

[Plugin("abstract")]
public abstract class AbstractPlugin;

[Plugin("private")]
internal class InternalPlugin;

public class NotAPlugin
{
    [Command("x")]
    public void X() { }
}

public class PluginInspectorTests
{
    private static readonly System.Reflection.Assembly TestAssembly = typeof(PluginInspectorTests).Assembly;

    [Fact]
    public void FindPluginsReturnsOnlyValidPluginsInOrder()
    {
        var plugins = PluginInspector.FindPlugins(TestAssembly);

        Assert.Equal(new[] { "calc", "greet", "alpha", "low" }, plugins.Select(p => p.Name).ToArray());
    }

    [Fact]
    public void FindPluginsFillsPluginData()
    {
        var calc = PluginInspector.FindPlugins(TestAssembly).First(p => p.Name == "calc");

        Assert.Equal(typeof(Calculator), calc.Type);
        Assert.Equal("Calculator", calc.Description);
        Assert.Equal(5, calc.Priority);
        Assert.Equal(new[] { "add", "div", "pi", "scale" }, calc.Commands.Select(c => c.Name).ToArray());
    }

    [Fact]
    public void FindCommandsSkipsUnsupportedMethods() =>
        Assert.Equal(
            new[] { "add", "div", "pi", "scale" },
            PluginInspector.FindCommands(typeof(Calculator)).Select(c => c.Name).ToArray());

    [Fact]
    public void FindCommandsFillsCommandData()
    {
        var add = PluginInspector.FindCommands(typeof(Calculator)).First(c => c.Name == "add");

        Assert.Equal("Adds two numbers.", add.Help);
        Assert.Equal(nameof(Calculator.Add), add.Method.Name);
    }

    [Fact]
    public void FindCommandsReturnsEmptyForTypeWithoutCommands() =>
        Assert.Empty(PluginInspector.FindCommands(typeof(Alpha)));
}
