# Spellbound.Core

Core gives every package one vocabulary: logging, packing bytes, identity, seeded random streams, ticks, reference frames, budgets, operations and validation of authored content.

## Install

Add this line to `Packages/manifest.json`, replacing `<version>` with a release tag:

```
"com.spellboundstudios.core": "https://github.com/Spellbound-Studios/Core.git?path=/Packages/Core#v<version>"
```

The Spellbound window in Core installs it for you.

To use Core's test helpers, add `Spellbound.Core.Testing` to the references of your own test assembly definition. That assembly compiles in the Editor whenever the Unity Test Framework is installed, so nothing else in `Packages/manifest.json` changes.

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
- `OperationSettings` is optional. Create it with Create > Spellbound > Operation Settings under a `Resources` folder to switch on tracing, disable groups or change the limits.
- With `com.unity.pipeline` installed, the Unity command line runs any line through one command: `unity command spellbound_run --line "core help"` (Pipeline 0.9 and 0.10 spell it `unity command spellbound run`; find it with `unity command --query spellbound`). A line that does not bind, fails or is refused comes back as a command failure whose message starts with the status word; pass `--result-only` to keep the result's line breaks. The bridge compiles only for the Pipeline versions its assembly definition names, and Core.Editor writes one console line when the installed Pipeline is outside them.
- A line run on the Unity command line records its observations, such as its group's `<group>.operations` cost, into the one live world; pass `--world <name>` to choose one when several are live, where it otherwise records nowhere. The command's `--world` chooses where the line records; an operation's own `--world` argument, such as `core observation`'s, stays inside the line. A `--world` that is not live is refused as `invalid:` with the live worlds listed.
- Every package ships `AGENTS.md` at its root with the headings Purpose, Front door, Rules, Not for, Gaps and Ledger. `core context` lists the installed packages; `core context --package <group>` prints one package's file with its generated operation block refreshed; `core context-install --target Skill` (or `Agents`, `Claude`) writes the stub that tells an agent how to reach the packages; `core ledger` prints every package's Ledger rows.

## Viewers

`Spellbound.Core.Viewers` holds the viewers a world wakes things around. A `ViewerRegistry` is made per world instance and holds nothing static; each `Viewer` carries its `ViewerId`, its position, its collision radius and its detail radius. `Add(position, collisionRadius, detailRadius)` issues ids from 1 in each registry and never reuses one; `Move(id, position)` and `Update(id, position, collisionRadius, detailRadius)` answer false for an unknown id, and `Remove(id)` answers false the second time. A radius below zero or not finite, or a position with a component that is not finite, throws `ArgumentOutOfRangeException`. `Viewers` is a span over the registry's packed array and reads without allocating; its order is not the order of adding, and a span taken before an `Add` or a `Remove` is no longer valid. `Read(list)` fills a caller-owned list. `Added`, `Moved` (raised by `Move` and by `Update`) and `Removed` each pass the viewer as `in Viewer`. A viewer crossing worlds is removed from one registry and then added to the other.

## Console Overview

The Spellbound Console System provides a powerful command-line interface for Unity games. It supports two types of
commands:

1. **ICommand Classes** - Self-contained command implementations (e.g., `help`, `clear`)
2. **Utility Commands** - Static methods that can be called directly (e.g., `terraform_flatten`)

### Key Features

- Automatic command discovery via attributes
- Type-safe parameter parsing (int, float, bool, Vector3, Vector2, enums, etc.)
- Command aliases
- Command history navigation (up/down arrows)
- Extensible architecture
- Clean separation of concerns

## Quick Start

### 1. Add ConsoleController to Your Scene

1. Create a Canvas with a UI setup for the console
2. Add `ConsoleController` component
3. Assign required references:
    - `inputField` - TMP_InputField for user input
    - `outputText` - TextMeshProUGUI for output display
    - `scrollRect` - ScrollRect for scrolling
    - `contentContainer` - RectTransform for content sizing

### 2. Wire Up Input

```csharp
// In your input action asset or input manager:
consoleToggleAction.performed += consoleController.OnTogglePerformed;
consoleHistoryUpAction.performed += consoleController.OnHistoryUpPerformed;
consoleHistoryDownAction.performed += consoleController.OnHistoryDownPerformed;
```

### 3. Start Using Commands

Open the console and try:

```
> help
> clear
```

## Command Types

### ICommand Classes

Best for: Standalone utility commands that don't need external context.

**Examples:** `help`, `clear`, custom help commands

**Characteristics:**

- Self-contained logic
- Support aliases
- Auto-registered via `[ConsoleCommandClass]` attribute
- Implement `ICommand` interface

### Utility Commands

Best for: Static helper methods, debug utilities, system commands.

**Examples:** Terrain manipulation, stats display, debug toggles

**Characteristics:**

- Must be static methods
- Decorated with `[ConsoleUtilityCommand]`
- Called directly: `commandname arg1 arg2`

## Creating Commands

### Creating an ICommand Class

```csharp
using Spellbound.Core.Console;

[ConsoleCommandClass("mycommand", "mc", "mycmd")]  // Name + aliases
public class MyCommand : ICommand {
    public string Name => "mycommand";
    public string Description => "Does something useful";
    public string Usage => "mycommand [arg]";

    public CommandResult Execute(string[] args) {
        if (args.Length == 0)
            return CommandResult.Fail("Missing argument");

        var result = DoSomething(args[0]);
        return CommandResult.Ok($"Success: {result}");
    }

    private string DoSomething(string arg) {
        return $"Processed {arg}";
    }
}
```

**Usage in console:**

```
> mycommand test
> mc test          (alias)
> mycmd test       (alias)
```

### Creating a Utility Command

```csharp
using Spellbound.Core.Console;
using UnityEngine;

public static class MyUtilities {
    
    [ConsoleUtilityCommand("setgravity", "Sets physics gravity")]
    public static void SetGravity(float x, float y, float z) {
        Physics.gravity = new Vector3(x, y, z);
        Debug.Log($"Gravity set to ({x}, {y}, {z})");
    }

    [ConsoleUtilityCommand("resetgravity", "Resets gravity to default")]
    public static void ResetGravity() {
        Physics.gravity = new Vector3(0, -9.81f, 0);
        Debug.Log("Gravity reset to default");
    }

    [ConsoleUtilityCommand("timescale", "Sets time scale")]
    public static void SetTimeScale(float scale = 1f) {
        Time.timeScale = Mathf.Clamp(scale, 0f, 10f);
        Debug.Log($"Time scale set to {Time.timeScale}");
    }
}
```

**Usage in console:**

```
> setgravity 0 -20 0
> resetgravity
> timescale 0.5
> timescale          (uses default: 1)
```

### Creating a Custom Help Command

```csharp
using System.Text;
using Spellbound.Core.Console;

[ConsoleCommandClass("terraform", "tf")]
public class TerraformHelpCommand : ICommand {
    public string Name => "terraform";
    public string Description => "List all terraform commands";
    public string Usage => "terraform";

    public CommandResult Execute(string[] args) {
        // Get all utility commands from a specific class
        var commands = AttributeCommandRegistry.GetUtilityCommandsByClass(typeof(TerrainSystem));

        var sb = new StringBuilder();
        sb.AppendLine("=== Terraform Commands ===");
        sb.AppendLine();

        foreach (var (commandName, description) in commands)
            sb.AppendLine($"{commandName,-25} {description}");

        return CommandResult.Ok(sb.ToString());
    }
}
```

## Architecture

### Core Components

```
CommandRegistry
├── Manages ICommand implementations
├── Routes commands to appropriate handlers
└── Provides ExecuteCommand() entry point

AttributeCommandRegistry
├── Discovers methods with [ConsoleUtilityCommand]
└── Handles method invocation and parameter parsing

ConsoleController
├── UI management
├── Input handling
├── Command execution
└── Output display
```

### Command Flow

```
User Input: "timescale 0.5"
     ↓
ConsoleController.ExecuteCommand()
     ↓
CommandRegistry.ExecuteCommand()
     ↓
[Checks ICommand] → Not found
     ↓
[Checks Utility Command] → Found!
     ↓
AttributeCommandRegistry.ExecuteUtilityCommand("timescale", ["0.5"])
     ↓
Returns success
```

## API Reference

### CommandResult

Result object returned by all commands.

```csharp
// Success
return CommandResult.Ok();
return CommandResult.Ok("Success message");

// Failure
return CommandResult.Fail("Error message");
```

### ConsoleLogger

Static utility for printing to console from anywhere in your code.

```csharp
ConsoleLogger.PrintToConsole("Info message");
ConsoleLogger.PrintError("Error message");

if (ConsoleLogger.IsInitialized) {
    // Safe to use
}
```

### AttributeCommandRegistry

Query utility commands programmatically.

```csharp
// Get all utility commands from a class
var commands = AttributeCommandRegistry.GetUtilityCommandsByClass(typeof(MyClass));

// Get by class name
var commands = AttributeCommandRegistry.GetUtilityCommandsByClassName("MyClass");

// Check if utility command exists
bool exists = AttributeCommandRegistry.HasUtilityCommand("mycommand");
```

## Advanced Usage

### Parameter Types Supported

Utility commands automatically parse these types:

- `string`
- `int`
- `float`
- `double`
- `bool` (supports: true/false, 1/0)
- `byte`
- `Vector3` (consumes 3 args: x y z)
- `Vector2` (consumes 2 args: x y)
- `List<T>` (consumes all remaining args)
- Any `enum` type

**Example:**

```csharp
[ConsoleUtilityCommand("moveobject")]
public static void MoveObject(string name, Vector3 position, bool instant = false) {
    // Called as: moveobject player 10 5 0 true
    //   name = "player"
    //   position = Vector3(10, 5, 0)
    //   instant = true
}
```

### Default Parameters

Methods can use default parameter values:

```csharp
[ConsoleUtilityCommand("damage")]
public static void ApplyDamage(float amount, string damageType = "physical") {
    // damage 50         → amount=50, damageType="physical"
    // damage 50 fire    → amount=50, damageType="fire"
}
```

### Error Handling

```csharp
public CommandResult Execute(string[] args) {
    try {
        DoSomethingRisky();
        return CommandResult.Ok("Success!");
    }
    catch (Exception ex) {
        return CommandResult.Fail($"Failed: {ex.Message}");
    }
}
```

### Console Visibility Events

```csharp
void Start() {
    var console = FindObjectOfType();
    console.OnVisibilityChanged += OnConsoleVisibilityChanged;
}

void OnConsoleVisibilityChanged(bool isVisible) {
    if (isVisible) {
        // Disable player input
        playerInput.Disable();
    } else {
        // Re-enable player input
        playerInput.Enable();
    }
}
```

### Manual Command Registration

```csharp
// Register a command instance manually
var myCommand = new MyCommand();
CommandRegistry.Instance.Register(myCommand, "alias1", "alias2");

// Unregister
CommandRegistry.Instance.Unregister("mycommand");
```

### Programmatic Command Execution

```csharp
// Execute from code
var result = CommandRegistry.Instance.ExecuteCommand("help");
if (result.Success) {
    Debug.Log(result.Message);
}
```

## Best Practices

### 1. Choose the Right Command Type

- **ICommand** for standalone utilities (help, clear, stats display)
- **Utility Commands** for static helper methods (debug toggles, system commands)

### 2. Provide Good Descriptions

```csharp
// Good
[ConsoleUtilityCommand("setfov", "Sets camera field of view (30-120)")]

// Bad
[ConsoleUtilityCommand("setfov", "Sets FOV")]
```

### 3. Use Default Parameters for Optional Args

```csharp
// Good - allows: timescale  OR  timescale 0.5
public static void SetTimeScale(float scale = 1f)

// Bad - always requires scale
public static void SetTimeScale(float scale)
```

### 4. Validate Input

```csharp
[ConsoleUtilityCommand("setvolume")]
public static void SetVolume(float volume) {
    volume = Mathf.Clamp01(volume);  // Clamp to valid range
    AudioListener.volume = volume;
}
```

### 5. Group Related Commands

```csharp
// Good - all audio commands in one class
public static class AudioCommands {
    [ConsoleUtilityCommand("volume")] public static void SetVolume(float v) { }
    [ConsoleUtilityCommand("mute")] public static void Mute() { }
    [ConsoleUtilityCommand("unmute")] public static void Unmute() { }
}
```

### 6. Create Help Commands for Command Groups

```csharp
// Provide a way to discover related commands
[ConsoleCommandClass("audio")]
public class AudioHelpCommand : ICommand {
    public CommandResult Execute(string[] args) {
        var commands = AttributeCommandRegistry.GetUtilityCommandsByClass(typeof(AudioCommands));
        // Format and return
    }
}
```

## Troubleshooting

### "Unknown command" for utility commands

**Problem:** Utility command not found  
**Solution:** Ensure method is `static` and has `[ConsoleUtilityCommand]` attribute

### Commands not auto-registering

**Problem:** Commands don't show up  
**Solution:**

1. Ensure `CommandRegistry.Instance.AutoRegisterCommands()` is called (done in ConsoleController.Awake)
2. Check that AttributeCommandRegistry initializes before scene load
3. Verify namespace is `Spellbound.Core.Console`

### Parameter parsing errors

**Problem:** "Invalid arguments" errors  
**Solution:**

1. Check parameter types are supported
2. Ensure correct number of arguments
3. Use correct format for Vector3/Vector2 (space-separated)

## Rules

The binding rules are the rulebook at https://github.com/Spellbound-Studios/Roadmap/blob/main/Rulebook.md
