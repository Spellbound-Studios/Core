# The testing assembly

`Spellbound.Core.Testing` holds the helpers a package's own tests use to prove a result is the same on every machine and every run, and to drive Core's observation guards. It compiles only in the Editor and only when the Unity Test Framework is installed, so it never reaches a player build.

The type to reach first is `GoldenHash`, in `Spellbound.Core.Testing`, checked with `DeterminismAssert`.

## Reference the assembly

Add `Spellbound.Core.Testing` to the references of your test assembly definition. It compiles when the Unity Test Framework is installed at version 1.1.0 or later and below 3.0.0, so nothing else in Packages/manifest.json changes.

## Pin a result to one number

A golden hash folds every value a deterministic run produces into one 64-bit number. `GoldenHash.Start` begins one, and each `Append` returns the hash with one more value: whole numbers, floats, doubles, text, bytes or a native array. `DeterminismAssert.GoldenHash` fails the test with the region's name and both values when the number differs.

```csharp
var stream = new SeededStream(7);
var hash = GoldenHash.Start();

for (var roll = 0; roll < 100; roll++) {
    hash = hash.Append(stream.NextInteger(1, 7));
}

DeterminismAssert.GoldenHash(expectedHexadecimal, hash, "a hundred rolls of seed 7");
```

To find the golden value the first time, run the test with any value: the failure names the actual one as 16 hexadecimal digits, `0x` first. Check that the run is right before pinning it. The expected value is read with or without `0x`, and text that is not a 64-bit hexadecimal number throws ArgumentException.

## Trip the guards

A guard watches a condition a system checks each step. While the condition keeps failing, the guard answers `GuardVerdict.Repair` a few times and then `GuardVerdict.Hold`, which tells the system to stop and wait. `GuardTripping.Trip` checks one guard as failing until it holds and returns how many checks that took. `GuardTripping.TripAll` trips every guard a package declared and returns how many it tripped, so a test can prove the package behaves when its guards hold.

```csharp
using (var world = CoreKit.Observations.CreateContext("guard test")) {
    var tripped = GuardTripping.TripAll("mygame", world);
    Assert.Greater(tripped, 0);
}
```

`Trip` throws InvalidOperationException when the guard still does not hold after 65,536 failing checks, which means its policy never holds. Both throw for a null guard or context, and `TripAll` throws ArgumentException when no package is named.

## Find a job without deterministic floats

Burst jobs that must give the same result on every machine are compiled with `FloatMode.Deterministic`. `DeterministicFloatModeScan.Check` reads the sources under a folder and returns a `ValidationReport` with the error `core.float-mode-missing` for each named job declared without it, and `core.float-mode-job-missing` for a name no source declares.

```csharp
var report = DeterministicFloatModeScan.Check(new[] { "MoveShipsJob" }, "Assets/MyGame/Jobs");
Assert.IsFalse(report.HasErrors, report.ToText());
```

## Limits

- The assembly is editor only, so a test assembly that runs in a player build cannot reference it.
- A golden hash is only as steady as what goes into it. Append values from a seeded stream and from ticks, never from the clock on the wall or the frame count.
- `DeterministicFloatModeScan` reads source text. It finds a job by its `struct` name and reads the attributes written just above it, so a job declared in a file outside the folder is reported as missing.
- `GuardTripping.Trip` checks once per tick, starting from the tick it is given.

## Other helpers for tests

These live in the main assembly, so a test uses them without the testing assembly:

- `RecordingLogSink`, with `Log.AddScopedSink` and `Log.SuspendSinks`, checks what code logged; see [logging.md](logging.md).
- `CoreKit.Settings.Override` puts other settings in place for a test; see [settings-and-registries.md](settings-and-registries.md).
- `ObservationContext.Discard` lets a test call a door that reports without keeping a world.
- An `OperationRun` is a yield instruction, so a Play Mode test can yield an operation until it finishes; see [operations.md](operations.md).
