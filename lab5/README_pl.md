# MiniMod

Zaimplementuj prosty mod loader. Mod jest osobną biblioteką dll. Nie odwołuje się bezpośrednio do projektu `Game` - wykorzystaj refleksję, aby znaleźć prywatne pole i metodę obiektu gry.

## Zadania do wykonania

### 1. `ModInfoAttribute`

Zaimplementuj atrybut przeznaczony do oznaczania klas modów.

Atrybut powinien:
- być dozwolony wyłącznie na klasach;
- przyjmować w konstruktorze nazwę i wersję moda;
- udostępniać właściwości `Name` i `Version` tylko do odczytu;
- udostępniać zapisywalną właściwość `Author`, domyślnie równą `"Unknown"`.

### 2. `ModSettingAttribute`

Zaimplementuj atrybut przeznaczony do oznaczania pól zawierających ustawienia moda.

Atrybut powinien:
- być dozwolony wyłącznie na polach;
- przyjmować w konstruktorze opis ustawienia;
- udostępniać właściwość `Description` tylko do odczytu.

### 3. `DoubleXPMod`

Dodaj atrybuty `ModInfo` i `ModSetting` do klasy `DoubleXP` i pola `_multiplier`.

Zaimplementuj metodę `Apply(object game)`.
Metoda powinna wykorzystać refleksję do:
- pobrania rzeczywistego typu przekazanego obiektu gry;
- odnalezienia prywatnego pola instancji `_experienceMultiplier`;
- odnalezienia prywatnej metody instancji `CalculateExperience`;
- odczytania wyniku `CalculateExperience` przed zmianą pola;
- ustawienia pola `_experienceMultiplier` na wartość `_multiplier` moda;
- ponownego wywołania `CalculateExperience` i sprawdzenia, czy wynik uległ oczekiwanej zmianie.

Nie dodawaj referencji projektu `Game` do `DoubleXPMod` - dostęp do szczegółów implementacji gry ma odbywać się przez refleksję.

### 4. `PluginLoader.LoadPlugins`

Zaimplementuj metodę `LoadPlugins(object game)`.

Metoda powinna:
1. Przejść po plikach dll znajdujących się w katalogu pluginów.
2. Wczytać każdą bibliotekę jako `Assembly`.
3. Odszukać typy będące konkretnymi klasami implementującymi `IMod`.
4. Odczytać z klasy `ModInfoAttribute` i wypisać nazwę, wersję oraz autora moda.
5. Utworzyć instancję moda.
6. Odszukać pola oznaczone `ModSettingAttribute` i wypisać ich opisy oraz wartości.
7. Wywołać `Apply(game)` na utworzonej instancji.

Użyj odpowiednich `BindingFlags`.

## Uruchomienie

Zbuduj najpierw jedynie projekt `MiniMod.Host` i uruchom. Następnie zbuduj całą solucję i porównaj wyniki.

Po poprawnym załadowaniu `DoubleXPMod` pokonanie przeciwnika powinno dać graczowi **200 XP** zamiast bazowych **100 XP**. Loader powinien również wypisać metadane pluginu i ustawienie `Experience multiplier` o wartości `2`.

