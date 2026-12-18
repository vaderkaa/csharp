using System.Reflection;
using System.Runtime.Loader;

namespace SharpPlugins;

public record CommandInfo(string Name, string? Help, MethodInfo Method);

public record PluginInfo(
    string Name, string? Description, int Priority, Type Type, IReadOnlyList<CommandInfo> Commands);

public record CommandResult(bool IsSuccess, string Output, string? Error)
{
    public static CommandResult Ok(string output) => new(true, output, null);
    public static CommandResult Fail(string error) => new(false, "", error);
}

public sealed class LoadedPack(
    AssemblyLoadContext context,
    Assembly assembly,
    string author,
    string? website,
    string? readme,
    IReadOnlyList<PluginInfo> plugins) : IDisposable
{
    public Assembly Assembly { get; } = assembly;
    public string Author { get; } = author;
    public string? Website { get; } = website;
    public string? Readme { get; } = readme;
    public IReadOnlyList<PluginInfo> Plugins { get; } = plugins;

    public void Dispose() => context.Unload();
}
