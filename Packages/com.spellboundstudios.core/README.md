# Spellbound.Core

Core is the foundation every Spellbound package builds on, and a game can use it on its own. It gives the game and each installed package one vocabulary for logging, packing bytes, operations, settings, observations, time, identity and authored content.

## What Core is and is not

Core is a set of small parts that a game combines: logging through `Log` with the outputs the game chooses; packing values into bytes for a save file or the network; operations, one C# method that code, the Spellbound window and the Unity command line can all call; settings assets and registries of authored definitions; observations measured against budgets, and the intent ledger; participant ids, ticks, the tick clock and the seeded random stream; reference frames and poses; viewpoints; the authoring contract, which checks what a designer or an agent authors; the stable hash and stable ids; and test helpers in an assembly of their own.

Core draws and spawns nothing: it has no world-object framework, no in-game console and no chat window. It is not networking: Core packs bytes, and who receives them is the job of the game's networking layer. It holds no game's numbers: Core gives vocabulary and defaults, and every value a game tunes stays in the game.

## Install

Add this entry to `dependencies` in `Packages/manifest.json` to install Core from `main`:

```
"com.spellboundstudios.core": "https://github.com/Spellbound-Studios/Core.git?path=/Packages/com.spellboundstudios.core#main"
```

If your manifest pins `https://github.com/Spellbound-Studios/Core.git?path=/Packages/com.spellboundstudios.core#v3.4.1`, replace it with the `#main` address above. After Unity resolves the package, open Window > Spellbound > Overview. Update any scripts that invoked `Window/Spellbound` directly and recompile callers of `SpellboundWindow.MenuPath`.

Core needs Unity 6000.3 or newer. It depends on the Unity engine and on two of Unity's built-in modules, IMGUI (`com.unity.modules.imgui`) and UI Toolkit (`com.unity.modules.uielements`), so a project that turned either module off gets it back when it installs Core. Nothing else is installed with it.

To use Core's test helpers, add `Spellbound.Core.Testing` to the references of your own test assembly definition. That assembly compiles in the Editor when the Unity Test Framework is installed at version 1.1.0 or later and below 3.0.0, so nothing else in `Packages/manifest.json` changes.

## Front door

`CoreKit`, in `Spellbound.Core`, is the door to Core's services: `CoreKit.Operations` runs operation lines, `CoreKit.Settings` reads settings assets, `CoreKit.Packing` packs into buffers and reads payloads from the wire, `CoreKit.Observations` declares observations and makes the context of a world, `CoreKit.Time` starts tick clocks and `CoreKit.Intents` makes intent ledgers. The plain types are used on their own, without `CoreKit`: `Log`, `Packer` and `IPacker`, `StableHash` and `StableId`, `SeededStream`, `ReferenceFramePose` and `ViewpointRegistry`.

## The first five minutes

**Log one line.** `Log`, in `Spellbound.Core.Logging`, takes the place of `Debug.Log`:

```csharp
Log.Info("The game started.");
```

Each level compiles only when its define is set, and `Log.Error` always compiles. Create a Log Config with Create > Spellbound > Log Config, assign it under Edit > Project Settings > Spellbound, pick a level and press Apply, which writes the defines for the selected build target. That is your first settings asset. With none assigned, the Warning and Error lines that compile reach the Unity console.

**Declare an operation.** Name your group once, on your assembly:

```csharp
[assembly: OperationGroup("mygame", "Commands for development builds of my game.")]
```

Then mark a public static method on a static class, public, internal or nested and private:

```csharp
public static class TimeOperations {
    [Operation("time-scale", "Sets how fast game time runs.", OperationEffect.Writes)]
    public static string TimeScale(OperationContext context,
        [Argument("The new scale; 1 is normal speed.")] float scale) {
        if (context.DryRun) {
            return "Would set the time scale to " + scale + ".";
        }

        Time.timeScale = scale;
        return "Set the time scale to " + scale + ".";
    }
}
```

**Run it.** From code:

```csharp
var run = CoreKit.Operations.Run("mygame time-scale 0.5", OperationCaller.Development(),
    ObservationContext.Discard);
Log.Info(run.Result.Text);
```

In the editor, choose Window > Spellbound > Overview, then select Operations to list the operation, fill in its arguments and run it. From the Unity command line, when `com.unity.pipeline` is installed:

```bash
unity command spellbound_run --line "mygame time-scale 0.5"
```

Every answer starts with its status word: `succeeded`, `invalid`, `failed`, `refused` or `previewed`.

**Read your own settings.** A settings asset derives from `SettingsAsset`:

```csharp
public sealed class SoundSettings : SettingsAsset {
    public float musicVolume = 0.8f;
}
```

Edit > Project Settings > Spellbound now shows a row for it, where Create saves a new asset and Assign picks one. Code reads the assigned asset, or the class's own values when none is assigned:

```csharp
var sound = CoreKit.Settings.Get<SoundSettings>();
music.volume = sound.musicVolume;
```

**Pack a payload.** A type that goes into a save or onto the network implements `IPacker`:

```csharp
public struct HighScore : IPacker {
    public string name;
    public int points;

    public void Pack(ref Span<byte> buffer) {
        Packer.WriteString(ref buffer, name);
        Packer.WriteInt(ref buffer, points);
    }

    public void Unpack(ref ReadOnlySpan<byte> buffer) {
        name = Packer.ReadString(ref buffer);
        points = Packer.ReadInt(ref buffer);
    }
}
```

```csharp
var best = new HighScore { name = "Ada", points = 4200 };
var bytes = Packer.ToBytes(in best);

if (CoreKit.Packing.TryUnpack(bytes, out HighScore loaded)) {
    Log.Info(loaded.name + " scored " + loaded.points + ".");
}
```

## Logging and sinks

`Log` writes a line once and hands it to every registered sink, so one call can reach the Unity console, a file and the game's own console. The level is the floor at run time as well as at compile time. Core ships `UnityConsoleSink`, `FileSink`, `CallSiteLogSink`, `TallyingLogSink` and `RecordingLogSink`; a game's own output implements `ILogSink` as a public class with a parameterless constructor, and the Log Config's inspector then lists it. Code that belongs to a world passes its `ObservationContext` first, so each line names its world.

```csharp
var recording = new RecordingLogSink(LogLevel.Verbose);

using (Log.AddScopedSink(recording, CoreKit.Settings.Get<LogConfig>(), LogLevel.Verbose)) {
    Log.Error(world, "The save file could not be read.");
}
```

More: [Documentation~/logging.md](Documentation~/logging.md).

## Packing

Packing turns a value into little-endian bytes and back, for the save format and the network. `IPacker` and the `Packer` reads and writes are the first thing to reach for; `CoreKit.Packing` adds packing into a buffer you own, pooled packing that allocates nothing after warm-up, wire reads that refuse short or oversized payloads, the layout fingerprint and the delta between two payloads. `BitWriter` and `BitReader`, used on their own, pack bits, varints and quantized values into a span.

```csharp
using (var pooled = CoreKit.Packing.PackPooled(in best)) {
    saveFile.Write(pooled.Bytes);
}

var layout = CoreKit.Packing.Fingerprint(typeof(HighScore));
```

The fingerprint is one number over a layout's field types, order and encoding, never its names, so a store can key saved bytes by it and notice when a layout changed. `PackedLayoutFingerprint.ReferenceLayoutFingerprint` pins what the fingerprint gives for one fixed layout, so a change to the fingerprint itself shows as a change to that value. More: [Documentation~/packing.md](Documentation~/packing.md).

## Operations and the three hosts

An operation is a public static method that is also a line of text, so one declaration serves three hosts: code through `CoreKit.Operations`, the Spellbound window's Operations page, and the Unity command line through `spellbound_run`. A line is `<group> <operation> [arguments]`, and `--name value` sets an argument by name.

```csharp
var about = await CoreKit.Operations.Run("core about", OperationCaller.Development(),
    ObservationContext.Discard).AsTask();
```

- `OperationEffect.Destroys` is refused without `--confirm`, and `--dry-run` sets `OperationContext.DryRun` and answers `previewed`.
- An operation that returns a task completes later; `OperationRun` is a yield instruction a Play Mode test can yield.
- `IArgumentParser<T>` teaches the line a new argument type, and `IResultRenderer` changes how a result becomes text.
- `core help`, `core about`, `core history` and `core stats` ship with Core, and lists take `--offset` and `--limit`.
- `OperationSettings`, assigned under Project Settings > Spellbound, switches on tracing, turns groups off and sets the limits.
- On the command line a line that does not bind, fails or is refused exits 6, and `--result-only` prints the result alone. `unity command --query spellbound` finds the command when a Pipeline version spells it differently.

More: [Documentation~/operations.md](Documentation~/operations.md).

## Settings and registries

A settings asset is a ScriptableObject that derives from `SettingsAsset` and is assigned under Edit > Project Settings > Spellbound; a player build carries the assigned assets with no code of yours. A registry is a list of authored definitions that code finds by name or by stable id: its entries asset derives from `RegistryEntries<TEntry>`, in a file of its own, and `AssetRegistry<TEntry>` reads it.

```csharp
public sealed class ColorPaletteEntries : RegistryEntries<ColorPalette> { }
```

```csharp
var palettes = AssetRegistry<ColorPalette>.FromEntriesAsset<ColorPaletteEntries>(palette => palette.name);
var warm = palettes.Get("Warm");
```

The entries asset's Refresh button lists every definition of its type under Assets, and a build warns once for each definition no entries asset lists or excludes. More: [Documentation~/settings-and-registries.md](Documentation~/settings-and-registries.md).

## Observation, budgets and the intent ledger

A package declares what it measures once, as static fields, and reports each measurement into the `ObservationContext` of the world it belongs to. A world makes its context with `CoreKit.Observations.CreateContext` and disposes it when the world ends. A cost carries a budget, so a tool or a test can see when something runs over.

```csharp
public static class PaletteObservations {
    public static readonly Cost Blend = CoreKit.Observations.Cost("mygame.palette.blend",
        "Time to blend two colour palettes.", ObservationUnit.Milliseconds, 0.5, 0);
}
```

```csharp
using (PaletteObservations.Blend.Measure(world)) {
    BlendPalettes();
}
```

`core observations` lists the readings of a live world. The intent ledger, an `IntentLedger` made by `CoreKit.Intents`, tells a world whether a participant's numbered intent was applied already, so a repeated intent is answered from its receipt and never applied twice. More: [Documentation~/observation.md](Documentation~/observation.md).

## Participants, ticks, the clock and the seeded stream

A `ParticipantId` is an opaque id for whoever acts, never a connection or a platform type. A `Tick` is one step of simulated time at a `TickRate`, a `TickClock` advances every fixed step, and a `SeededStream` gives the same rolls from the same seed on every machine.

```csharp
var dice = new SeededStream(42);
var roll = dice.NextInteger(1, 7);
var clock = CoreKit.Time.StartClock(TickRate.PerSecond(30), gameObject.scene, world);
clock.Stepped += tick => Simulate(tick);
```

More: [Documentation~/participants-and-time.md](Documentation~/participants-and-time.md).

## Reference frames and poses

A reference frame is anything that carries poses with it, such as a moving platform. A `ReferenceFramePose` is a position and rotation inside one frame, and `IReferenceFrame` turns it into a world pose and back.

```csharp
var onPlatform = ReferenceFramePose.FromWorld(new Pose(position, rotation), platform);
var inWorld = onPlatform.ToWorld(platform);
```

A `ReferenceFrameDirectory` finds a frame by its id. More: [Documentation~/reference-frames.md](Documentation~/reference-frames.md).

## Viewpoints

A viewpoint is a place a world wakes things around, such as a player's camera. A `ViewpointRegistry` is made per world and holds each `Viewpoint` with its position, a collision radius and a detail radius.

```csharp
var viewpoints = new ViewpointRegistry();
var camera = viewpoints.Add(Vector3.zero, 1f, 120f);
viewpoints.Move(camera, new Vector3(0f, 0f, 10f));
```

Its `All` span reads without allocating, and its `Added`, `Moved` and `Removed` events tell a system what changed. More: [Documentation~/viewpoints.md](Documentation~/viewpoints.md).

## The authoring contract, drafts and checks

A definition a designer or an agent authors implements `IAuthoredDefinition` and writes its findings into a `ValidationReport`. The editor runs it in the inspector, on save, and through `core validate`; another package adds a check to your type with `IDefinitionCheck<T>` and `RegisteredDefinitionCheckAttribute`.

```csharp
public sealed class ColorPalette : StableIdAsset, IAuthoredDefinition {
    public Color[] colors = new Color[0];

    public void Validate(ValidationReport report) {
        if (colors.Length == 0) {
            report.Error("mygame.empty-palette", "A palette needs at least one colour.", "colors");
        }
    }
}
```

A draft waits in the drafts folder, Assets/Drafts by default, until `core approve` moves it into the project, and `core approve` is refused while the draft has an error. `core drafts` lists the drafts and `core revise` copies an approved definition back into a draft. More: [Documentation~/authoring.md](Documentation~/authoring.md).

## The stable hash and stable ids

`StableHash` gives the same number for the same bytes or text on every machine. A `StableId` is a 64-bit id an authored thing is given once, when it is created, and keeps for life; an asset that derives from `StableIdAsset` holds its own, which the editor mints on its first save, and a duplicate of the asset gets a new one.

```csharp
var key = StableHash.Fnv1A64("palette.warm");
var id = palette.Id;
```

Minting is an authoring act: code that must agree on two machines reads ids and never calls `StableId.Mint`. A rename, a move, a reimport or the inspector's Reset keeps an asset's id, and a revision approved with `core approve` keeps the original's. A duplicate gets a new id and a warning naming both files, and two assets already in the project that hold one id are both left as they are, with an error naming both. An id the editor gives an asset that arrives in the project or is already there reaches the file with no save step, except in a file that arrives in one import with the script that defines its type, as from a package sample, whose id reaches the file when the editor closes. An asset with a list of rows calls `StableIdRows.EnsureUnique` from its OnValidateAsset override and marks itself dirty when that changes a row, and another package's thing is referred to by its id through that package's `AssetRegistry<TEntry>`. More: [Documentation~/stable-ids-and-hashing.md](Documentation~/stable-ids-and-hashing.md).

## The testing assembly

`Spellbound.Core.Testing` holds the helpers other packages' tests use: `GoldenHash` and `DeterminismAssert` pin a deterministic result to one number, `GuardTripping` trips observation guards, and `DeterministicFloatModeScan` reports a named job whose source does not ask for deterministic floats.

```csharp
var hash = GoldenHash.Start().Append(new SeededStream(7).NextUnsigned());
DeterminismAssert.GoldenHash(expectedHexadecimal, hash, "the first roll of seed 7");
```

More: [Documentation~/testing.md](Documentation~/testing.md).

## The editor

- Window > Spellbound > Overview opens the Spellbound window. Its Operations page lists, fills in and runs every operation; a package adds a page with a class that derives from `WindowPage` and carries `WindowPageAttribute`.
- Edit > Project Settings > Spellbound shows one row per settings type in the project, with its package and its assigned asset or the word Defaults.
- Create > Spellbound makes Core's settings assets: Log Config, Operation Settings, Observation Settings, Intent Ledger Settings, Guard Policy, Editor Look Settings and Package Identity.
- The inspector of an authored definition shows its report with a Run checks button, and the Log Config inspector writes the log defines with Apply.
- `EditorLook.Dress` gives an editor window or inspector the installed look; Core ships no theme of its own.

## Where things are

| Path | What it holds |
|---|---|
| Runtime | `Spellbound.Core`, everything above, with `CoreKit` as its front door. It references the engine alone. |
| Runtime/Pipeline | `Spellbound.Core.Pipeline`, the `spellbound_run` command, compiled only with a supported `com.unity.pipeline`. |
| Editor | `Spellbound.Core.Editor`: the Spellbound window, the settings page, the inspectors and the editor operations. |
| Testing | `Spellbound.Core.Testing`, the test helpers. |
| Tests/Editor, Tests/Runtime | Core's own edit-mode and play-mode tests. |
| Samples~/Benchmarks | A sample that times the packer; import it from the Package Manager's Samples tab. |
| Documentation~ | The documentation index and one page per capability. |
| AGENTS.md | The dense reference for agents, with the operations and dependencies generated from the code. |
| CHANGELOG.md | Every release and what it changed. |
| Surface.txt | Every public type and member, so a change to the public surface shows in review. |

## Versions and upgrades

Core follows semantic versioning, and nobody types a version. Each pull request title says what kind of change it is: `fix` releases a patch, `feat` a minor version, and a `!` before the colon a major version. Core releases from `main` alone: each releasing merge writes the version into package.json, adds the entry to CHANGELOG.md and tags `v<version>`.

Names removed or renamed from 1.x to 2.0:

| 1.x | 2.0 |
|---|---|
| ResourceRegistry, read from a Resources folder | `AssetRegistry<TEntry>`, read from a `RegistryEntries<TEntry>` asset |
| ObjectPool in Spellbound.Core.ObjectPooling | Unity's `UnityEngine.Pool.ObjectPool<T>`, with `PoolExtensions.Prewarm` |
| The console assembly Spellbound.Core.Console and its commands | Operations: `OperationGroupAttribute`, `OperationAttribute` and `CoreKit.Operations` |
| The world-object framework: ObjectPreset, PresetRegistry, ObjectParent, TransformData | The WorldObjects package |
| LogConfig.logFileName | `LogConfig.processName` |
| LogConfigEditor | `LogSettingsInspector` |
| A Log Config in a Resources folder | A Log Config assigned under Project Settings > Spellbound |
| The Packer reads and writes ending in Bitwise | The `Packer` reads and writes of the same name without it |

Names removed or renamed from 2.0 to 3.0:

| 2.0 | 3.0 |
|---|---|
| HashedScriptableObject, with its Guid and Hash | `StableIdAsset`, with `StableIdAsset.Id` |
| HashedAssetTools and Tools > Spellbound > Restamp All Hashed Assets | Nothing: the editor mints ids |
| AssetRegistry GetHash and TryGetHash | `AssetRegistry<TEntry>.GetId` and `AssetRegistry<TEntry>.TryGetId` |
| The 32-bit hash forms of Get, TryGet, Contains, GetName and TryGetName | The `StableId` forms of the same names |
| AssetRegistry as an IRegistry | `IStableIdRegistry<TEntry>` |

`RegistryPacker` writes an entry as its 8-byte id where 2.0 wrote a 4-byte hash, so data saved through `RegistryPacker` with 2.0 does not load and is saved again. An asset that existed before 3.0 holds no id in its file. The first time the project is opened with Core 3.0 or later, the editor mints an id for every such asset and writes it to the asset's file as soon as it has read the project, with no save step; the guid and hash lines a 2.0 asset file holds leave the file when it is written. One person opens the project once, waits for the editor to finish loading and commits the changed asset files before anyone else pulls, so two machines do not mint different ids for one asset. The next open reads the same ids and writes nothing.

## Rules

The binding rules are the rulebook at https://github.com/Spellbound-Studios/Roadmap/blob/main/Rulebook.md. The ones a game meets first:

- Log through `Log`, never through `Debug.Log`.
- A script branches on the first word of an operation's result; the words after it are for people and agents.
- Nothing per frame or per tick goes through an operation: the host reads, parses and allocates on every call.
- An observation key is declared once, by one package, as a static field of a class that holds only declarations.
- Ids are minted when something is authored, never while the game runs.
