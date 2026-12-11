using System.Reflection; // klasa Assembly (zaladowany zestaw .dll) i AssemblyName (nazwa i manifest)
using System.Runtime.Loader; // daje nam AssemblyLoadContext

namespace PluginHost;

public class PluginLoadContext : AssemblyLoadContext // dziedziczy po systemowej klasie
{
    public PluginLoadContext() : base(isCollectible: true) // konstruktor wywolujacy konstruktor klasy bazowej
    // isCollectible: true pozwala potem wyladowac Unload() i posprzatac plik .dll z RAMu
    {
        // ta klasa nie potrzebuje zadnych danych
    }

    protected override Assembly? Load(AssemblyName assemblyName) // nadpisuje metode Load
    {
        return null;
        // nie ładuj drugiej kopii wspólnych bibliotek (jak PluginContracts) do osobnego pudełka wtyczki,
        // tylko pożycz te same, które już ma główny program (PluginHost),
        // żeby obie strony widziały identyczne definicje typów i atrybutów
    }
}