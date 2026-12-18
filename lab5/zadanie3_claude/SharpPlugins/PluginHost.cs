using System.Globalization;
using System.Reflection;
using System.Xml.Linq;

namespace SharpPlugins;

public static class PluginHost
{
    public static CommandResult Execute(IEnumerable<PluginInfo> plugins, string commandLine)
    {
        string[] commands = commandLine.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        if (commands.Length < 2)
            return CommandResult.Fail("Usage: <plugin> <command> [arguments].");
        
        string pluginName = commands[0];
        string commandName = commands[1];

        PluginInfo? plugin = null;
        foreach (PluginInfo p in plugins)
        {
            if (p.Name == pluginName)
            {
                plugin = p;
                break;
            }
        }
        if (plugin == null)
            return CommandResult.Fail($"Unknown plugin: {pluginName}.");

        CommandInfo? command = null;
        foreach (CommandInfo c in plugin.Commands)
        {
            if (c.Name == commandName)
            {
                command = c;
                break;
            }
        }
        if (command is null)
            return CommandResult.Fail($"Unknown command: {commandName}.");

        // sprawdzenie liczby argumentow
        ParameterInfo[] parameters = command.Method.GetParameters();
        int providedCount = commands.Length - 2;

        if (providedCount != parameters.Length)
            return CommandResult.Fail($"Wrong number of arguments: expected {parameters.Length}, got {providedCount}.");

        object?[] args = new object?[parameters.Length]; // tablica sparsowanych juz argumentow

        for (int i = 0; i < parameters.Length; i++)
        {
            ParameterInfo param = parameters[i];
            string rawValue = commands[i + 2];

            if (param.ParameterType == typeof(string))
            {
                args[i] = rawValue;
                continue;
            }

            if (!TryParseArgument(param.ParameterType, rawValue, out object? parsed))
            {
                return CommandResult.Fail($"Invalid argument {param.Name}: {rawValue}.");
            }

            args[i] = parsed;
        }

        // tworzymy instancje wtyczki i wywolujemy metode
        object? instance = Activator.CreateInstance(plugin.Type);

        object? result;
        try
        {
            result = command.Method.Invoke(instance, args);
        }
        catch (TargetInvocationException ex)
        {
            string message = ex.InnerException?.Message ?? ex.Message;
            return CommandResult.Fail($"Command failed: {message}");
        }

        // formatujemy wynik do tekstu z InvariantCulture
        if (command.Method.ReturnType == typeof(void) || result is null)
        {
            return CommandResult.Ok("");
        }

        string output = Convert.ToString(result, CultureInfo.InvariantCulture) ?? "";
        return CommandResult.Ok(output);
    }

    private static bool TryParseArgument(Type targetType, string value, out object? parsed)
    {
        parsed = null;

        // szukamy statycznej metody: bool TryParse(string, IFormatProvider, out T), ktora przyjmuje
        // tekst do sparsowania, format i out wynik
        MethodInfo? tryParse = targetType.GetMethod(
            "TryParse",
            BindingFlags.Public | BindingFlags.Static,
            [typeof(string), typeof(IFormatProvider), targetType.MakeByRefType()]);

        if (tryParse is null) // nie ma takiej metody Parse dla tego typu
        {
            return false;
        }

        object?[] invokeArgs = [value, CultureInfo.InvariantCulture, null]; // trzeba to spakowac w nawiasy
        bool success = (bool)tryParse.Invoke(null, invokeArgs)!;

        if (success)
        {
            parsed = invokeArgs[2];
        }

        return success;
    }
}
