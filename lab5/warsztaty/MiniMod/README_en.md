# MiniMod

In this assignment, you will implement a simple mod loader. A mod is a separate dll, that can extend the game without having a direct project reference to the `Game` project. To interact with the game, the use reflection to access a private field and a private method on the game object.

## Tasks

### 1. `ModInfoAttribute`

Implement the `ModInfoAttribute` class with the following requirements:

- the attribute can be applied only to classes;
- its constructor accepts the mod name and version;
- `Name` and `Version` are read-only properties;
- `Author` is a writable property whose default value is `"Unknown"`.

### 2. `ModSettingAttribute`

Implement the `ModSettingAttribute` class with the following requirements:

- the attribute can be applied only to fields;
- its constructor accepts a setting description;
- `Description` is a read-only property.

### 3. `DoubleXPMod`

Complete the `DoubleXPMod` class:

- add `ModInfoAttribute` to the class and `ModSettingAttribute` to the `_multiplier` field;
- implement `Apply(object game)` using reflection;
- obtain the runtime type of the game object;
- find the private instance field named `_experienceMultiplier`;
- find the private instance method named `CalculateExperience`;
- invoke `CalculateExperience` and store the result before changing the field;
- set `_experienceMultiplier` to the value of the mod's `_multiplier` field;
- invoke `CalculateExperience` again and verify that the result has changed as expected;
- the `DoubleXPMod` project must not reference the `Game` project directly.

### 4. `PluginLoader.LoadPlugins`

Complete the `LoadPlugins` method in `PluginLoader`:

1. Iterate over the DLL files in the plugin directory.
2. Load each DLL as an `Assembly`.
3. Find concrete, non-abstract classes that implement `IMod`.
4. Read `ModInfoAttribute` and print the mod name, version, and author.
5. Create an instance of each discovered mod.
6. Find fields marked with `ModSettingAttribute` and print their descriptions and current values.
7. Call `Apply(game)` on each mod instance.

Use the appropriate `BindingFlags` when searching for types and members.

## Running the application

First, build and run only the `MiniMod.Host` project. Then build the entire solution and run the application again.

When `DoubleXPMod` is loaded, defeating an enemy should award 200 XP instead of the default 100 XP. The loader should also print the mod's metadata and its setting, including the Experience multiplier value of 2.
