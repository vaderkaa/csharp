using System.Reflection;

namespace SharpPlugins;

public static class PluginInspector
{
    public static IReadOnlyList<PluginInfo> FindPlugins(Assembly assembly)
    {
        var result = new List<PluginInfo>();

        Type[] types = assembly.GetTypes();

        foreach (Type type in types)
        {
            if (!type.IsClass || !type.IsPublic || type.IsAbstract || type.GetConstructor(Type.EmptyTypes) is null)
                continue;

            PluginAttribute? pluginAttribute = type.GetCustomAttribute<PluginAttribute>();
            if (pluginAttribute is null)
                continue;

            PluginInfo pluginInfo = new PluginInfo(pluginAttribute.Name, pluginAttribute.Description, pluginAttribute.Priority,
            type, FindCommands(type));
            result.Add(pluginInfo);
        }

        return result.OrderByDescending(x => x.Priority).ThenBy(x => x.Name).ToList();
    }

    public static IReadOnlyList<CommandInfo> FindCommands(Type pluginType)
    {
        var result = new List<CommandInfo>();

        MethodInfo[] methods = pluginType.GetMethods();

        foreach(MethodInfo method in methods)
        {
            if(!method.IsPublic || method.IsStatic)
                continue;

            CommandAttribute? commandAttribute = method.GetCustomAttribute<CommandAttribute>();
            if (commandAttribute is null)
                continue;

            ParameterInfo[] parameters = method.GetParameters();
            bool allValid = true;

            foreach(ParameterInfo parameter in parameters)
            {
                Type parameterType = parameter.ParameterType;
                if(parameterType.IsByRef) // jest ref lub in lub out
                {
                    allValid = false;
                    break;
                }

                Type[] interfaces = parameterType.GetInterfaces();
                bool flag = false;

                foreach(Type interfaceType in interfaces)
                {
                    if(interfaceType.IsGenericType && interfaceType.GetGenericTypeDefinition() == typeof(IParsable<>) &&
                    interfaceType.GetGenericArguments()[0] == parameterType)
                    {
                        flag = true;
                        break;
                    }
                }

                if (flag == false && parameterType != typeof(string))
                    allValid = false;
            }

            if (allValid == false)
                continue;

            CommandInfo commandInfo = new CommandInfo(commandAttribute.Name, commandAttribute.Help, method);
            result.Add(commandInfo);
        }

        return result.OrderBy(x => x.Name).ToList();
    }
}
