using System.Reflection;
using MiniMod.Contracts;

namespace MiniMod.Host;

public class PluginLoader(string pluginDirectory) {
    private readonly string _pluginDirectory = pluginDirectory;

    public void LoadPlugins(object game) {
        foreach (var pluginPath in Directory.EnumerateFiles(_pluginDirectory, "*.dll"))
        {
            Assembly pluginAssembly = Assembly.LoadFrom(pluginPath);
            Console.WriteLine("[MiniMod] Loaded");

            foreach (Type type in pluginAssembly.GetTypes())
            {
                if(!type.IsClass || type.IsAbstract || !typeof(IMod).IsAssignableFrom(type)) // jesli mozemy zrzutowac w gore do IMod
                {
                    continue; // odrzucenie typow
                }

                ModInfoAttribute? aInfo = type.GetCustomAttribute<ModInfoAttribute>();
                if (aInfo is null)
                    continue;

                Console.WriteLine($"[MiniMod] {aInfo.Name} {aInfo.Version} {aInfo.Author}");

                IMod? plugin = (IMod?)Activator.CreateInstance(type);

                if(plugin != null)
                {
                    foreach(FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Static))
                    {
                        ModSettingAttribute? setting = type.GetCustomAttribute<ModSettingAttribute>();
                        if(setting is not null)
                        {
                            Console.WriteLine($"(Setting) {setting.Description}: {field.GetValue(plugin)}");
                        }

                        plugin.Apply(game);
                    }
                }
                else
                {
                    Console.WriteLine("[MiniMod] Uninitialized");
                }
            }
        }
    }
}
