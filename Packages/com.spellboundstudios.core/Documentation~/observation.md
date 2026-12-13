# Observation, budgets and the intent ledger

Observation lets a package say once what it measures, and lets each world report those measurements into a context of its own, so a tool, a test or an agent can read what a world is doing and see when something runs over its budget. The intent ledger lets a world tell whether a participant's numbered intent was applied already, so an intent sent twice is applied once.

The types to reach first are `CoreKit.Observations`, which declares and creates, and `ObservationContext`, in `Spellbound.Core.Observations`, which a world owns. The ledger is an `IntentLedger`, made by `CoreKit.Intents`.

## Declare what you measure

A package declares each key once, as a static readonly field of a class that holds only declarations. A key is spelled `package.subject.name`, and the description is required. There are four kinds: a `Counter` adds, an `Occurrence` counts events, a `Gauge` holds the last value set, and a `Cost` records amounts against a budget.

```csharp
public static class MatchObservations {
    public static readonly Counter Goals = CoreKit.Observations.Counter("mygame.match.goals",
        "Goals scored in the match.");

    public static readonly Gauge Players = CoreKit.Observations.Gauge("mygame.match.players",
        "Players in the match.", ObservationUnit.Count);
}
```

A second declaration of a key with another kind or description throws when the class is first used. `CoreKit.Observations.Declared()` lists every declaration with nothing running.

## Give each world a context

A world makes its context with `CoreKit.Observations.CreateContext` and disposes it when the world ends. Every door that reports takes the context as its last argument and never looks one up; a caller that wants no readings passes `ObservationContext.Discard`.

```csharp
var world = CoreKit.Observations.CreateContext("match");
MatchObservations.Goals.Add(world);
MatchObservations.Players.Set(world, 8);
world.Dispose();
```

Each report answers an `ObservationReport`: `Accepted`, `Discarded` for the discard context, or `WorldClosed` for a disposed context, which counts nothing and logs one line the first time.

## Measure a cost

A cost carries a default budget and quality level. `Measure` times a block in milliseconds, and `Record` reports an amount you measured yourself.

```csharp
using (PaletteObservations.Blend.Measure(world)) {
    BlendPalettes();
}
```

## Read the readings

`Read` fills a list you own with one `ObservationReading` per key, without allocating, and `TryRead` reads one key. A reading carries its value, total, peak, count and budget, and `OverBudget` says whether it ran over.

```csharp
var readings = new List<ObservationReading>();
world.Read("mygame", readings);

foreach (var reading in readings) {
    if (reading.OverBudget) {
        Log.Warn(world, reading.Key + " is over its budget of " + reading.Budget + ".");
    }
}
```

`core observations` lists the readings of a live world, `--prefix` narrows the keys, and `--world` names the world when several are live. `core observation --key` prints one key with its counts by reason.

## Change a budget

A world can set its own budget or quality level for a key, in code or through an `ObservationSettings` asset passed to `CreateContext`.

```csharp
world.SetBudget(PaletteObservations.Blend.Key, 1.0);
```

## Apply an intent once

A participant stamps each intent with an `IntentKey` from its `IntentSequence`, numbered from 1. The world checks the key against its ledger: `Unseen` means apply it, `Applied` hands back the `IntentReceipt` kept for a repeat, and `Stale` means it is older than the participant's window.

```csharp
var ledger = CoreKit.Intents.CreateLedger(TickRate.PerSecond(30), world);
var sequence = CoreKit.Intents.Sequence(new ParticipantId(7));
var key = sequence.Next();

if (ledger.Check(in key, out var receipt) == IntentLedgerCheck.Unseen) {
    ledger.Record(in key, new IntentReceipt(CoreKit.Observations.Reason("mygame.goal-scored"), 1));
}
```

`Record` never overwrites and answers false for a key it already holds. `Depart`, `Return`, `Rejoin` and `Expire`, called by whoever steps the world, drop a departed participant's window once its grace has passed and let a returning one carry on.

## Limits

- A context is read and written on the main thread.
- Two live contexts cannot share a name, and `CreateContext` throws ArgumentException for the second.
- An occurrence only counts for now; its tick and subject are not kept.
- A class that mixes a declaration with other static state is not scanned by `Declared()`.

## Where the settings live

Create > Spellbound > Observation Settings makes the asset that overrides budgets and quality levels per key, and Create > Spellbound > Intent Ledger Settings sets the ledger's window size and the departure grace in seconds. Pass either to the `CreateContext` or `CreateLedger` call of the world it belongs to.
