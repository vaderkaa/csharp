using System.Reflection;

namespace SharpArgs;

/// <summary>
/// A parser for command-line arguments that populates an options model.
/// </summary>
/// <typeparam name="T">The type of the options model, which must inherit from <see cref="SharpOptions"/>.</typeparam>
public class SharpParser<T>
    where T : SharpOptions, new()
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SharpParser{T}"/> class.
    /// </summary>
    public SharpParser()
    {
    }

    /// <summary>
    /// Parses the command-line arguments and populates a new instance of the options model.
    /// </summary>
    /// <param name="args">The command-line arguments to parse.</param>
    /// <returns>A <see cref="ParseResult{T}"/> containing the populated options object and any errors.</returns>
    public ParseResult<T> Parse(string[] args)
    {
        // bierze args = ["-v", "--all"]
        // tworzy nowy obiekt klasy np. MyOptions (dziedziczacy po SharpOptions)
        // przestawia w nim wartosci wlasciwosci i zwraca gotowy obiekt klasy ParseResult<T>
        List<string> exceptions = new List<string>();

        T instance = Activator.CreateInstance<T>();

        PropertyInfo[] properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);

        var shortFlags = new Dictionary<char, PropertyInfo>();
        var longFlags = new Dictionary<string, PropertyInfo>();

        foreach (var property in properties)
        {
            FlagAttribute? attribute = property.GetCustomAttribute<FlagAttribute>();
            if (attribute is null)
                continue;

            shortFlags[attribute.Short] = property;
            if(!string.IsNullOrEmpty(attribute.Long))
                longFlags[attribute.Long] = property;
        }

        foreach(var arg in args)
        {
            if(arg.StartsWith('-') && arg.Length == 2)
            {
                shortFlags.TryGetValue(arg[1], out var prop);
                if(prop is not null)
                    prop.SetValue(instance, true);
                else
                    exceptions.Add($"Unknown option: {arg}.");
            }
            else if(arg.StartsWith("--"))
            {
                longFlags.TryGetValue(arg.Substring(2), out var prop);
                if (prop is not null)
                    prop.SetValue(instance, true);
                else
                    exceptions.Add($"Unknown option: {arg}.");
            }
            else
                exceptions.Add($"Unknown option: {arg}.");
        }

        if (exceptions.Count > 0)
            return new ParseResult<T>(exceptions);

        return new ParseResult<T>(instance);
    }
}