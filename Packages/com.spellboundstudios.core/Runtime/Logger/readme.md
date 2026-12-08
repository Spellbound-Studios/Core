# Spellbound Logging

A compile-time stripped, sink-based logging system for Unity. Log calls are removed from the binary entirely when disabled: zero IL, zero cost. When enabled, output routes to any combination of sinks: Unity Console, file, in-game console, or your own.

## Setup

1. Create the config asset: **Create > Spellbound > Log Config**.
2. Assign it under **Edit > Project Settings > Spellbound**. It can live in any folder under any name.
3. Select a log level, enable your sinks, and click **Apply**.

The logger reads the assigned asset through `CoreKit.Settings` when play starts and in edit mode, and an asset assigned later takes effect at once. With none assigned, the log runs at Warning to the Unity console and one line in the console says so when play starts. The logger is ready before any settings arrive: until a `LogConfig` is applied or a sink is registered, `Log` writes Warning and Error lines to the Unity console and drops lower levels; log settings at Error leave the Warning lines out, as the developer chose.

## Usage

```csharp
Log.Info("Player connected successfully.");
Log.Warn($"No scriptable object found - fallback to default");
Log.Error($"Failed to load chunk at {coord}");
Log.Debug($"Tick {tick}: processing {entityCount} entities");
```

Code that belongs to a world passes the world's `ObservationContext` first, so every output knows which world the line came from; a line logged without one names the world `editor`:

```csharp
Log.Error(world, $"Failed to load chunk at {coord}");
```

Output is in the form of time, world, level, source file, method name, and line number:

```
[2026-04-17 14:32:01.123] [server] [Error] [ChunkManager.AddChunk:84] Failed to load chunk at 0, 1, 0.
```

The Unity console line leaves out the time and level: `[server] [ChunkManager.AddChunk:84] Failed to load chunk at 0, 1, 0.`

## Log Levels

| Level | Behavior |
|-------|----------|
| **Verbose** | Compiles everything. No `Log.Verbose()` method exists; this is a config-only setting. |
| **Debug** | Compiles Debug, Info, Warning, Error. |
| **Info** | Compiles Info, Warning, Error. |
| **Warning** | Compiles Warning, Error. |
| **Error** | Error only. All other calls stripped. Error can never be stripped. |
| **None** | Equivalent to Error. |

The level is also the floor at run time: `Log` drops a line below the assigned log settings' `globalLevel` before any sink sees it, whatever the sink's own level, so log settings at Warning with a sink at Verbose write no Info line. `None` lets errors through, as `Error` does. With no log settings assigned, each sink keeps its own level.

## How Stripping Works

Each method on `Log` is decorated with `[Conditional("SPELLBOUND_LOG_X")]`. When the symbol is absent, the C# compiler removes the call (including argument evaluation and string interpolation) from the IL. The Apply button in the config inspector writes the appropriate symbols via `PlayerSettings.SetScriptingDefineSymbols`.

## Per-Sink Filtering

Each sink has its own filter level dropdown in the config, a second gate under the run-time floor.

Example: global set to **Debug**, File sink filtered to **Debug**, Unity Console filtered to **Warning**, a game's own console sink filtered to **Error**. All calls compile, but each sink only receives what you want it to.

## Built-In Sinks

- **Unity Console**: routes to `Debug.Log` / `LogWarning` / `LogError`.
- **File**: writes `spellbound.<process name>.log` in `Application.persistentDataPath` on a background thread, adding to the end of the file, so a host and a client on one machine keep their own files and a later run appends. When a line would take the file past `maximumFileBytes` on the log settings, 16,777,216 bytes by default and never under 65,536, the file moves to `spellbound.<process name>.1.log`, that one to `.2`, the old `.2` is deleted and a new file starts, so three files are kept. When a file sink starts, it deletes the process id files (`spellbound.<process id>.log` and their `.1` and `.2`) in its folder last written more than seven days ago. `LogBootstrap.LogFilePath` is the path of the newest open log file, or null when no file sink is open. Two processes of one build read the same log settings, so `processName` there cannot tell a host from a client: give each process its own name through `LogBootstrap.ProcessName`. A second process that opens a file another process holds fails to initialize. Set `LogBootstrap.ProcessName` at boot (before play starts, for example from a `RuntimeInitializeLoadType.SubsystemRegistration` method) or `processName` on the log settings; the bootstrap's name wins. With neither, the file is `spellbound.editor.log` in the editor and `spellbound.<process id>.log` in a player. The queue holds at most `fileQueueLimit` lines: a logging call never waits for the writer, and a line past the limit, or one that reaches the sink after it is disposed, is dropped and counted. The count is for the whole process; the next line logged on the main thread sets it as the gauge `core.log.dropped_lines` on every live world, and a line logged on another thread never touches a world. Once a call site has logged, a line allocates nothing on the way to the file.

An in-game console is a game's own log sink: the game implements `ILogSink` for it, as below.

## Creating a Custom Sink

Implement `ILogSink` as a public, top-level type with a parameterless constructor. It will be discovered automatically via reflection and appear in the config inspector. Nested and internal sinks, and sinks whose constructor takes arguments, are never discovered, so they stay out of the inspector and out of user config assets.

```csharp
public class TelemetrySink : ILogSink {
    public string DisplayName => "Example";

    public void Initialize(LogConfig config) {
        // Your initialization
    }

    public void Emit(LogLevel level, string world, string source, string message, string member, int line,
        UnityEngine.Object context) {
        // Your example code
    }
}
```

Sinks with external dependencies that require constructor arguments should skip the parameterless constructor. They won't appear in the config inspector, so register them manually in your own bootstrap:

```csharp
Log.AddSink(new MyComplexSink(apiKey, endpoint), config, LogLevel.Warning);
```

## Temporary Sinks

`Log.RemoveSink` unregisters a sink by instance and returns whether it was registered. `Log.AddScopedSink` returns a disposable that removes it again, so a sink can be attached for the life of a `using` block and nothing leaks into the rest of the session.

```csharp
var sink = new RecordingLogSink(LogLevel.Error);

using (Log.AddScopedSink(sink, config, LogLevel.Verbose)) {
    RunTheThingThatShouldFail();
    Assert.AreEqual(1, sink.CountOf(LogLevel.Error));
    Assert.IsTrue(sink.Contains(LogLevel.Error, "chunk load failed"));
}
```

`RecordingLogSink` keeps entries in memory instead of writing them anywhere, which is what lets a test assert that code reported an error. Its constructor takes a minimum level, so it is not reflection-discoverable and never appears in the config inspector. `Entries`, `Count`, `CountOf`, `Contains`, and `Clear` are the reading surface, and it is safe to emit into from background threads.

Removal does not dispose the sink. Sinks that hold resources, like `FileSink`, are still the caller's to dispose.

To mute sinks you do not hold a reference to, such as the ones `LogBootstrap` registered from config, use `Log.SuspendSinks`. It detaches everything and reattaches on dispose, leaving any sink registered during the suspension in place.

```csharp
using (Log.SuspendSinks())
using (Log.AddScopedSink(sink, config, LogLevel.Verbose)) {
    RunTheThingThatShouldFail();
    Assert.AreEqual(1, sink.CountOf(LogLevel.Error));
}
```

`Log.ClearSinks` drops every registration without restoring. `LogBootstrap` calls it before registering, so entering play mode with domain reload disabled re-registers rather than stacking a second copy of every sink, and it calls it again on returning to edit mode so play-mode sinks do not outlive the session. Outside play mode `LogBootstrap` keeps one `UnityConsoleSink` registered (`LogBootstrap.EditModeSink`), so a line logged from editor code reaches the Unity console with the context object the caller gave. When play stops, the sinks the bootstrap made for play are disposed.

## Edit-Mode Sinks From Other Packages

A package's editor code registers its own output for edit mode with `LogBootstrap.RegisterEditModeSink(sink)`, usually from an `[InitializeOnLoadMethod]`. The bootstrap keeps the sink across the editor's logging reset and adds it back once beside the Unity console sink every time the editor returns to edit mode, whichever of the two `[InitializeOnLoadMethod]` methods runs first. Registering the same sink twice keeps it once. `LogBootstrap.UnregisterEditModeSink(sink)` removes it for good. `Log.AddSink` calls a sink's `Initialize` every time it adds the sink, so a registered sink is initialized again on every return to edit mode and every change of the log settings; keep `Initialize` safe to repeat.

```csharp
[InitializeOnLoadMethod]
private static void RegisterChatLog() => LogBootstrap.RegisterEditModeSink(new ChatWindowSink());
```
## Tallying Sink

`TallyingLogSink` keeps one entry per distinct message with a count instead of writing anything. Its constructor takes the maximum number of distinct entries, so it is not reflection-discoverable; register it yourself and `Drain` it on your own schedule. Messages arriving once the cap is reached are counted in `DroppedCount`, which `Drain(out int droppedCount)` returns and resets. It is safe to emit into from background threads.

```csharp
var tally = new TallyingLogSink(256);
Log.AddSink(tally, config, LogLevel.Warning);

foreach (var entry in tally.Drain())
    Send(entry.Level, entry.Source, entry.Message, entry.Count);
```

## Capturing the Unity Log

Tick **Capture Unity Log** on the config and every `Debug.Log`, warning, error and exception, including those raised by Unity and third-party packages, flows through the sinks with the source `Unity` and the stack trace appended to the message. Messages below the global level are dropped. `UnityLogCapture.Start` and `Stop` do the same from code. Output that a sink itself sends to the Unity console is recognised and never captured a second time.
