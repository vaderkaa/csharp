using System.Globalization; // CultureInfo i IFormatProvider
using System.Reflection; // PropertyInfo i MethodInfo i BindingFlags
using PluginContracts;

namespace PluginHost;

public static class ConfigBinder
{
    public static T Bind<T>(Dictionary<string, string> data, string prefix = "") where T : new()
    // T moze byc tylko taka klasa, ze ma publiczny konstruktor bezparametrowy
    // przyjmuje slownik i domyslnie pusty prefix
    {
        T instance = new T(); // pusty obiekt typu T z wartosciami domyslnymi

        // typeof(T) - zwraca obiekt typu Type
        // GetProperties() - metoda refleksji, ktora przeszukuje klase i zwraca tablice opisow jej wlasciwosci
        // pobiera wlasciwosci, a ignoruje zwykle pola (bez get; set;) i metody
        // bierze tylko publiczne wlasciwosci i takie, ktore nie sa static
        PropertyInfo[] properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach (PropertyInfo prop in properties)
        {
            // iteruje po publicznych wlasciwosciach z setterem
            if (!prop.CanWrite || prop.GetSetMethod() is null) // czy ma publiczny setter
                continue;

            Type propType = prop.PropertyType;
            string key = prefix + prop.Name;

            // przypadek 1: wlasciwosc jest typu string - przypisujemy bezposrednio
            if (propType == typeof(string))
            {
                if (data.TryGetValue(key, out string? stringValue))
                    prop.SetValue(instance, stringValue); // WPISUJE WARTOSC stringValue DO WLASCIWOSCI prop W OBIEKCIE instance!!!

                continue; // brak takiego klucza w slowniku, wiec pomijamy wlasciwosc
            }

            // przypadek 2: typ posiada publiczna statyczna metode TryParse(string, IFormatProvider, out T)
            MethodInfo? tryParseMethod = propType.GetMethod(
                "TryParse", // nazwa metody
                BindingFlags.Public | BindingFlags.Static, // ma byc publiczna i statyczna
                null, // domyslny mechanizm dopasowania
                new[] { typeof(string), typeof(IFormatProvider), propType.MakeByRefType() }, // lista typow parametrow
                null // brak dodatkowych modyfikatorow
            );

            if (tryParseMethod is not null) // typ ma metode TryParse
            {
                if (data.TryGetValue(key, out string? rawValue))
                {
                    object?[] args = new object?[] { rawValue, CultureInfo.InvariantCulture, null };
                    // tekst, kropka jako separator dziesietny, puste miejsce
                    bool success = (bool)tryParseMethod.Invoke(null, args)!; // string zapisuje sie do args[2]
                    // null - brak instancji obiektu, bo TryParse jest static
                    // args - tablica parametrow

                    if (!success) // zle dane
                    {
                        throw new ConfigBindingException($"Nie można sparsować wartości '{rawValue}' dla klucza '{key}' jako {propType.Name}.");
                    }

                    prop.SetValue(instance, args[2]);
                }

                continue; // nie ma klucza, idziemy dalej
            }

            // przypadek 3: obiekt zagniezdzony - rekuencyjne wywolanie Bind<PropType>(data, prefix + prop.Name + ".")
            MethodInfo bindMethod = typeof(ConfigBinder).GetMethod(nameof(Bind), BindingFlags.Public | BindingFlags.Static)!;
            // typeof(ConfigBinder) - pobiera obiekt typu System.Type, bedziemy szukac w klasie ConfigBinder
            // GetMethod(...) - przeszukuje klase i zwraca opis metody w typie MethodInfo
            // szuka metody o nazwie "Bind", ktora jest publiczna i statyczna
            // wykrzyknik na koncu, zeby nie krzyczalo, ze null

            MethodInfo genericBindMethod = bindMethod.MakeGenericMethod(propType);
            // wstawia konkretny typ w <T>, czyli typ naszej wlasciwosci
            object? nestedObject = genericBindMethod.Invoke(null, new object[] { data, prefix + prop.Name + "." });
            // uruchamia metode od nowych danych (rekurencja)

            prop.SetValue(instance, nestedObject);
        }

        return instance; // zwracamy juz uzupelniony obiekt wartosciami ze slownika
    }
}