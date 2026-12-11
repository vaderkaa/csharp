namespace PluginContracts;

// STWORZENIE WLASNEGO TYPU BLEDU
public class ConfigBindingException : Exception // musi dziedziczyc po systemowej klasie wyjatku
// ona ma juz wszystkie potrzebne pola podane
{
    public ConfigBindingException(string message) : base(message) { } // konstruktor (potem piszemy throw new ConfigBindingException

    public ConfigBindingException(string message, Exception innerException) : base(message, innerException) { }
    // bardziej rozbudowany wyjatek???
}