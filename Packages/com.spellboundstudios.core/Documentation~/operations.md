# Operations and the three hosts

An operation is a public static method that is also a line of text, such as `mygame time-scale 0.5`. One declaration serves three hosts: code through `CoreKit.Operations`, the Operations page of the Spellbound window, and the Unity command line through `spellbound_run`.

The type to reach first is `OperationAttribute`, written `[Operation]`, in `Spellbound.Core.Operations`. Code runs a line through `CoreKit.Operations`, an `OperationHost`.

## Declare a group and an operation

Set `[assembly: OperationGroup("mygame", "Commands for my game.", BudgetMilliseconds = 2.5)]`
to give `mygame.operations` a default time budget per command. Use a positive finite number.
Omit the property for no default. Assemblies sharing one group must agree on the budget if they
specify one. Filtering a catalog limits its commands but keeps the installed group's budget.
For dynamically generated groups, the first host fixes the default, including an omitted budget.
Later catalogs reject conflicting assemblies, including instance registrations. Each world can override the budget
through `ObservationContext.SetBudget`.

Name your group once, on your assembly, with `[assembly: OperationGroup(name, job)]`. Then mark a public static method on a static class with `[Operation(name, description, effect)]`, and describe each parameter with `[Argument(description)]`. The class may be public, internal or nested and private, because a line reaches an operation by its name and never by its class. A parameter of type `OperationContext` is filled in by the host and is not part of the line.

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

An argument is given in order or by name, as `--scale 0.5`, and a parameter with a default value is optional. The line knows text, whole numbers, numbers, true or false, vectors, colours, rotations, enums, lists, `scene:/Path` objects and, in the editor, `asset:` references. A method may return text, an `OperationTable`, an `OperationResult` or a task that completes later.

## Run a line from code

`CoreKit.Operations.Run` takes the line, an `OperationCaller` and the `ObservationContext` of the world the operation belongs to. It returns an `OperationRun`; `WhenDone` calls back with the `OperationResult` once the operation finishes, and a Play Mode test can yield the run.

```csharp
var run = CoreKit.Operations.Run("mygame time-scale --scale 2", OperationCaller.Development(),
    ObservationContext.Discard);
run.WhenDone(result => Log.Info(result.Text));
```

Every result's text starts with its status word: `succeeded`, `invalid`, `failed`, `refused` or `previewed`. A script branches on that word, or on `OperationResult.Status`; the words after it are for people and agents.

## Preview before writing

`--dry-run` sets `OperationContext.DryRun`. An operation that writes or deletes reads it and changes nothing, and the result is `previewed`. An operation marked `OperationEffect.Destroys` is refused unless the line carries `--confirm`.

```csharp
var preview = CoreKit.Operations.Run("mygame time-scale 0.5 --dry-run", OperationCaller.Development(),
    ObservationContext.Discard);

if (preview.Result.Status == OperationStatus.Previewed) {
    Log.Info(preview.Result.Text);
}
```

## Fail with a reason

Inside an operation, throw `OperationException` with what went wrong and, optionally, a hint that says what to do next. The result is `failed` with both lines. Any other exception also answers `failed` and is logged with its stack.

```csharp
throw new OperationException("The save slot " + slot + " is empty.", "Save the game first, then load it.");
```

## Read a long list a page at a time

The listing operations `core help`, `core context`, `core drafts`, `core history`, `core ledger`, `core observations` and `core stats` take `--offset`, the entries to skip, and `--limit`, the most to list. A paged answer ends with a line such as `listed 25 of 140 from offset 50`, and an offset or limit below zero is `invalid`.

```csharp
var page = CoreKit.Operations.Run("core history --offset 50 --limit 25", OperationCaller.Development(),
    ObservationContext.Discard);
```

## Teach the line a new argument type

A class that implements `IArgumentParser<T>` turns text into a `T`. Register it on the host, or mark it `[ArgumentParser]` and Core finds it in every assembly that references Core. `IResultRenderer`, registered the same way or marked `[ResultRenderer]`, changes how a returned value becomes text.

```csharp
public sealed class DurationParser : IArgumentParser<TimeSpan> {
    public string Expected => "a duration, as 00:01:30";

    public bool TryParse(string text, out TimeSpan value) {
        return TimeSpan.TryParse(text, CultureInfo.InvariantCulture, out value);
    }
}
```

```csharp
CoreKit.Operations.Parsers.Register(new DurationParser());
```

## Run a line from the Unity command line

When `com.unity.pipeline` is installed, the command `spellbound_run` takes one line. A line that does not bind, fails or is refused exits 6, and `--result-only` prints the result alone. `unity command --query spellbound` finds the command when a Pipeline version spells it differently.

```bash
unity command spellbound_run --line "core help --limit 10" --result-only
```

## Limits

- Nothing per frame or per tick goes through an operation: the host reads, parses and allocates on every call.
- An operation's `Audience` is `developer` unless it says otherwise. A caller that does not hold the audience is refused, and so is an operation run outside its `Availability`.
- An `[Operation]` with an empty name or description is skipped with one error line, and the rest of the catalog loads.
- A group declared with `Listed = false` is left out of `core help`; `core help --all` lists it.
- An operation that could outlast a domain reload is a `-start` and `-status` pair, and an operation never opens a modal dialog.

## Where the settings live

`OperationSettings`, created with Create > Spellbound > Operation Settings and assigned under Edit > Project Settings > Spellbound, switches on tracing, turns groups off, sets the longest line, result and history, and names the drafts folder. Every field has a default, so no asset is needed. Choose Window > Spellbound > Overview, then select Operations to list every operation, fill in its arguments and run it.
