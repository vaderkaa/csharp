using System.Reflection;
using System.Globalization;

namespace SharpConfig;

public static class ConfigLoader
{
    public static LoadResult<T> Load<T>(IEnumerable<string> lines) where T : SharpConfigBase
    {
        var exceptions = new List<string>();

        PropertyInfo[] properties = typeof(T).GetProperties();

        var dictionary = new Dictionary<string, PropertyInfo>();

        foreach(var property in properties)
        {
            SettingAttribute? attribute = property.GetCustomAttribute<SettingAttribute>();
            if (attribute is null)
                continue;

            dictionary[attribute.Key] = property;
        }

        T instance = Activator.CreateInstance<T>();

        foreach(string line in lines)
        {
            if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith('#'))
                continue;

            string[] divided = line.Split('=', 2); // dzieli na maksymalnie 2 czesci
            if (divided.Length != 2)
            {
                exceptions.Add($"Invalid line: {line}.");
                continue;
            }

            string key = divided[0].Trim();
            string value = divided[1].Trim();

            if (!dictionary.TryGetValue(key, out PropertyInfo? property))
            {
                exceptions.Add($"Unknown key: {key}.");
                continue;
            }

            if (property.PropertyType == typeof(string))
            {
                property.SetValue(instance, value);
                continue;
            }

            var method = typeof(ConfigLoader).GetMethod(nameof(Parse), BindingFlags.NonPublic | BindingFlags.Static)!;
            // zajrzyj do klasy ConfigLoader i znajdz w niej metode o nazwie Parse (dopisana na dole)

            var generic = method.MakeGenericMethod(property.PropertyType); // jesli property.PropertyType to int, to dostaje Parse<int>
            object? parsed = generic.Invoke(null, [value]); // parsujemy wartosc!!!
            // musza byc nawiasy kwadratowe dookola
            // parse jest static, wiec nie wywolujemy jej na zadnym konkretnym obiekcie

            if (parsed is null)
                exceptions.Add($"Invalid value for key {key}: {value}.");
            else
                property.SetValue(instance, parsed);
        }

        if (exceptions.Count == 0)
        {
            var rules = new List<(MethodInfo Method, RuleAttribute Attribute)>(); // metoda, ktora wywolamy i jej atrybut

            foreach (var method in typeof(T).GetMethods(BindingFlags.Public | BindingFlags.Instance)) // chodzi po wszystkich metodach klasy T
            {
                RuleAttribute? rule = method.GetCustomAttribute<RuleAttribute>();
                if (rule is not null)
                    rules.Add((method, rule));
            }

            rules.Sort((a, b) => a.Attribute.Order.CompareTo(b.Attribute.Order)); // sortowanie rosnace elementow na liscie po Order

            foreach (var (method, rule) in rules)
            {
                bool ok = (bool)method.Invoke(instance, null)!;
                if (!ok)
                    exceptions.Add(rule.Message);
            }
        }
        
        if (exceptions.Count > 0)
            return LoadResult<T>.Failure(exceptions);

        return LoadResult<T>.Success(instance);
    }

    private static object? Parse<T>(string text) where T : IParsable<T>
    {
        if (T.TryParse(text, CultureInfo.InvariantCulture, out var result)) // kropka jako separator dziesietny
            return result;
        return null;
    }
}
