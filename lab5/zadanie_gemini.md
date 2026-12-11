# Warsztaty C# 3 – Zadanie: Silnik poleceń (`CommandRunner`)

## Cel zadania

Zaimplementować silnik wykonujący metody oznaczone atrybutami z klas modułów, z automatycznym wstrzykiwaniem parametrów ze słownika `Dictionary<string, string>` do właściwości obiektu przy użyciu refleksji.

---

## 1. `Attributes.cs`

### Polecenie

Zdefiniuj trzy własne atrybuty:
* `CommandModuleAttribute` – nakładany wyłącznie na klasy; oznacza klasę zawierającą polecenia.
* `CommandAttribute` – nakładany wyłącznie na metody; przyjmuje obowiązkowy argument pozycyjny `string Name` oraz opcjonalny argument nazwany `int Priority { get; set; } = 0`.
* `ParamAttribute` – nakładany wyłącznie na właściwości; oznacza właściwość, której wartość ma zostać uzupełniona ze słownika wejściowego przed uruchomieniem metod.

### Rozwiązanie

```csharp
namespace CommandRunnerWorkshop;

[AttributeUsage(AttributeTargets.Class)]
public class CommandModuleAttribute : Attribute { }

[AttributeUsage(AttributeTargets.Method)]
public class CommandAttribute(string name) : Attribute
{
    public string Name { get; } = name;
    public int Priority { get; set; } = 0;
}

[AttributeUsage(AttributeTargets.Property)]
public class ParamAttribute : Attribute { }
```

---

## 2. `CommandBindException.cs`

### Polecenie

Zdefiniuj własny wyjątek `CommandBindException` (dziedziczący po `Exception`), rzucany w sytuacji, gdy nie uda się sparsować wartości parametru ze słownika do typu właściwości lub dany typ nie obsługuje `TryParse`.

### Rozwiązanie

```csharp
namespace CommandRunnerWorkshop;

public class CommandBindException(string message) : Exception(message) { }
```

---

## 3. `CommandRunner.cs`

### Polecenie

Zaimplementuj klasę `CommandRunner` z metodą `public void Run(Assembly assembly, Dictionary<string, string> parameters)`:

1. **Manifest zestawu:** Wypisz nazwę i wersję przekazanego `assembly` (`GetName()`).
2. **Odkrywanie modułów:** Znajdź w `assembly` wszystkie nieabstrakcyjne klasy oznaczone `[CommandModule]`. Jeśli klasa nie ma publicznego konstruktora bezparametrowego, wypisz `[WARN] Pominięto <NazwaKlasy>: brak konstruktora bezparametrowego.` i przejdź dalej.
3. **Wiązanie parametrów (`[Param]`):** Utwórz instancję klasy i uzupełnij jej publiczne właściwości z atrybutem `[Param]` na podstawie kluczy ze słownika `parameters`:
* Dla `string` przypisz wartość bezpośrednio.
* Dla innych typów wyszukaj statyczną metodę `TryParse(string?, IFormatProvider?, out T)` (używając `MakeByRefType()`). Jeśli nie istnieje lub zwróci `false`, rzuć `CommandBindException`.
* Jeśli wystąpi `CommandBindException`, wypisz `[ERROR] <NazwaKlasy>: <Message>` i pomiń wykonywanie metod tej klasy.
4. **Wykonywanie poleceń (`[Command]`):** Znajdź publiczne metody instancyjne z `[Command]`, posortuj rosnąco po `Priority`, a następnie alfabetycznie po `Name` i wywołaj każdą z nich:
* Sukces -> wypisz `[OK] <Name>`.
* Wyjątek wewnątrz metody (`TargetInvocationException`) -> wypisz `[FAIL] <Name>: <treść InnerException>`.

### Rozwiązanie

```csharp
using System.Globalization;
using System.Reflection;

namespace CommandRunnerWorkshop;

public class CommandRunner
{
    public void Run(Assembly assembly, Dictionary<string, string> parameters)
    {
        // 1. Odczyt informacji z manifestu zestawu
        AssemblyName asmName = assembly.GetName();
        Console.WriteLine($"Assembly: {asmName.Name}, Version: {asmName.Version}");

        // 2. Wyszukanie klas oznaczonych [CommandModule]
        var moduleTypes = assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && t.GetCustomAttribute<CommandModuleAttribute>() is not null);

        foreach (Type moduleType in moduleTypes)
        {
            // Sprawdzenie publicznego konstruktora bezparametrowego
            ConstructorInfo? ctor = moduleType.GetConstructor(Type.EmptyTypes);
            if (ctor is null)
            {
                Console.WriteLine($"[WARN] Pominięto {moduleType.Name}: brak konstruktora bezparametrowego.");
                continue;
            }

            object instance = ctor.Invoke(null);

            // 3. Wiązanie właściwości oznaczonych [Param]
            try
            {
                BindParameters(moduleType, instance, parameters);
            }
            catch (CommandBindException ex)
            {
                Console.WriteLine($"[ERROR] {moduleType.Name}: {ex.Message}");
                continue;
            }

            // 4. Odkrywanie, sortowanie i wywoływanie metod [Command]
            var commands = moduleType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Select(m => (Method: m, Attr: m.GetCustomAttribute<CommandAttribute>()))
                .Where(x => x.Attr is not null)
                .OrderBy(x => x.Attr!.Priority)
                .ThenBy(x => x.Attr!.Name, StringComparer.Ordinal);

            foreach (var (method, attr) in commands)
            {
                try
                {
                    method.Invoke(instance, null);
                    Console.WriteLine($"[OK] {attr!.Name}");
                }
                catch (TargetInvocationException ex)
                {
                    // Właściwy wyjątek rzucony wewnątrz metody jest opakowany w InnerException
                    Exception realEx = ex.InnerException ?? ex;
                    Console.WriteLine($"[FAIL] {attr!.Name}: {realEx.Message}");
                }
            }
        }
    }

    private static void BindParameters(Type moduleType, object instance, Dictionary<string, string> parameters)
    {
        foreach (PropertyInfo prop in moduleType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            // Pomijamy właściwości bez atrybutu [Param] lub bez settera
            if (prop.GetCustomAttribute<ParamAttribute>() is null || !prop.CanWrite)
                continue;

            if (!parameters.TryGetValue(prop.Name, out string? rawValue))
                continue;

            if (prop.PropertyType == typeof(string))
            {
                prop.SetValue(instance, rawValue);
                continue;
            }

            // Szukamy statycznego TryParse(string?, IFormatProvider?, out T)
            MethodInfo? tryParse = prop.PropertyType.GetMethod(
                "TryParse",
                BindingFlags.Public | BindingFlags.Static,
                [typeof(string), typeof(IFormatProvider), prop.PropertyType.MakeByRefType()]
            );

            if (tryParse is null)
            {
                throw new CommandBindException($"Typ '{prop.PropertyType.Name}' dla '{prop.Name}' nie obsługuje TryParse.");
            }

            object?[] args = [rawValue, CultureInfo.InvariantCulture, null];
            bool success = (bool)tryParse.Invoke(null, args)!;

            if (!success)
            {
                throw new CommandBindException($"Nie udało się sparsować wartości '{rawValue}' do typu '{prop.PropertyType.Name}' (właściwość '{prop.Name}').");
            }

            prop.SetValue(instance, args[2]);
        }
    }
}
```

---

## 4. `SampleModules.cs`

### Polecenie

Przygotuj przykładowe moduły testowe:

* `DeployModule` z właściwościami `[Param]` (`Target`, `Retries`, `Timeout`), jedną właściwością bez atrybutu oraz trzema poleceniami o różnych priorytetach (w tym jednym rzucającym wyjątek, aby przetestować `TargetInvocationException`).
* `BrokenModule` bez konstruktora bezparametrowego, aby przetestować obsługę ostrzeżenia `[WARN]`.

### Rozwiązanie

```csharp
namespace CommandRunnerWorkshop;

[CommandModule]
public class DeployModule
{
    [Param]
    public string Target { get; set; } = "localhost";

    [Param]
    public int Retries { get; set; }

    [Param]
    public double Timeout { get; set; }

    public string IgnoredProperty { get; set; } = "bez atrybutu";

    [Command("deploy", Priority = 2)]
    public void DeployApp()
    {
        Console.WriteLine($"   -> Wdrażanie na {Target} (próby: {Retries}, timeout: {Timeout}s)");
    }

    [Command("healthcheck", Priority = 1)]
    public void CheckHealth()
    {
        Console.WriteLine($"   -> Sprawdzanie połączenia z {Target}...");
    }

    [Command("rollback", Priority = 2)]
    public void Rollback()
    {
        throw new InvalidOperationException("Brak poprzedniej wersji do przywrócenia!");
    }
}

[CommandModule]
public class BrokenModule
{
    public BrokenModule(int requiredArg) { }

    [Command("unreachable")]
    public void Test() => Console.WriteLine("To nie powinno się wykonać");
}
```

---

## 5. `Program.cs`

### Polecenie

Utwórz słownik z przykładowymi danymi wejściowymi i uruchom `CommandRunner` dla bieżącego zestawu (`Assembly.GetExecutingAssembly()`).

### Rozwiązanie

```csharp
using System.Reflection;
using CommandRunnerWorkshop;

var inputParams = new Dictionary<string, string>
{
    ["Target"] = "prod-server",
    ["Retries"] = "3",
    ["Timeout"] = "1.5"
};

var runner = new CommandRunner();
runner.Run(Assembly.GetExecutingAssembly(), inputParams);
```

---

## Oczekiwane wyjście w konsoli

```text
Assembly: CommandRunnerWorkshop, Version: 1.0.0.0
   -> Sprawdzanie połączenia z prod-server...
[OK] healthcheck
   -> Wdrażanie na prod-server (próby: 3, timeout: 1.5s)
[OK] deploy
[FAIL] rollback: Brak poprzedniej wersji do przywrócenia!
[WARN] Pominięto BrokenModule: brak konstruktora bezparametrowego.
```

## Kluczowe pułapki z tego zadania (do zapamiętania)

* **`prop.PropertyType.MakeByRefType()`** – wymagane przy szukaniu metod z parametrem `out T` lub `ref T` przez `GetMethod(...)`. Wynik parsowania odczytujemy po wywołaniu z tablicy argumentów (`args[2]`).
* **`TargetInvocationException`** – każde `method.Invoke(...)` owija wyjątek rzucony wewnątrz docelowej metody w `TargetInvocationException`. Prawdziwy błąd siedzi zawsze w `ex.InnerException`.
* **`GetConstructor(Type.EmptyTypes)`** – zwraca `null`, gdy brakuje publicznego konstruktora bezparametrowego, co pozwala uniknąć rzucania wyjątków przez `Activator.CreateInstance`.

```

```
