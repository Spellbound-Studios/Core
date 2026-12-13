# Spellbound.Core

Core is the foundation every Spellbound package builds on. It gives a game and the packages it installs one vocabulary: logging through `Log` and its sinks, packing values into bytes for a save or the wire, stable hashes and instance ids, rolls from a `SeededStream`, steps of time from a `TickClock`, poses in a reference frame, the viewpoints a world wakes things around, the intent ledger a world keeps, observations measured against a budget, operations that a person, a console, an agent or the Unity command line can call, and the validation of what a designer or an agent authors. Core draws nothing and spawns nothing; a package that does builds on it.

## The pages

Each page says what one capability is for, names the type to reach first and shows how to use it.

- [Logging and sinks](logging.md)
- [Packing](packing.md)
- [Operations and the three hosts](operations.md)
- [Settings and registries](settings-and-registries.md)
- [Observation, budgets and the intent ledger](observation.md)
- [Participants, ticks, the clock and the seeded stream](participants-and-time.md)
- [Reference frames and poses](reference-frames.md)
- [Viewpoints](viewpoints.md)
- [The authoring contract, drafts and checks](authoring.md)
- [The stable hash and stable ids](stable-ids-and-hashing.md)
- [The testing assembly](testing.md)

The package's [README](../README.md) is the short tour, and [AGENTS.md](../AGENTS.md) is the dense reference for agents, with every operation of the group `core`.

## The assembly layout

- `Spellbound.Core`, in `Runtime`: the vocabulary above, with `CoreKit` as its front door. It references the engine alone.
- `Spellbound.Core.Pipeline`, in `Runtime/Pipeline`: the `spellbound_run` command of the Unity command line. It compiles only when a supported `com.unity.pipeline` is installed.
- `Spellbound.Core.Editor`, in `Editor`: editor only. It runs the validation of authored definitions, draws the Spellbound window and its pages, and adds the editor operations of the group `core`.
- `Spellbound.Core.Testing`, in `Testing`: the determinism and golden hash helpers other packages' tests use.
- `Spellbound.Core.Editor.Tests`, in `Tests/Editor`: the edit-mode tests, with the fixture assemblies they load beside them. `Spellbound.Core.Tests.DocumentationExamples`, in `Tests/Editor/DocumentationExamples`, compiles every code example of the README and these pages against Core's public types alone, as a game's own assembly would. In Core's own project `core help` lists the group `mygame`, from the example of declaring an operation, beside `core`; the fixtures' groups are unlisted, so `core help` shows them only with `--all`. `Spellbound.Core.Tests`, in `Tests/Runtime`, runs in play mode.

## Installing it

Add this line to `Packages/manifest.json`, replacing `<version>` with a released version from CHANGELOG.md, such as 3.1.0, so the line ends in `#v3.1.0`:

```
"com.spellboundstudios.core": "https://github.com/Spellbound-Studios/Core.git?path=/Packages/com.spellboundstudios.core#v<version>"
```

Core depends on the Unity engine and on two of Unity's built-in modules, IMGUI (`com.unity.modules.imgui`) and UI Toolkit (`com.unity.modules.uielements`), so a project that turned either module off gets it back when it installs Core.

Core recompiles whenever one of its scripts changes. On 2026-12-06, on the machine Wideboy (an AMD Ryzen 9 9950X3D with 62 GB of memory, Unity 6000.4.8f1), Core's own development project took a median of 7.5 seconds from a change to a script in `Spellbound.Core` to a finished recompile and domain reload. The five readings were 6.96, 7.49, 7.62, 7.70 and 7.06 seconds, each measured with the Unity command line as `recompile` followed by `recompile_status` polled until the new domain answered, so each reading also holds the command line's own round trips.

## Starting with it

`CoreKit` is the door to Core's services, and the plain types such as `Log`, `Packer` and `StableHash` are used on their own. A first operation line lists what the installed packages offer:

```csharp
var run = CoreKit.Operations.Run("core help", OperationCaller.Development(), ObservationContext.Discard);
Log.Info(run.Result.Text);
```

The same line runs from the Unity command line as `unity command spellbound_run --line "core help"`; Pipeline 0.9 and 0.10 spell the command `unity command spellbound run`, and `unity command --query spellbound` finds it. A package declares its own operations with `[assembly: OperationGroup(name, job)]` and `[Operation(name, description, effect)]`, its observations once as static fields through `CoreKit.Observations`, and what it is in the `Identity.asset` at its root.

A type that goes into a save or onto the wire implements `IPacker`; `CoreKit.Packing.TryPack(in value, destination, out written)` packs it into a buffer the caller owns without allocating, and `CoreKit.Packing.TryUnpack(bytes, out value)` reads it back and refuses a short payload or trailing bytes.

## Samples

`Benchmarks` times the packer writing and reading a million ints, floats, vectors and quaternions. Import it from the Package Manager and drop its `PackingBenchmark` prefab into a scene.
