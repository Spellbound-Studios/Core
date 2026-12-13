# Settings and registries

A settings asset holds the values a game or a package lets a person tune, and a registry is a list of authored definitions that code finds by name or by stable id. Both are assets assigned once under Edit > Project Settings > Spellbound, so code never searches folders and a player build carries them with no code of yours.

The types to reach first are `SettingsAsset`, in `Spellbound.Core.Settings`, read through `CoreKit.Settings`, and `AssetRegistry<TEntry>`, in `Spellbound.Core.Registries`.

## Declare a settings asset

A settings asset is a ScriptableObject that derives from `SettingsAsset`, in a file of its own. Edit > Project Settings > Spellbound then shows a row for it, where Create saves a new asset and Assign picks one.

```csharp
public sealed class SoundSettings : SettingsAsset {
    public float musicVolume = 0.8f;
}
```

## Read it

`CoreKit.Settings.Get<T>()` gives the assigned asset, or one kept instance with the class's own values when none is assigned, so code never checks for null. `CoreKit.Settings.TryGet<T>` answers false when nothing is assigned.

```csharp
var sound = CoreKit.Settings.Get<SoundSettings>();
music.volume = sound.musicVolume;

if (!CoreKit.Settings.TryGet<SoundSettings>(out var assigned)) {
    Log.Info("No Sound Settings asset is assigned, so the defaults apply.");
}
```

## Follow a change

`CoreKit.Settings.Changed` is raised with the settings type and the asset that now applies: when a person assigns an asset in the editor, when a player build announces its assets as they load, and when a test puts another instance in place.

```csharp
CoreKit.Settings.Changed += (type, settings) => {
    if (settings is SoundSettings changed) {
        music.volume = changed.musicVolume;
    }
};
```

## Use other values in a test

`CoreKit.Settings.Override` puts an instance in place of the assigned asset until the returned scope is disposed.

```csharp
var quiet = ScriptableObject.CreateInstance<SoundSettings>();
quiet.musicVolume = 0f;

using (CoreKit.Settings.Override(quiet)) {
    Assert.AreEqual(0f, CoreKit.Settings.Get<SoundSettings>().musicVolume);
}
```

## Declare a registry

A registry's entries are definitions that derive from `StableIdAsset`, so each holds its own `StableId`. Its entries asset derives from `RegistryEntries<TEntry>`, in a file of its own, and is a settings asset like any other: create and assign it under Edit > Project Settings > Spellbound.

```csharp
public sealed class ColorPaletteEntries : RegistryEntries<ColorPalette> { }
```

The entries asset's Refresh button lists every definition of its type under Assets. A build warns once for each definition that no entries asset lists or excludes.

## Find an entry

`AssetRegistry<TEntry>.FromEntriesAsset` reads the assigned entries asset when it is first used. Give it a name selector to find entries by name.

```csharp
var palettes = AssetRegistry<ColorPalette>.FromEntriesAsset<ColorPaletteEntries>(palette => palette.name);
var warm = palettes.Get("Warm");
```

```csharp
if (palettes.TryGet(savedId, out var saved)) {
    Log.Info("The saved palette is " + saved.name + ".");
}
```

## Pack a reference to an entry

`RegistryPacker` writes an entry as its 8-byte id and reads it back through the registry, so a save holds the id and never the asset.

```csharp
RegistryPacker.Write(ref buffer, warm);
```

```csharp
var loaded = RegistryPacker.Read(ref bytes, palettes);
```

## Limits and failure answers

- `Get(name)` and `Get(id)` answer null for an unknown entry, `TryGet` and `TryGetId` answer false, and `GetId(name)` throws KeyNotFoundException.
- A registry made without a name selector throws InvalidOperationException when asked for a name.
- Two entries with the same name, an entry with an empty name, or two assets holding one id throw InvalidOperationException when the registry loads.
- With no entries asset assigned, the registry is empty and logs one warning that says where to assign it.
- `RegistryPacker.Read` answers null when the id is not in the registry.

## Where the settings live

Edit > Project Settings > Spellbound shows one row per settings type in the project, with its package and its assigned asset or the word Defaults. In a player build the assigned assets travel in the preloaded assets. The ids of the entries are described in [stable-ids-and-hashing.md](stable-ids-and-hashing.md).
