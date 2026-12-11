namespace PluginContracts;

[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
// AttributeTargets.Property - atrybut mozna nalozyc wylacznie na WLASCIWOSCI
public sealed class ConfigAttribute : Attribute
{
    // wewnatrz nic nie potrzebujemy, samo wygeneruje pusty konstruktor bez parametrow
}