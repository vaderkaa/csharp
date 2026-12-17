using System.Reflection;
using SharpConfig.Exceptions;

namespace SharpConfig;

public static class SharpConfigAssemblyValidator
{
    public static void Validate(Assembly assembly)
    {
        var exceptions = new List<Exception>();
        
        foreach (Type type in assembly.GetTypes())
        {
            if (!type.IsClass || type.IsAbstract || !typeof(SharpConfigBase).IsAssignableFrom(type))
                continue;

            SharpConfigBase? instance = (SharpConfigBase?)Activator.CreateInstance(type);
            try
            {
                instance?.ValidateModel();
            }
            catch (Exception ex)
            {
                exceptions.Add(ex);
            }
        }

        if (exceptions.Count > 0)
            throw new AggregateException(exceptions);
    }
}
