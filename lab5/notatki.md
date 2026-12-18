# C# — Atrybuty, Refleksja i Assembly

## 1. Własne atrybuty (`Attribute`)

Służą do dodawania metadanych (znaczników) do klas, właściwości, metod itd.

### `AttributeUsage` — gdzie i jak można użyć atrybutu

* `AttributeTargets.Class` — tylko nad klasami
* `AttributeTargets.Property` — tylko nad właściwościami (`{ get; set; }`)
* `AttributeTargets.Method` / `Field` — nad metodami / polami
* `AttributeTargets.All` — wszędzie
* `AllowMultiple = true` — pozwala nałożyć ten sam atrybut kilka razy na jeden element (domyślnie `false`)

```csharp
// Przykład 1: Atrybut nakładany na właściwość (np. flaga CLI)
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public class FlagAttribute : Attribute
{
    // Parametry pozycyjne (wymagane) -> przez konstruktor
    public string Id { get; }
    public char Short { get; }

    // Parametry nazwane (opcjonalne) -> publiczne właściwości z get; set;
    public string? Long { get; set; }
    public string? Help { get; set; }

    public FlagAttribute(string id, char shortFlag)
    {
        Id = id;
        Short = shortFlag;
    }
}

// Przykład 2: Atrybut nakładany na właściwość z wartością domyślną
[AttributeUsage(AttributeTargets.Property)]
public class OptionAttribute : Attribute
{
    public string Id { get; }
    public char Short { get; }
    public string? Long { get; set; }
    public string? Default { get; set; }
    public bool Required { get; set; } = true; // wartość domyślna

    public OptionAttribute(string id, char shortName)
    {
        Id = id;
        Short = shortName;
    }
}

// Przykład użycia atrybutów w klasie:
public class AppOptions
{
    [Flag("verbose", 'v', Long = "verbose", Help = "Szczegółowe logi")]
    public bool Verbose { get; set; }

    [Option("port", 'p', Long = "port", Default = "8080", Required = false)]
    public int Port { get; set; }
}
```

> **Kiedy używać:** Gdy chcesz opisać strukturę klasy (np. mapowanie kolumn, walidację, flagi CLI) i potem odczytać te informacje w czasie działania programu (refleksją).

## 2. Uzyskiwanie obiektu `Type`

Żeby cokolwiek zrobić z refleksją, potrzebujesz obiektu `Type` opisującego klasę.

| Metoda | Kiedy używać |
| :--- | :--- |
| `typeof(MyClass)` | Gdy znasz typ **w czasie kompilacji** (lub wewnątrz metody generycznej: `typeof(T)`). |
| `obj.GetType()` | Gdy masz już **konkretną instancję** obiektu (np. w klasie bazowej — zwróci faktyczny typ klasy pochodnej). |
| `assembly.GetTypes()` | Gdy szukasz typów w całym projekcie / bibliotece (`.dll`). |

```csharp
// 1. Z typu znanego w czasie kompilacji lub generycznego
Type t1 = typeof(string);
Type t2 = typeof(AppOptions);

// 2. Z konkretnego obiektu (np. w konstruktorze klasy bazowej)
public abstract class BaseOptions
{
    protected List<PropertyInfo> Properties { get; }

    protected BaseOptions()
    {
        // Zwróci właściwości klasy pochodnej (np. AppOptions), a nie BaseOptions
        Properties = GetType().GetProperties().ToList();
    }
}

// 3. W metodzie generycznej
public void PrintTypeName<T>()
{
    Type t = typeof(T);
    Console.WriteLine(t.Name);
}
```

> **Częsta pułapka:** Na obiekcie `PropertyInfo` (opis właściwości) **nie** wywołuj `prop.GetType()` (bo to zawsze zwróci `RuntimePropertyInfo`). Do sprawdzenia typu samej właściwości używaj **`prop.PropertyType`**.

## 3. Assembly (Zestawy) i filtrowanie typów

`Assembly` to skompilowany projekt (plik `.dll` lub `.exe`).

* `Assembly.GetExecutingAssembly()` — zwraca assembly, w którym aktualnie wykonuje się kod.
* `assembly.GetTypes()` — zwraca tablicę `Type[]` wszystkich typów w tym zestawie.

### Sprawdzanie dziedziczenia i modyfikatorów typu

Kiedy filtrujesz wynik z `assembly.GetTypes()` (np. przez `.Where(...)`):

* `typeof(BaseClass).IsAssignableFrom(x)` — czy typ `x` dziedziczy po `BaseClass` lub implementuje interfejs `BaseClass`.  
  *(Uwaga na kolejność! `Bazowy.IsAssignableFrom(Pochodny)` = `true`)*
* `x.IsSubclassOf(typeof(BaseClass))` — czy `x` jest klasą pochodną `BaseClass` (działa tylko dla klas, nie dla interfejsów).
* `!x.IsAbstract` — odfiltrowuje klasy abstrakcyjne oraz interfejsy (których nie da się utworzyć instancji).
* `!x.IsInterface` — odfiltrowuje same interfejsy (nadmiarowe, jeśli masz już `!x.IsAbstract`).

```csharp
// Pobranie wszystkich konkretnych klas dziedziczących po BaseOptions z bieżącego assembly
Assembly currentAssembly = Assembly.GetExecutingAssembly();

IEnumerable<Type> optionTypes = currentAssembly.GetTypes()
    .Where(x => typeof(BaseOptions).IsAssignableFrom(x) && !x.IsAbstract);

// Przykład walidacji wszystkich znalezionych klas i zbierania błędów
List<Exception> errors = [];
foreach (var type in optionTypes)
{
    var instance = Activator.CreateInstance(type) as BaseOptions;
    try
    {
        instance?.Validate();
    }
    catch (Exception ex)
    {
        errors.Add(ex);
    }
}

if (errors.Count > 0)
{
    throw new AggregateException(errors);
}
```

## 4. Tworzenie instancji w locie (`Activator`)

Gdy nie możesz napisać `new T()` (bo masz tylko obiekt `Type` albo typ generyczny bez ograniczenia `where T : new()`).

* `Activator.CreateInstance<T>()` — tworzy instancję typu generycznego `T` (wymaga bezparametrowego konstruktora).
* `Activator.CreateInstance(type)` — tworzy instancję na podstawie obiektu `Type`. Zwraca `object?`, więc trzeba zrzutować: `Activator.CreateInstance(type) as BaseClass`.

```csharp
// Wersja generyczna (np. w parserze)
public T ParseModel<T>()
{
    var instance = Activator.CreateInstance<T>();
    return instance;
}

// Wersja niegeneryczna (gdy mamy obiekt Type z refleksji)
Type targetType = typeof(AppOptions);
var obj = Activator.CreateInstance(targetType) as BaseOptions;
if (obj is not null)
{
    // obiekt został utworzony i zrzutowany
}
```

> **Kiedy używać:** W fabrykach, parserach, walidatorach przeszukujących `Assembly`, gdy automatycznie powołujesz do życia klasy znalezione refleksją.

## 5. Praca z właściwościami (`PropertyInfo`)

| Metoda / Właściwość | Co robi i kiedy używać |
| :--- | :--- |
| `type.GetProperties()` | Zwraca `PropertyInfo[]` wszystkich publicznych właściwości typu. |
| `prop.PropertyType` | Zwraca `Type` samej właściwości (np. `typeof(bool)`, `typeof(string)`). |
| `prop.GetCustomAttribute<MyAttribute>()` | Pobiera atrybut danego typu z właściwości lub zwraca `null`, jeśli go nie ma. |
| `prop.GetValue(instance)` | Odczytuje aktualną wartość tej właściwości z konkretnego obiektu `instance`. |
| `prop.SetValue(instance, newValue)` | Ustawia nową wartość tej właściwości na konkretnym obiekcie `instance`. |

```csharp
// Przykład 1: Budowanie słownika flag na podstawie atrybutów
Dictionary<string, PropertyInfo> flags = [];
foreach (var prop in typeof(AppOptions).GetProperties())
{
    var attr = prop.GetCustomAttribute<FlagAttribute>();
    if (attr is null) continue;

    flags.Add("-" + attr.Short, prop);
    if (!string.IsNullOrEmpty(attr.Long))
    {
        flags.Add("--" + attr.Long, prop);
    }
}

// Przykład 2: Ustawianie wartości właściwości na obiekcie (np. podczas parsowania args)
var instance = Activator.CreateInstance<AppOptions>();
string arg = "-v";

if (flags.TryGetValue(arg, out var property))
{
    // Odpowiednik: instance.Verbose = true;
    property.SetValue(instance, true);
}

// Przykład 3: Odczytanie wartości właściwości
object? currentValue = property?.GetValue(instance);
```

## 6. Sprawdzanie interfejsów (szczególnie generycznych)

* **Zwykły interfejs:**  
  `typeof(IMyInterface).IsAssignableFrom(type)`
* **Interfejs generyczny (np. `IParsable<>`):**  
  Nie można użyć `IsAssignableFrom` bezpośrednio na otwartym typie generycznym. Trzeba przeszukać interfejsy zaimplementowane przez typ za pomocą `GetInterfaces()`.

```csharp
// 1. Zwykły interfejs (np. IDisposable)
bool isDisposable = typeof(IDisposable).IsAssignableFrom(prop.PropertyType);

// 2. Interfejs generyczny (np. sprawdzanie, czy właściwość jest string lub implementuje IParsable<T>)
Type type = prop.PropertyType;
bool isValidOptionType =
    type == typeof(string) ||
    type.GetInterfaces().Any(x =>
        x.IsGenericType &&
        x.GetGenericTypeDefinition() == typeof(IParsable<>) &&
        x.GetGenericArguments()[0] == type); // <-- to zabezpiecza przed Pies : IParsable<int>

if (!isValidOptionType)
{
    throw new InvalidOperationException($"Nieobsługiwany typ: {type.Name}");
}
```

## 7. Praca z metodami (`MethodInfo`), `TryParse` i wyjątkami

| Metoda / Właściwość | Co robi i kiedy używać |
| --- | --- |
| `type.GetMethods(...)` | Pobiera metody typu (np. z flagami `BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly`). |
| `method.GetParameters()` | Zwraca `ParameterInfo[]` z nazwami i typami parametrów metody. |
| `param.ParameterType.IsByRef` | Sprawdza, czy parametr jest przekazany przez `ref` lub `out`. |
| `targetType.MakeByRefType()` | Tworzy typ `ref`/`out` (np. `int&`), potrzebny przy szukaniu metod typu `TryParse` przez `GetMethod`. |
| `method.Invoke(instance, args)` | Wywołuje metodę w locie. Dla metody `static` pierwszym argumentem jest `null`. |

```csharp
// 1. Dynamiczne wyszukanie i wywołanie TryParse(string, IFormatProvider, out T)
static bool TryParseArgument(Type targetType, string value, out object? parsed)
{
    parsed = null;

    MethodInfo? tryParse = targetType.GetMethod(
        "TryParse",
        BindingFlags.Public | BindingFlags.Static,
        [typeof(string), typeof(IFormatProvider), targetType.MakeByRefType()]);

    if (tryParse is null) return false;

    object?[] invokeArgs = [value, CultureInfo.InvariantCulture, null];
    bool success = (bool)tryParse.Invoke(null, invokeArgs)!;

    if (success)
    {
        // Wynik parametru `out` wraca w tablicy argumentów pod jego indeksem
        parsed = invokeArgs[2];
    }

    return success;
}

// 2. Wywołanie metody instancyjnej i rozpakowanie wyjątku
try
{
    object? result = method.Invoke(instance, args);
}
catch (TargetInvocationException ex)
{
    // Refleksja zawsze opakowuje wyjątek z wnętrza metody w TargetInvocationException
    string message = ex.InnerException?.Message ?? ex.Message;
    Console.WriteLine($"Błąd w metodzie: {message}");
}

```

> **Warto pamiętać:** Przy zamianie wyniku na tekst oraz przy parsowaniu używaj `CultureInfo.InvariantCulture` (np. `Convert.ToString(result, CultureInfo.InvariantCulture)`), żeby uniknąć problemów z przecinkiem zamiast kropki w liczbach zmiennoprzecinkowych.

## 8. Dynamiczne ładowanie zestawów (`AssemblyLoadContext`) i zasoby osadzone

Normalnie załadowanego pliku `.dll` nie da się zwolnić z pamięci aż do zamknięcia programu. Żeby móc go bezpiecznie wyładować, trzeba użyć własnego, zwalnialnego `AssemblyLoadContext`.

| Metoda / Właściwość | Co robi |
| --- | --- |
| `assembly.GetName().Name` | Zwraca krótką nazwę zestawu (np. `"MyPlugin"`). `Assembly` nie ma właściwości `.Name`. |
| `assembly.GetName().Version` | Zwraca wersję zestawu (`Version?`). |
| `assembly.GetCustomAttribute<T>()` | Pobiera atrybut na poziomie całego zestawu (np. `[PluginPack]` albo systemowy `[AssemblyDescription]`). |
| `assembly.GetManifestResourceNames()` | Zwraca nazwy wszystkich plików (zasobów) osadzonych wewnątrz `.dll`. |
| `assembly.GetManifestResourceStream(name)` | Otwiera strumień do odczytu wybranego zasobu osadzonego. |

```csharp
// 1. Tworzenie zwalnialnego kontekstu i ładowanie pliku .dll
var context = new AssemblyLoadContext(name: null, isCollectible: true);
Assembly assembly = context.LoadFromAssemblyPath(Path.GetFullPath(path)); // wymaga pełnej ścieżki

// 2. Odczyt nazwy, wersji i atrybutu zestawu
string? name = assembly.GetName().Name;
Version? version = assembly.GetName().Version;
string? description = assembly.GetCustomAttribute<AssemblyDescriptionAttribute>()?.Description;

// 3. Odczyt zasobu osadzonego (embedded resource), np. readme.txt
string? readme = null;
foreach (string resourceName in assembly.GetManifestResourceNames())
{
    if (resourceName.EndsWith("readme.txt", StringComparison.OrdinalIgnoreCase))
    {
        using Stream? stream = assembly.GetManifestResourceStream(resourceName);
        if (stream is not null)
        {
            using var reader = new StreamReader(stream);
            readme = reader.ReadToEnd();
        }
        break;
    }
}

// 4. Zwolnienie kontekstu po zakończeniu pracy (najlepiej przez IDisposable + `using`)
context.Unload();

```

> **Kiedy używać `EndsWith`:** Nazwy zasobów osadzonych zawierają przedrostek z przestrzenią nazw projektu (np. `MyPlugin.Docs.readme.txt`), więc bezpieczniej sprawdzać końcówkę nazwy niż dokładną równość.

## 9. Najczęstsze błędy i pułapki

1. **Odwrócone `IsAssignableFrom`** — zawsze pisz `typeof(KlasaBazowa).IsAssignableFrom(sprawdzanyTyp)`.
2. **`prop.GetType()` zamiast `prop.PropertyType`** — pierwsze zwraca `PropertyInfo`, drugie faktyczny typ właściwości (np. `int`, `string`).
3. **Brak `!x.IsAbstract` przy `CreateInstance`** — próba utworzenia instancji klasy abstrakcyjnej rzuca `MissingMethodException`.
4. **Brak `set;` w właściwościach opcjonalnych atrybutu** — nie da się wtedy podać parametru nazwanego w `[MyAttr(Long = "abc")]`.
5. **Kolejność sprawdzania prefiksów (`--` vs `-`)** — każdy napis zaczynający się od `--` zaczyna się też od `-`, więc zawsze najpierw sprawdzaj dłuższy prefiks.
6. **Niepełne sprawdzanie `IParsable<>`** — bez warunku `x.GetGenericArguments()[0] == type` przejdzie dziwna klasa typu `class Pies : IParsable<int>`.
7. **Brak sprawdzenia konstruktora bezparametrowego** — przed `Activator.CreateInstance(type)` warto upewnić się, że `type.GetConstructor(Type.EmptyTypes) is not null`.
8. **Brak `CultureInfo.InvariantCulture`** — na polskim systemie `double` parsuje i wypisuje przecinek zamiast kropki.
9. **Łapanie samego `ex.Message` po `method.Invoke`** — prawdziwy błąd siedzi w `ex.InnerException` wyjątku `TargetInvocationException`.
10. **Względna ścieżka w `LoadFromAssemblyPath`** — zawsze owijaj ją w `Path.GetFullPath(path)`, bo inaczej metoda rzuci wyjątek.
