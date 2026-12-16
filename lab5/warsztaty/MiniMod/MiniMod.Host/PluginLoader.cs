using System.Reflection;
using MiniMod.Contracts;

namespace MiniMod.Host;

public class PluginLoader(string pluginDirectory) // konstruktor glowny
{
    private readonly string _pluginDirectory = pluginDirectory; // sciezka do folderu, w ktorym leza mody .dll

    public void LoadPlugins(object game)
    {
        if (!Directory.Exists(_pluginDirectory)) // folder z pluginami nie istnieje (nie zostaly zbuildowane)
            return;

        foreach (var pluginPath in Directory.EnumerateFiles(_pluginDirectory, "*.dll")) // przeszukuje katalog, bierze tylko pliki .dll
        {
            Assembly pluginAssembly = Assembly.LoadFrom(pluginPath); // laduje plik .dll z dysku do pamieci jako obiekt Assembly
            Console.WriteLine("[MiniMod] Loaded");

            foreach (Type type in pluginAssembly.GetTypes()) // wyciaga liste wszystkich typow zdefiniowanych wewnatrz tego .dll, zwraca Type[]
            {
                if (!type.IsClass || type.IsAbstract || !typeof(IMod).IsAssignableFrom(type)) // jesli mozemy zrzutowac w gore do IMod
                // czy klasa implementuje interfejs IMod bezposrednio lub przez dziedziczenie
                {
                    continue; // odrzucenie typow
                }

                ModInfoAttribute? aInfo = type.GetCustomAttribute<ModInfoAttribute>(); // czy nad definicja tej klasy znajduje sie atrybut dla klas
                if (aInfo is null) // nie
                    continue;

                Console.WriteLine($"[MiniMod] {aInfo.Name} {aInfo.Version} {aInfo.Author}");
                // wypisuje metadane odczytane z wlasciwosci obiektu atrybutu

                IMod? plugin = (IMod?)Activator.CreateInstance(type);
                // dynamiczny odpowiednik new DoubleXP(); traktujemy ten obiekt jako implementujacy IMod (na gorze sie upewnilismy, ze tak mozna)
                // zwraca nullable, wiec rzutujemy na nullable

                if (plugin != null) // dla spokoju kompilatora
                {
                    foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Static))
                    // przeszukujemy wszystkie pola
                    {
                        // sprawdza czy ma nad soba atrybut ModSettingAttribute
                        ModSettingAttribute? setting = field.GetCustomAttribute<ModSettingAttribute>();
                        if (setting is not null)
                        {
                            Console.WriteLine($"(Setting) {setting.Description}: {field.GetValue(plugin)}"); // podaje aktualna wartosc pola
                        }
                    }

                    plugin.Apply(game);
                }
                else
                    Console.WriteLine("[MiniMod] Uninitialized");
            }
        }
    }
}