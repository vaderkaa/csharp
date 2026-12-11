namespace PluginContracts;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
// AttributeTargets.Class - atrybut mozna nalozyc wylacznie na klasy
// AllowMultiple = false - jedna klasa moze miec tylko jeden taki atrybut
// Inherited = false - jesli klasa B dziedziczy po A z [Plugin], to B nie odziedziczy atrybutu automatycznie, musi go sobie sama podpiac

public sealed class PluginAttribute : Attribute // kazdy atrybut musi dziedziczyc po klasie bazowej Attribute
// sealed blokuje dziedziczenie po tej klasie, zeby refleksja szybciej dzialala
{
    public string Name { get; } // PARAMETR POZYCYJNY - obowiazkowy argument dla konstruktora, zwykle ma samo get
    // wlasciwosc tylko do odczytu, ustawiana w konstruktorze PluginAttribute(string name)
    // wymusza podanie nazwy przy kazdym uzyciu [Plugin("Moja nazwa")]

    public int Priority { get; }

    public PluginAttribute(string name, int priority = 0) // to jest po prostu konstruktor
    // bez Description, bo to parametr opcjonalny
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Plugin name cannot be empty.", nameof(name));

        Name = name;
    }
}