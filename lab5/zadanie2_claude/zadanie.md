# Zadanie przykładowe: Assembly, Refleksja

## Wprowadzenie

Twoim zadaniem jest zaimplementowanie biblioteki **SharpConfig**, która wczytuje konfigurację w formacie `klucz=wartość` do obiektów, wykorzystując atrybuty oraz refleksję.

Sposób użytkowania biblioteki jest następujący:

- Użytkownik tworzy klasę dziedziczącą po abstrakcyjnej klasie `SharpConfigBase`.
- Oznacza wybrane właściwości atrybutem `Setting`, a wybrane metody atrybutem `Rule` (patrz Etap 1).
- Klasa `ConfigLoader` (patrz Etap 4) przetwarza linie konfiguracji i zwraca uzupełniony model.

## Punktacja

- **Etap 1:** 1 pkt za każdy atrybut.
- **Etap 2:** 2 pkt za każdą zaimplementowaną metodę.
- **Etap 3:** 2.5 pkt za implementację skanowania assembly, 0.5 pkt za prawidłowe wywołanie w metodzie `Main`.
- **Etap 4:** 2.5 pkt za prawidłowe wczytywanie, przypisywanie wartości i tworzenie błędów, 0.5 pkt za odczyt zasobu.

## Wskazówki

Microsoft Learn: *Attributes*, *Retrieving Attributes from Class Members*, *Assembly Class*, *MethodBase.Invoke*, *MethodInfo.MakeGenericMethod*, *AggregateException*, *Assembly.GetManifestResourceStream*.

## Etap 1 (bez testów jednostkowych)

Zaprojektuj następujące atrybuty:

1. `[Setting]` dla właściwości. Parametr pozycyjny: `string Key`, opcjonalny: `string? Help`.
2. `[Rule]` dla metod sprawdzających poprawność wczytanej konfiguracji. Parametry pozycyjne: `int Order`, `string Message`.

Opis właściwości:

- `Key` – unikalny w ramach klasy klucz w pliku konfiguracyjnym.
- `Help` – opis ustawienia.
- `Order` – unikalna w ramach klasy kolejność sprawdzania reguły.
- `Message` – komunikat błędu, gdy reguła nie jest spełniona.

Każdy atrybut może być użyty tylko na właściwym dla niego elemencie i najwyżej raz.

## Etap 2 (testy jednostkowe, plik `SharpConfigBaseTests.cs`)

Zaimplementuj metody w klasie `SharpConfigBase`. Wyjątki są już gotowe w folderze `Exceptions/`. Uwzględniamy publiczne składowe instancyjne, również odziedziczone.

- `ValidateSettings`:
  - typ każdej właściwości z atrybutem `[Setting]` musi być równy `string` lub implementować `IParsable<>`. W przeciwnym przypadku zgłoś `InvalidTypeException`,
  - klucze nie mogą się powtarzać. W przeciwnym przypadku zgłoś `DuplicateValuesException<string>`.
- `ValidateRules`:
  - każda metoda z atrybutem `[Rule]` musi zwracać `bool` i nie przyjmować parametrów. W przeciwnym przypadku zgłoś `InvalidTypeException`,
  - wartości `Order` nie mogą się powtarzać. W przeciwnym przypadku zgłoś `DuplicateValuesException<int>`.

Do znajdowania duplikatów skorzystaj z metody `FindDuplicates<T>` z pliku `EnumerableExtensions.cs`.

## Etap 3 (testowanie poprzez wywołanie w pliku `Program.cs`)

W klasie `SharpConfigAssemblyValidator`:

- znajdź w podanym assembly wszystkie **nieabstrakcyjne** typy dziedziczące (bezpośrednio lub pośrednio) po `SharpConfigBase`,
- dla każdego utwórz instancję i wywołaj `ValidateModel()`,
- zbierz wszystkie wyjątki pochodne `SharpConfigException` i zgłoś je jako jeden `AggregateException`.

W metodzie `Main`:

- wypisz nazwę i wersję bieżącego zestawu oraz jego opis (atrybut `AssemblyDescriptionAttribute`),
- wywołaj walidator dla bieżącego assembly i wypisz komunikaty wszystkich błędów.

Odkomentuj przykładowe klasy w `Program.cs`.

## Etap 4 (testy jednostkowe, plik `ConfigLoaderTests.cs`)

Zaimplementuj `ConfigLoader.Load<T>`:

- instancję modelu utwórz przy pomocy `Activator.CreateInstance`,
- puste linie oraz linie zaczynające się od `#` są ignorowane,
- linię dzielimy na pierwszym znaku `=`; klucz i wartość przycinamy z białych znaków,
- wartości typów innych niż `string` parsuj metodą `TryParse` z interfejsu `IParsable<>`, używając `CultureInfo.InvariantCulture`,
- błędy (w kolejności linii):
  - `"Invalid line: {line}."` – brak znaku `=`,
  - `"Unknown key: {key}."`,
  - `"Invalid value for key {key}: {value}."`,
- jeśli nie było błędów parsowania, wywołaj reguły w kolejności `Order`; dla każdej niespełnionej dodaj jej `Message`,
- zwróć `LoadResult<T>` (klasa jest gotowa).

*Uwaga:* niektóre typy (np. `bool`) implementują `IParsable<>` jawnie, więc `GetMethod("TryParse")` może nie znaleźć właściwej metody. Pomocna będzie własna metoda generyczna i `MakeGenericMethod`.

Na koniec dodaj `settings.ini` jako **zasób osadzony**, odczytaj go w `Main` z manifestu zestawu, wczytaj jako `ServerConfig` i wypisz wartości lub błędy.

## Przykładowe wyjście

```
SharpConfig.Console 1.2.0.0
Demo application of the SharpConfig library
Member 'Items' has invalid type or signature: List`1.
Member 'HasName' has invalid type or signature: String.
localhost:8080, timeout: 2.5, verbose: True
```

Kolejność błędów walidacji i format liczb mogą się różnić.
