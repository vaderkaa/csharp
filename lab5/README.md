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
---

Gotowa na napisanie pierwszego pliku (`PluginAttribute.cs`), czy chcesz jeszcze coś dopisać do tej notatki?
