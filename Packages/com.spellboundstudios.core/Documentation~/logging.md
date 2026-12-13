# Logging and sinks

Logging writes a line once from game or package code and hands it to every output the game registered, such as the Unity console, a file or the game's own console. Each level compiles only when its define is set, so a line below the chosen level costs nothing in a build.

The type to reach first is `Log`, in `Spellbound.Core.Logging`. An output is a sink, a class that implements `ILogSink`.

## Write a line

`Log.Verbose`, `Log.Debug`, `Log.Info`, `Log.Warn` and `Log.Error` each take the message and, optionally, a Unity object that the console selects when the line is clicked. The file, method and line of the call are filled in for you.

```csharp
Log.Info("The level loaded.");
Log.Warn("The save file is older than this build.", saveFile);
```

Use `Log` in place of `Debug.Log`, so the line reaches every sink and respects the level.

## Name the world a line belongs to

Code that belongs to a world passes the world's `ObservationContext` first, so every sink knows which world the line came from. A line logged without one names the world `editor`.

```csharp
Log.Error(world, "The chunk at the origin could not be loaded.");
```

## Choose the level

Create a Log Config with Create > Spellbound > Log Config and assign it under Edit > Project Settings > Spellbound. Pick a level and press Apply, which writes the defines for the selected build target. `Log.Error` always compiles.

The level is also the floor at run time: a line below the Log Config's `globalLevel` is dropped before any sink sees it. With no Log Config assigned, Warning and Error lines reach the Unity console and lower lines are dropped. Code reads the assigned Log Config like any other settings asset:

```csharp
var config = CoreKit.Settings.Get<LogConfig>();
Log.Info("Logging at " + config.globalLevel + ".");
```

## Add an output of your own

A sink implements `ILogSink`. Make it a public, top-level class with a parameterless constructor, and the Log Config's inspector lists it with a switch and a level of its own. `Initialize` runs every time the sink is added, so keep it safe to run twice.

```csharp
public sealed class MessageBoardSink : ILogSink {
    public readonly List<string> Lines = new List<string>();

    public string DisplayName => "Message board";

    public void Initialize(LogConfig config) {
        Lines.Clear();
    }

    public void Emit(LogLevel level, string world, string source, string message, string member, int line,
        UnityEngine.Object context) {
        Lines.Add("[" + world + "] " + message);
    }
}
```

A sink whose constructor takes arguments, or one that is nested or internal, is never listed. Register it yourself with `Log.AddSink`, and remove it with `Log.RemoveSink`, which answers false when the sink was not registered. Removing a sink does not dispose it.

## Check what code logged, in a test

`RecordingLogSink` keeps every line in memory. `Log.AddScopedSink` adds a sink for the length of a `using` block, and `Log.SuspendSinks` mutes every other sink until it is disposed.

```csharp
var recording = new RecordingLogSink(LogLevel.Warning);

using (Log.SuspendSinks())
using (Log.AddScopedSink(recording, CoreKit.Settings.Get<LogConfig>(), LogLevel.Verbose)) {
    Log.Error("The save file could not be read.");
}

Assert.AreEqual(1, recording.CountOf(LogLevel.Error));
```

## Write to a file

Switch on the file sink, `FileSink`, in the Log Config. It writes `spellbound.<process name>.log` under the persistent data path on a background thread, so a logging call never waits for the disk. Two processes of one build share the Log Config, so give each one its own name at boot:

```csharp
LogBootstrap.ProcessName = "server";
```

`LogBootstrap.LogFilePath` is the path of the newest open log file, or null when no file sink is open.

## Limits

- A file past the Log Config's `maximumFileBytes` moves aside, and three files are kept.
- The file sink's queue holds at most `fileQueueLimit` lines. A line past it is dropped and counted under the gauge `core.log.dropped_lines`.
- A second process that opens a file another process holds fails to initialize its file sink.
- `TallyingLogSink` keeps one entry per distinct message with a count. Past its limit it counts the dropped messages in `DroppedCount`.
- With Capture Unity Log ticked, every `Debug.Log` from Unity and other packages flows through the sinks with the source `Unity`.

## Where the settings live

The Log Config is created with Create > Spellbound > Log Config and assigned under Edit > Project Settings > Spellbound. Its inspector holds the level, the sinks with their own levels, the process name and the file limits.

The logger's own reference, with the output format, the stripping and every sink, is [Runtime/Logger/readme.md](../Runtime/Logger/readme.md).
