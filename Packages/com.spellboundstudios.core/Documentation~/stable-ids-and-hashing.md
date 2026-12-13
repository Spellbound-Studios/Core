# The stable hash and stable ids

The stable hash gives the same number for the same bytes or text on every machine and in every build, so a key, a seed or a golden value never depends on the runtime. A stable id is a 64-bit id an authored thing is given once, when it is created, and keeps for life, so a save, a message or another asset can refer to it after it is renamed or moved.

The types to reach first are `StableHash`, in `Spellbound.Core.Hashing`, and `StableId`, in `Spellbound.Core.StableIds`. An asset that holds its own id derives from `StableIdAsset`, in `Spellbound.Core.Registries`.

## Hash text or bytes

`StableHash.Fnv1A64` and `StableHash.Fnv1A32` hash text as UTF-8, or a span of bytes. A second argument to the 64-bit form carries on from an earlier hash, so several parts hash as one.

```csharp
var key = StableHash.Fnv1A64("palette.warm");
var combined = StableHash.Fnv1A64(new byte[] { 1, 2, 3 }, key);
```

Empty or null text hashes to zero. Use the hash for keys and checks, never as an id an asset keeps: two different texts can share a hash.

## Give an asset its own id

An asset that derives from `StableIdAsset` holds its own `Id`. The editor mints it when the asset is first saved, and the id is written into the asset's file and never computed again. A rename, a move, a reimport, a lost .meta file, the inspector's Reset or a preset leaves it unchanged. The inspector shows the id and does not let it be edited; it can be selected and copied.

```csharp
var id = palette.Id;
Log.Info(palette.name + " has the id " + id + ".");
```

An id is written as 16 hexadecimal digits, and `StableId.TryParse` reads that form back. `StableId.None` means no id.

## Mint ids only while authoring

`StableId.Mint` draws a new random id. Minting is an authoring act, done in the editor when something is created: code that must give the same answer on two machines reads ids and never mints them.

```csharp
if (StableId.TryParse("00000000075BCD15", out var parsed)) {
    Log.Info("Read the id " + parsed.Value + ".");
}
```

A test that needs an asset with a known id makes one with `StableIdAsset.Create<TAsset>(id)`, which throws ArgumentException for `StableId.None`.

## Keep row ids unique inside an asset

A list of rows inside one asset, such as the lines of a loot table, keeps an id per row, and row ids are unique inside their asset. `StableIdRows.EnsureUnique` gives a fresh id to each row holding `StableId.None` and to the later of two rows holding one id, as when a list grows by copying its last row, and returns how many it changed. `StableIdRows.TryFindDuplicate` only looks, and answers the two indexes that share an id.

```csharp
var changed = StableIdRows.EnsureUnique(rows, row => row.id, (row, fresh) => {
    row.id = fresh;
    return row;
});
```

Call it while authoring, from the asset's `OnValidateAsset` override, and mark the asset dirty when it changes a row, because that mark is how the editor learns that the row ids changed:

```csharp
public sealed class LootTable : StableIdAsset {
    public List<LootRow> rows = new List<LootRow>();

    protected override void OnValidateAsset() {
#if UNITY_EDITOR
        if (StableIdRows.EnsureUnique(rows, row => row.id, (row, fresh) => {
                row.id = fresh;
                return row;
            }) > 0) {
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}
```

## When an id reaches the file

Two kinds of change reach the asset's file with no save step: an id the editor assigns when a file arrives or when it reads the project, and an id or row ids minted while an asset loads, because Unity drops the dirty mark of a change made during a load and nothing else would save it.

- A file that arrives in the project is written while it is imported, when the script that defines its type has already compiled. A file that arrives in one import together with that script, as when a package sample is imported, keeps its new ids in memory and reaches its file only when the editor closes: until then version control shows no change, and an editor that crashes first loses the ids, so the next open mints others.
- An asset already in the project is written when the editor reads the project, at its first update after the project opens.
- An asset loaded later, or read again from its file after a script reload, is written at the next editor update.
- A change made while the author edits the asset in the inspector, such as a copied row or the inspector's Reset, only marks the asset dirty and reaches the file with the author's save.
- An asset whose file already holds its ids, and whose `OnValidateAsset` marks nothing while it loads, is not written.

## Revisions, duplicates and shared ids

A revision that `core revise` makes of a `StableIdAsset` definition is a copy with its own id, and approving it with `core approve` writes its content over the original and leaves the original's id unchanged.

A duplicated asset arrives holding the original's id, so the editor gives the copy a new id, logs a warning naming both paths and leaves the original alone. Before the copy is saved, the editor calls the copy's `OnDuplicated` override: a copy keeps its rows' ids unless that method mints new ones.

When two assets already in the project hold one id, as after a hand edit or a merge, neither can be told to be the copy, so the editor changes neither and logs an error naming both paths and the id. Both messages also give the id as the decimal number the asset file stores after `value:`, so a search of the project finds both files. Keep the asset other content refers to, then duplicate the other one and delete it: the duplicate gets a new id.

## Which assets the editor reads

The editor reads every file whose main object is a ScriptableObject and every .asset file whatever its main object. A `StableIdAsset` kept inside another kind of file, such as a prefab or a scene, is not read. An asset holding `StableId.None` in a package this project cannot save is not minted: the editor logs an error naming its path once, and the package's author opens it in the package's own project, where the id is written.

## Refer to another thing by its id

A `StableId` field that refers to another thing takes 16 hexadecimal digits typed or pasted in the inspector and refuses anything else. A field marked `[Immutable]` is shown and cannot be edited. One package refers to another package's thing by storing its `StableId` and resolves it through that package's `AssetRegistry<TEntry>`. When that package is not installed, nothing resolves the id and the field does nothing.

## Pack an id

`StableIdPacker` writes an id as 8 bytes and reads it back. `TryRead` answers false for a short span.

```csharp
StableIdPacker.Write(ref buffer, palette.Id);
```

To pack a reference to a registry entry, use `RegistryPacker`, described in [settings-and-registries.md](settings-and-registries.md). Another package's thing is referred to by its id through that package's `AssetRegistry<TEntry>`.

## Limits

- An asset made before Core 3.0 holds no id in its file. The first time the project opens with Core 3.0 or later, the editor mints one for each such asset and writes it to the file; one person opens the project once and commits the changed files before anyone else pulls. The README's Versions and upgrades section says more.
- A registry that finds two assets holding one id throws InvalidOperationException when it loads; keep the one other content refers to, then duplicate the other and delete it.
- In the editor session that imports `StableIdAsset` files in one import together with the scripts that define their types, as a package sample does, an asset that refers to them holds empty references and a registry built from them finds none, with no message. After the editor restarts they resolve.
- Ids are minted when something is authored, never while the game runs.
