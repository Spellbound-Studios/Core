# Participants, ticks, the clock and the seeded stream

These types give a simulation the same steps of time and the same random rolls on every machine, and name whoever acts without tying the name to a connection or a platform. A world that counts in ticks and rolls from a seed can be replayed, tested against a golden hash and kept in step across machines.

The types to reach first are `TickClock`, started through `CoreKit.Time`, and `SeededStream`, both in `Spellbound.Core.Simulation`. `ParticipantId` is in `Spellbound.Core.Participants`.

## Name whoever acts

A `ParticipantId` is an opaque 64-bit id for a player, an agent or any other actor. It is never a connection, a Steam id or a platform type; the networking layer maps its own ids to participants. `ParticipantId.None` means no one.

```csharp
var host = new ParticipantId(1);
Log.Info("The host is participant " + host + ".");
```

## Count steps of time

A `Tick` is one step of simulated time, a `TickSpan` is a number of steps, and a `TickRate` says how many steps make a second. Convert seconds to steps once, with the rate, and count in ticks from then on.

```csharp
var rate = TickRate.PerSecond(30);
var cooldown = rate.FromSeconds(1.5);
var ready = Tick.Zero.Plus(cooldown);
Log.Info("Ready at " + ready + ", " + rate.ToSeconds(cooldown) + " seconds in.");
```

`TickRate.PerSecond` throws ArgumentOutOfRangeException for a rate that is zero, below zero or not finite, and `FromSeconds` does the same for a negative or endless duration. `Tick.Until` throws ArgumentException when the later tick is earlier.

## Start a clock

`CoreKit.Time.StartClock` starts a `TickClock` for a scene. A driver advances it every fixed step, and the clock raises `Stepped` at the latest execution order, after every other fixed update of that step. `CoreKit.Time.StopClock` ends it.

```csharp
var clock = CoreKit.Time.StartClock(TickRate.PerSecond(30), gameObject.scene, world);
clock.Stepped += tick => Simulate(tick);
```

The clock with a rate reads game time. To drive it from another source, pass an `ITickSource`, such as a server's tick. The clock reports a held step under `core.clock.held` and a source that changed its rate under `core.clock.rate_changed`, into the context it was given, and keeps its first rate.

## Roll the same numbers everywhere

A `SeededStream` gives the same rolls from the same seed on every machine. It seeds with SplitMix64 and draws with xoshiro256**. `NextInteger(minimum, maximum)` includes the minimum and leaves out the maximum.

```csharp
var dice = new SeededStream(42);
var roll = dice.NextInteger(1, 7);
var chance = dice.NextFloat();
var heads = dice.NextBoolean();
```

`NextInteger` throws ArgumentException when the maximum is not above the minimum.

## Give each system its own stream

`Fork` reseeds a child stream from the parent's seed and a key, so the loot rolls and the weather rolls never shift each other, however many each one draws.

```csharp
var loot = new SeededStream(0);
var weather = new SeededStream(0);
dice.Fork(1, loot);
dice.Fork(2, weather);
```

## Save and restore a stream

`State` is the stream's position as four words. `SeededStream.FromState` builds a stream that carries on from that position, so a saved game rolls what it would have rolled.

```csharp
var saved = dice.State;
var restored = SeededStream.FromState(dice.Seed, in saved);
```

`FromState` throws ArgumentException for a state whose four words are all zero.

## Limits

- A clock keeps the rate it started with. A source that changes its rate is logged once as an error and counted.
- `SeededStream.Algorithm` is the number of the drawing method this version uses, 1 today.
- The tick types count whole steps. A duration shorter than one step, but above zero, rounds up to one step.

Seeded rolls are checked in tests with the helpers in [testing.md](testing.md).
