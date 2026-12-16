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

#### Przeglądanie i filtrowanie typów (`System.Reflection`)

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

#### Zbieranie i sortowanie wyników (LINQ + krotki)

* **Lista krotek:** `var lista = new List<(Type Typ, MojAtrybut Atrybut)>();` — pozwala trzymać razem definicję klasy (`Type`) i odczytane z niej metadane (`MojAtrybut`) bez tworzenia osobnej klasy pomocniczej.
* **Sortowanie:**
    * `.OrderBy(x => x.Atrybut.Priorytet)` — sortowanie główne (rosnąco).
    * `.ThenBy(x => x.Atrybut.Nazwa)` — sortowanie dodatkowe (przy remisach).

# Refleksja

#### 1. Tworzenie obiektu w ciemno (`Type` -> instancja)

* `object obj = Activator.CreateInstance(type)!;` — tworzy obiekt nieznanej w czasie kompilacji klasy (wymaga publicznego konstruktora bez parametrów).
* `T obj = new T();` — w metodzie generycznej `<T> where T : new()`.

#### 2. Właściwości (`PropertyInfo`) — czytanie i wpisywanie

* `PropertyInfo[] props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);`
* **Sprawdzenie publicznego settera:** `if (!prop.CanWrite || prop.GetSetMethod() is null) continue;`
* **Typ właściwości:** `prop.PropertyType` (np. `== typeof(string)`).
* **Sprawdzenie atrybutu:** `MojAtrybut? attr = prop.GetCustomAttribute<MojAtrybut>();`
* **Wpisanie wartości do obiektu:** `prop.SetValue(instance, nowaWartosc);`

#### 3. Szukanie i wywoływanie `TryParse(string, IFormatProvider, out T)`

* **`propType.MakeByRefType()`** — zamienia typ `T` na `out T` (czyli `T&`), wymagane przy szukaniu metod z `out`/`ref`:
```csharp
MethodInfo? tryParse = propType.GetMethod(
    "TryParse",
    BindingFlags.Public | BindingFlags.Static,
    null,
    new[] { typeof(string), typeof(IFormatProvider), propType.MakeByRefType() },
    null
);
```
* **Wywołanie metody `static` z parametrem `out`:**
```csharp
object?[] args = { tekst, CultureInfo.InvariantCulture, null };
bool ok = (bool)tryParse.Invoke(null, args)!; // null = metoda static
// jesli ok == true, gotowy wynik siedzi w args[2] -> prop.SetValue(obj, args[2]);
```

#### 4. Wywoływanie metody generycznej `<T>` dla typu znanego dopiero w trakcie działania (`MakeGenericMethod`)

Gdy masz szablon `MojaKlasa.Metoda<T>(arg1, arg2)` i zmienną `Type propType`:

```csharp
MethodInfo otwarta = typeof(MojaKlasa).GetMethod(nameof(MojaKlasa.Metoda), BindingFlags.Public | BindingFlags.Static)!;
MethodInfo zamknieta = otwarta.MakeGenericMethod(propType); // wstawia propType w miejsce <T>
object? wynik = zamknieta.Invoke(null, new object[] { arg1, arg2 }); // null = static
```

#### 5. Szukanie i uruchamianie metod oznaczonych atrybutem

* `MethodInfo[] methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance);`
* Filtrowanie po atrybucie: `methods.Where(m => m.GetCustomAttribute<MojAtrybut>() is not null)`
* **Wywołanie metody na obiekcie (bez parametrów):**
`method.Invoke(obj, null);` *(pierwszy argument to instancja `obj`, drugi `null` lub `new object[] { ... }` gdy ma parametry)*.

#### 6. Łapanie błędów z `Invoke()` (`TargetInvocationException`)

Każdy wyjątek rzucony wewnątrz metody wywołanej przez `method.Invoke(...)` zostaje owinięty przez refleksję w `TargetInvocationException`. Prawdziwy błąd zawsze wyciągasz z `.InnerException`:

```csharp
try
{
    method.Invoke(obj, null);
}
catch (TargetInvocationException ex)
{
    Exception prawdziwyBlad = ex.InnerException ?? ex;
    Console.WriteLine($"[FAIL] {prawdziwyBlad.Message}");
}
```

# Notatka zbiorcza

```csharp
// 1. Własny atrybut (argument pozycyjny + nazwany)
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class TaskAttribute(string name) : Attribute
{
    public string Name { get; } = name;
    public int Priority { get; set; } = 0;
}

// 2. Sprawdzenie konstruktora bezparametrowego i tworzenie obiektu
ConstructorInfo? ctor = type.GetConstructor(Type.EmptyTypes);
if (ctor is null) throw new InvalidOperationException($"Brak konstruktora w {type.Name}");
object instance = ctor.Invoke(null); // lub Activator.CreateInstance(type)!

// 3. Odczyt atrybutu
var attr = type.GetCustomAttribute<TaskAttribute>();
var propAttrs = Attribute.GetCustomAttributes(propInfo, typeof(TaskAttribute), inherit: true);

// 4. Szukanie i wywołanie TryParse(string?, IFormatProvider?, out T)
MethodInfo? tryParse = targetType.GetMethod(
    "TryParse",
    BindingFlags.Public | BindingFlags.Static,
    [typeof(string), typeof(IFormatProvider), targetType.MakeByRefType()]
);
object?[] args = [rawText, CultureInfo.InvariantCulture, null];
bool ok = (bool)tryParse!.Invoke(null, args)!;
object? parsedValue = args[2];

// 5. Wywołanie metody generycznej w runtime
MethodInfo openGeneric = GetType().GetMethod(nameof(Deserialize))!;
MethodInfo closedGeneric = openGeneric.MakeGenericMethod(propInfo.PropertyType);
object? nestedObj = closedGeneric.Invoke(this, [nestedInput]);

// 6. Izolowane ładowanie .dll + odczyt manifestu
var alc = new AssemblyLoadContext("PluginCtx", isCollectible: true);
Assembly asm = alc.LoadFromAssemblyPath(Path.GetFullPath(dllPath));
AssemblyName manifestName = asm.GetName(); // .Name, .Version
```

# Notatka o poruszaniu się po properties

```csharp
using System.Reflection;

public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public string Info => $"{Name} (ID: {Id})"; // tylko get -> prop.CanWrite == false
}

// --- Odczyt i zapis wszystkich właściwości obiektu ---
Customer klient = new Customer { Id = 1, Name = "Jan", Balance = 150.50m };
Type typ = klient.GetType(); // lub: typeof(Customer)

// 1. Pobranie tablicy wszystkich publicznych właściwości klasy
PropertyInfo[] wlasciwosci = typ.GetProperties();

foreach (PropertyInfo prop in wlasciwosci)
{
    // 2. Odczyt nazwy, typu oraz aktualnej wartości z obiektu 'klient'
    object? aktualnaWartosc = prop.GetValue(klient);
    Console.WriteLine($"{prop.Name} ({prop.PropertyType.Name}) = {aktualnaWartosc}");

    // 3. Zapis nowej wartości (sprawdzamy CanWrite, bo inaczej poleci wyjątek dla właściwości bez 'set')
    if (prop.CanWrite)
    {
        if (prop.PropertyType == typeof(string))
        {
            prop.SetValue(klient, "Anna");
        }
        else if (prop.PropertyType == typeof(int))
        {
            prop.SetValue(klient, 42);
        }
    }
}

Console.WriteLine($"Po zmianie: {klient.Info}, saldo: {klient.Balance}");
// Wynik: Po zmianie: Anna (ID: 42), saldo: 150,50
```
