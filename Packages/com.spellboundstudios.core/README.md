# Spellbound.Core

Core gives every package one vocabulary: logging, packing bytes, identity, seeded random streams, ticks, reference frames, budgets, operations and validation of authored content.

## Install

Add this line to `Packages/manifest.json`, replacing `<version>` with a release tag:

```
"com.spellboundstudios.core": "https://github.com/Spellbound-Studios/Core.git?path=/Packages/com.spellboundstudios.core#v<version>"
```

The Spellbound window in Core installs it for you.

To use Core's test helpers, add `Spellbound.Core.Testing` to the references of your own test assembly definition. That assembly compiles in the Editor when the Unity Test Framework is installed at version 1.1.0 or later and below 3.0.0, so nothing else in `Packages/manifest.json` changes.

## Front door

`CoreKit` is the entry point to everything this package offers.

## Operations

An operation is a public static method that is also callable as a line of text, so one declaration serves C#, a console, an editor window and an agent on the Unity command line.

```csharp
[assembly: OperationGroup("mygame", "Match commands for development builds.")]

public static class MatchOperations {
    [Operation("gold", "Adjusts your own gold purse. Negative amounts subtract.", OperationEffect.Writes)]
    public static string Gold([Argument("Amount to add; negative subtracts.")] int amount) {
        return "Adjusted your gold by " + amount + ".";
    }
}
```

Run a line from anywhere:

```csharp
var run = CoreKit.Operations.Run("mygame gold 50", OperationCaller.Development(), ObservationContext.Discard);
Debug.Log(run.Result.Text);
```

- A line is `<group> <operation> [arguments]`. `mygame gold 50` and `mygame gold --amount 50` are the same call. When an operation name is unique across the installed groups the group may be left out.
- The first word of every result is its status: `succeeded`, `invalid` (the line did not parse or bind), `failed` (a valid call found a fault), `refused` (not allowed now or by this caller) or `previewed` (a dry run).
- `OperationEffect.Destroys` is refused without `--confirm`. `--dry-run` sets `OperationContext.DryRun` and answers `previewed:`; a writing or deleting operation that takes no `OperationContext` cannot preview, so `--dry-run` on it is refused as `invalid:` instead of running it, and its refusal without `--confirm` says only "Add --confirm to apply".
- `Audience` is an open string, default `developer`; a caller holds a set of audiences and `anyone` is held by everyone. `Availability` refuses an operation outside edit or play mode with the Unity CLI command to run first.
- A parameter of type `OperationContext` is filled by the host, never parsed: `DryRun`, `Confirmed`, `Caller`, `Host`, `Observations` (the context the run was given), a cancellation token and `Report(line)` for progress.
- An operation that returns a `Task` or `Task<T>` completes later; `OperationRun` is a `CustomYieldInstruction` a Play Mode test can `yield return`, and `AsTask()` awaits it.
- Teach the line a new argument type with a class marked `[ArgumentParser]` that implements `IArgumentParser<T>`; change how a returned value becomes text with `[ResultRenderer]` and `IResultRenderer`. Both are found in marked assemblies, so there is no startup call.
- `core help`, `core help --group <name>`, `core about`, `core history` and `core stats` ship with Core.
- A group declared `[assembly: OperationGroup("name", "job", Listed = false)]` is left out of `core help` and of the suggestion for an unknown line; `core help --all` lists every group, the unlisted ones included, with every operation and its arguments.
- `OperationSettings` is optional. Create it with Create > Spellbound > Operation Settings and assign it under Project Settings > Spellbound to switch on tracing, disable groups or change the limits.
- With `com.unity.pipeline` installed, the Unity command line runs any line through one command: `unity command spellbound_run --line "core help"` (Pipeline 0.9 and 0.10 spell it `unity command spellbound run`; find it with `unity command --query spellbound`). A line that does not bind, fails or is refused comes back as a failed command, exit 6, whose message carries the status word after Pipeline's own prefix: a deleting operation run without `--confirm` prints `Command Execution Failed. refused: this operation deletes data`, with the way forward on the next line. Pass `--result-only` to print the result alone as one JSON string whose line breaks are escaped as `\n`, as in `"succeeded: <first line>\n<second line>"`. The bridge compiles only for the Pipeline versions its assembly definition names, and Core.Editor writes one console line when the installed Pipeline is outside them.
- A line run on the Unity command line records its observations, such as its group's `<group>.operations` cost, into the one live world; pass `--world <name>` to choose one when several are live, where it otherwise records nowhere. The command's `--world` chooses where the line records; an operation's own `--world` argument, such as `core observation`'s, stays inside the line. A `--world` that is not live is refused as `invalid:` with the live worlds listed.
- Every package ships `AGENTS.md` at its root with the headings Purpose, Front door, Rules, Not for, Gaps and Ledger. `core context` lists the installed packages; `core context --package <group>` prints one package's file with its generated operation block refreshed; `core context-install --target Skill` (or `Agents`, `Claude`) writes the stub that tells an agent how to reach the packages, built from the installed operations and stamped `<!-- spellbound:context <hash> core-context <version> -->`, and `core context` names a stub whose Core version or text is out of date with the `core context-install --target <target>` line that rewrites it; `core ledger` prints every package's Ledger rows.
- `core unity-ledger` checks the Ledger rows of every installed package and of this project, and `--package <id>` checks one installed package alone. A verdict is Moved, Builds on, Keeps, Watch or Decided: Decided is a move that is decided and not yet made, whose row passes only when its type resolves here. Only a Moved row whose type left this project carries an Evidence entry that reads "now lives at" followed by the full type name, and the row passes only when that type resolves here.

## Viewpoints

`Spellbound.Core.Viewpoints` holds the viewpoints a world wakes things around. One `ViewpointRegistry` is made per world instance and holds nothing static; each `Viewpoint` carries its `ViewpointId`, its position, its collision radius and its detail radius. `Add(position, collisionRadius, detailRadius)` issues ids from 1 in each registry and never reuses one; `Move(id, position)` and `Update(id, position, collisionRadius, detailRadius)` answer false for an unknown id, and `Remove(id)` answers false the second time. A radius below zero or not finite, or a position with a component that is not finite, throws `ArgumentOutOfRangeException`. `All` is a span over the registry's packed array and reads without allocating; its order is not the order of adding, and a span taken before an `Add` or a `Remove` is no longer valid. `Read(list)` fills a caller-owned list. `Added`, `Moved` (raised by `Move` and by `Update`) and `Removed` each pass the viewpoint as `in Viewpoint`. A viewpoint crossing worlds is removed from one registry and then added to the other.

## Settings assets

A settings asset is a ScriptableObject that derives from `SettingsAsset`, such as `LogConfig` or `OperationSettings`. Code reads one with `CoreKit.Settings.Get<T>()`, which returns the assigned asset or, with none assigned, one kept default holding the class's own values. `CoreKit.Settings.TryGet<T>(out T settings)` answers false for that default. `CoreKit.Settings.Changed` reports the settings type and its new instance whenever the asset in use changes, and `CoreKit.Settings.Override<T>(instance)` puts another instance in place for a test until the returned scope is disposed. The logger is ready before any settings arrive: until a `LogConfig` is applied or a sink is registered, `Log` writes Warning and Error lines to the Unity console and drops lower levels.

Project Settings > Spellbound shows one row per settings type in the project, with its owning package and its assigned asset or the word Defaults. Create saves a new asset, in Assets/Settings unless another folder is chosen, and Assign picks an existing asset from any folder. In the editor, only the asset assigned on that page counts.

A player build carries the assigned assets in a settings manifest that Core's build step makes for that build, adds to the preloaded assets and deletes when the build ends. When the player starts, the manifest hands each asset to `CoreKit.Settings` under the settings type it was assigned to, so a settings type needs no code of its own for a build.

A registry of definitions reads an entries asset, a `RegistryEntries<TEntry>` subclass declared in its own file, assigned on the same page. Its Refresh button lists every definition of the entry type under Assets, leaving out Assets/Samples, packages and the definitions in its Excluded list, and a build warns once for each definition that no entries asset lists or excludes.

## Stable ids

A `StableId`, in `Spellbound.Core.StableIds`, is a 64-bit id an authored thing is given once, when it is created, and keeps for life. It is written as 16 hexadecimal digits, and `StableId.None`, all zeros, means no id. `StableId.Mint()` draws a random id other than None. Minting is an authoring act, so code that must give the same result on two machines reads ids and never mints them.

An asset that derives from `StableIdAsset` holds its own id. The editor mints it when the asset is first saved, and a rename, a move, a reimport, a lost .meta file, the inspector's Reset or a preset leaves it unchanged. The inspector shows it and does not let it be edited. An asset that holds a list of rows gives each row a `StableId` field and calls `StableIdRows.EnsureUnique` from its OnValidateAsset override, which mints an id for a row holding None and for the later of two rows holding one id, as when a list grows by copying its last row. Row ids are unique inside their asset. The override marks the asset dirty when `EnsureUnique` changes a row, because that mark is how the editor learns that the row ids changed:

```csharp
#if UNITY_EDITOR
if (StableIdRows.EnsureUnique(rows, row => row.id, (row, id) => { row.id = id; return row; }) > 0)
    UnityEditor.EditorUtility.SetDirty(this);
#endif
```

Two kinds of change reach the asset's file with no save step: an id the editor assigns when a file arrives or when it reads the project, and an id or row ids minted while an asset loads, because Unity drops the dirty mark of a change made during a load and nothing else would save it. A file that arrives in the project is written while it is imported. An asset already in the project is written when the editor reads the project, at its first update after the project opens. An asset loaded later, or read again from its file after a script reload, is written at the next editor update. A change made while the author edits the asset in the inspector, such as a copied row or the inspector's Reset, only marks the asset dirty and reaches the file with the author's save. An asset whose file already holds its ids, and whose OnValidateAsset marks nothing while it loads, is not written.

A revision that `core revise` makes of a `StableIdAsset` definition is a copy with its own id, and approving it with `core approve` writes its content over the original and leaves the original's id unchanged.

A duplicated asset arrives holding the original's id, so the editor gives the copy a new id, logs a warning naming both paths and leaves the original alone. Before the copy is saved, the editor calls the copy's OnDuplicated override: a copy keeps its rows' ids unless that method mints new ones. When two assets already in the project hold one id, as after a hand edit or a merge, neither can be told to be the copy, so the editor changes neither and logs an error naming both paths and the id. Both messages also give the id as the decimal number the asset file stores after `value:`, so a search of the project finds both files. The author keeps the asset other content refers to, duplicates the other one and deletes it, and the duplicate gets a new id.

The editor reads every file whose main object is a ScriptableObject and every .asset file whatever its main object. A `StableIdAsset` kept inside another kind of file, such as a prefab or a scene, is not read. An asset holding None in a package this project cannot save is not minted: the editor logs an error naming its path once, and the package's author opens it in the package's own project, where the id is written.

A `StableId` field that refers to another thing takes 16 hexadecimal digits typed or pasted in the inspector and refuses anything else. A field marked `[Immutable]` is shown and cannot be edited. The asset's own id can be selected and copied but not edited. One package refers to another package's thing by storing its `StableId` and resolves it through that package's `AssetRegistry<TEntry>`. When that package is not installed, nothing resolves the id and the field does nothing.

### Upgrading from 2.0

The 2.0 types HashedScriptableObject, with its Guid and Hash, and HashedAssetTools, with its Tools > Spellbound > Restamp All Hashed Assets menu, are removed, and a definition derives from `StableIdAsset` in their place. `AssetRegistry<TEntry>` takes a `StableId` as its key wherever it took a hash: GetHash and TryGetHash are now `GetId` and `TryGetId`, and `Get`, `TryGet`, `Contains`, `GetName` and `TryGetName` take a `StableId`. `AssetRegistry<TEntry>` is no longer an `IRegistry<TEntry>` and implements `IStableIdRegistry<TEntry>`. `RegistryPacker` writes such an entry as its 8-byte id where 2.0 wrote a 4-byte hash, so data saved through `RegistryPacker` with 2.0 does not load and is saved again. An asset that existed before the upgrade holds no id in its file.

The first time the project is opened with this version of Core, the editor mints an id for every such asset and writes it to the asset's file as soon as it has read the project, with no save step. The guid and hash lines a 2.0 asset file holds leave the file when it is written. One person opens the project once, waits for the editor to finish loading and commits the changed asset files before anyone else pulls, so two machines do not mint different ids for one asset. The next open reads the same ids and writes nothing.

## Rules

The binding rules are the rulebook at https://github.com/Spellbound-Studios/Roadmap/blob/main/Rulebook.md
