# LAB5

# Architektura rozwiązania

### Po co 3 projekty w jednej solucji (`.sln`)?

1. **`PluginContracts` (`classlib` -> `.dll`)**
* **Co tam jest:** Definicje własnych atrybutów (`[Plugin]`, `[Config]`, `[OnInit]`, `[OnRun]`) i wyjątków.
* **Po co:** Wspólny słownik pojęć, żeby wtyczka i program główny mówiły tym samym językiem.
2. **`SamplePlugins` (`classlib` -> `.dll`)**
* **Co tam jest:** Konkretne klasy wtyczek oznaczone tymi atrybutami.
* **Po co:** Zewnętrzny moduł skompilowany do pliku `.dll`, który program główny wczyta dopiero w trakcie działania.
3. **`PluginHost` (`console` -> `.exe` / główny `.dll` z `Main`)**
* **Co tam jest:** Silnik, który bierze ścieżkę do `SamplePlugins.dll`, otwiera go w pamięci (`AssemblyLoadContext`) i refleksją szuka klas z atrybutem `[Plugin]`.

### Kto ma do kogo `reference` (i dlaczego)?

* **`SamplePlugins` -> `PluginContracts`:** TAK. Wtyczka musi znać klasę `PluginAttribute`, żeby mogła napisać nad swoją klasą `[Plugin]`.
* **`PluginHost` -> `PluginContracts`:** TAK. Host musi znać tę samą klasę `PluginAttribute`, żeby zapytać refleksją: *"czy ta klasa ma atrybut `typeof(PluginAttribute)`?"*.
* **`PluginHost` -> `SamplePlugins`:** **NIE!** Gdyby była tu referencja, kompilator skleiłby oba projekty na stałe już podczas budowania. Brak referencji sprawia, że `PluginHost` nie zna wtyczek w czasie kompilacji i musi je odkryć dynamicznie z pliku `.dll` w czasie wykonania.

### Jak to się spina w całość w 4 krokach?

1. **Atrybuty (`System.Attribute`):** Etykiety doklejane do klas/metod/właściwości. Same nic nie robią — tylko leżą w metadanych pliku `.dll`.
2. **Zestaw (Assembly `.dll`):** Paczka zawierająca kod, manifest (nazwę, wersję, referencje) oraz metadane o typach i atrybutach.
3. **Ładowanie (`AssemblyLoadContext`):** `PluginHost` ładuje wskazany plik `.dll` z dysku do izolowanego kontekstu w pamięci.
4. **Refleksja (`System.Reflection`):** `PluginHost` przegląda typy z załadowanego `.dll`, czyta ich atrybuty (`GetCustomAttributes`), tworzy obiekty (`Activator.CreateInstance`) i wywołuje metody (`MethodInfo.Invoke`).

# AssemblyLoadContext

#### Szablon kodu (do skopiowania na warsztatach)

```csharp
using System.Reflection;
using System.Runtime.Loader;

namespace PluginHost;

public class PluginLoadContext : AssemblyLoadContext
{
    public PluginLoadContext() : base(isCollectible: true)
    {
    }

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        return null;
    }
}
```

#### Zasada działania w skrócie

* **Po co w ogóle istnieje (osobne pudełko w RAM):**   
Zamiast wrzucać obcy plik `.dll` na stałe do głównego programu (`AssemblyLoadContext.Default`), tworzysz dla niego osobny, odizolowany kontener. Plik `.dll` na dysku zostaje nietknięty, a po zakończeniu pracy wtyczek w pamięci możesz wywołać `context.Unload()` i Garbage Collector posprząta cały załadowany zestaw z RAM.
* **Dlaczego jest w `PluginHost`:**   
Bo `PluginHost` to silnik odpowiedzialny za ładowanie i uruchamianie plików `.dll` — wtyczki (`SamplePlugins`) i kontrakty (`PluginContracts`) nie zajmują się własnym ładowaniem.
* **`public PluginLoadContext() : base(isCollectible: true)`:**   
Konstruktor bezparametrowy (bo ścieżkę podamy dopiero później w metodzie `LoadFromAssemblyPath`), który przekazuje `isCollectible: true` do klasy bazowej — **tylko dzięki tej fladze** kontekst da się później wyładować z pamięci (`Unload()`).
* **`protected override Assembly? Load(AssemblyName assemblyName) => null;`:**   
Gdy wtyczka potrzebuje innych bibliotek wpisanych w swoim manifeście (np. `PluginContracts.dll`, `System.Console.dll`), .NET pyta ten kontekst, czy ma je sam załadować. Zwrócenie `null` oznacza: *„nie ładuj drugiej kopii do pudełka wtyczki — pożycz te same biblioteki z głównego programu (`PluginHost`), żeby obie strony widziały dokładnie te same definicje typów i atrybutów”*.

Oto uniwersalna ściąga (szablon), którą możesz zastosować w każdym zadaniu z dynamicznego ładowania `.dll` i wyszukiwania klas przez refleksję w C#.

# Ładowanie `.dll` i szukanie klas oznaczonych atrybutem

#### Bezpieczne załadowanie i sprzątanie (`try / finally`)

```csharp
var context = new MyLoadContext();
try
{
    Assembly asm = context.LoadFromAssemblyPath(sciezkaDoDll); // wczytuje plik .dll z dysku
    AssemblyName info = asm.GetName(); // manifest zestawu: info.Name, info.Version
    // ... dalsza praca z asm ...
}
finally
{
    context.Unload(); // ZAWSZE zamyka kontekst i odłącza plik (nawet przy błędzie w try)
}
```

#### 3. Przeglądanie i filtrowanie typów (`System.Reflection`)

* **Filtrowanie typów:**
    * **`asm.GetExportedTypes()`** — zwraca `Type[]` ze wszystkimi typami `public` z pliku `.dll`.
* **Sprawdzenie czy to zwykła klasa:**
    * `type.IsClass` — `true`, jeśli to klasa (odrzuca `interface`, `struct`, `enum`).
    * `type.IsAbstract` — `true`, jeśli klasa jest `abstract` lub `static` (nie da się z niej zrobić obiektu).
* **Odczyt atrybutu z klasy:**
    * `type.GetCustomAttribute<MojAtrybut>()` — zwraca obiekt `MojAtrybut` przyklejony do klasy lub `null`, jeśli klasa go nie ma.
* **Sprawdzenie konstruktora bezparametrowego** *(wymagane przed użyciem `Activator.CreateInstance`)*:
    * `type.GetConstructor(Type.EmptyTypes)` — szuka publicznego konstruktora `()`. Zwraca `ConstructorInfo` lub `null`, jeśli go brak.
* **Nazwa klasy z kodu:**
    * `type.Name` — wbudowana właściwość zwracająca nazwę klasy (np. `"MojaKlasa"`).

#### 4. Zbieranie i sortowanie wyników (LINQ + krotki)

* **Lista krotek:** `var lista = new List<(Type Typ, MojAtrybut Atrybut)>();` — pozwala trzymać razem definicję klasy (`Type`) i odczytane z niej metadane (`MojAtrybut`) bez tworzenia osobnej klasy pomocniczej.
* **Sortowanie:**
    * `.OrderBy(x => x.Atrybut.Priorytet)` — sortowanie główne (rosnąco).
    * `.ThenBy(x => x.Atrybut.Nazwa)` — sortowanie dodatkowe (przy remisach).
