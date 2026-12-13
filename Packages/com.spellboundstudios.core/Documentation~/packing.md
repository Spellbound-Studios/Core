# Packing

Packing turns a value into little-endian bytes and back, for a save file or a message on the network. The same bytes come out on every machine, and the wire reads refuse a payload that is short, too long or larger than you allow.

The type to reach first is `IPacker`, in `Spellbound.Core.Packing`, with the `Packer` reads and writes. `CoreKit.Packing` adds packing into a buffer you own, pooled packing, the delta between two payloads and the layout fingerprint.

## Make a type packable

A type implements `IPacker` with `Pack` and `Unpack`, writing and reading its fields in the same order. `Packer` writes the primitives, strings and byte runs with a length prefix, vectors, quaternions, lists, arrays and variable-length integers.

```csharp
public struct ShipState : IPacker {
    public Vector3 position;
    public Quaternion rotation;
    public int crew;

    public void Pack(ref Span<byte> buffer) {
        Packer.WriteVector3(ref buffer, in position);
        Packer.WriteQuaternion(ref buffer, in rotation);
        Packer.WriteVarInt(ref buffer, crew);
    }

    public void Unpack(ref ReadOnlySpan<byte> buffer) {
        position = Packer.ReadVector3(ref buffer);
        rotation = Packer.ReadQuaternion(ref buffer);
        crew = Packer.ReadVarInt(ref buffer);
    }
}
```

`Packer.ToBytes(in value)` returns a new array. A packer that writes into the span itself calls `Packer.EnsureRoom` first, so the buffer grows before the write.

## Pack without allocating

`CoreKit.Packing.TryPack` packs into a buffer you own and answers false when it is too small. `CoreKit.Packing.PackPooled` rents an array from the runtime's pool, and the `PooledPackedBytes` it returns gives the array back when it is disposed.

```csharp
Span<byte> buffer = stackalloc byte[64];

if (CoreKit.Packing.TryPack(in ship, buffer, out var written)) {
    Send(buffer.Slice(0, written));
}

using (var pooled = CoreKit.Packing.PackPooled(in ship)) {
    Send(pooled.Bytes);
}
```

## Read bytes from the wire

Bytes from another machine are read with the `TryRead` forms, which answer false and leave the span where it was. `DecodeLimits` caps strings, byte runs and counts. `CoreKit.Packing.TryUnpack` reads a whole payload and refuses one that is short or has bytes left over.

```csharp
if (!CoreKit.Packing.TryUnpack(received, out ShipState arrived)) {
    Log.Warn("A ship state arrived short or with bytes left over.");
}

var reader = received;
var limits = new DecodeLimits(256, 4096, 64);

if (Packer.TryReadString(ref reader, in limits, out var captain)
    && Packer.TryReadVarInt(ref reader, out var crew)) {
    Log.Info(captain + " leads a crew of " + crew + ".");
}
```

## Bound the size of a payload

`PackingLimits` sets the stack buffer, the first rented size and the largest payload, and every packing and unpacking form takes it as an optional last argument. A payload over the largest size throws `PayloadLimitException`, which names the type in `PayloadType` and the limit in `MaximumPayloadBytes`.

```csharp
var bounds = new PackingLimits(1024, 4096, 65536);

try {
    Send(Packer.ToBytes(in ship, in bounds));
}
catch (PayloadLimitException exception) {
    Log.Error(exception.PayloadType.Name + " is over " + exception.MaximumPayloadBytes + " bytes.");
}
```

## Pack bits

`BitWriter` and `BitReader` write single bits, variable-length integers and `Quantization` values, a float stored in a fixed number of bits over a range. The `Write` forms throw `ArgumentOutOfRangeException` when the buffer is full; the `TryWrite` and `TryRead` forms answer false.

```csharp
Span<byte> bits = stackalloc byte[16];
var writer = new BitWriter(bits);
var health = Quantization.Linear(0f, 100f, 7);
writer.WriteBool(true);
writer.WriteQuantized(57.5f, in health);

var bitReader = new BitReader(writer.Written);

if (bitReader.TryReadBool(out var alive) && bitReader.TryReadQuantized(in health, out var restored)) {
    Log.Info("Alive " + alive + " with " + restored + " health.");
}
```

## Send only what changed

`CoreKit.Packing.PackDelta` writes the difference between a baseline payload and the current one, and `CoreKit.Packing.TryUnpackDelta` rebuilds the current payload from the same baseline. `PayloadDelta.LargestDeltaBytes` gives the most room a delta can need. Which machine holds which baseline is the networking layer's job.

```csharp
var delta = new byte[PayloadDelta.LargestDeltaBytes(current.Length)];

if (CoreKit.Packing.PackDelta(baseline, current, delta, out var deltaLength)) {
    Send(new ReadOnlySpan<byte>(delta, 0, deltaLength));
}
```

## Notice when a layout changed

`CoreKit.Packing.Fingerprint` gives one number over a layout's field types, their order and the bytes a sample packs to, never the field names, so a store can key saved bytes by it. It answers false in its `out` argument when no sample of the type could be packed and the number covers the shape alone. The sample holds one element in a list, one entry in a `Dictionary` and one element in a `HashSet`, so a section that writes either by hand in its own `Pack` is covered too. `CoreKit.Packing.Describe` writes the layout as text.

```csharp
var fingerprint = CoreKit.Packing.Fingerprint(typeof(ShipState), out var coversEncoding);
Log.Info(CoreKit.Packing.Describe(typeof(ShipState)));
```

`PackedLayoutFingerprint.ReferenceLayoutFingerprint` is the number the fingerprint gives for one fixed layout inside Core, so a Core release that changes how fingerprints are made changes that value, and a store that compares it knows its keys need building again.

## Speed

The Benchmarks sample times the packer writing and reading a million values; see [Samples~/Benchmarks/README.md](../Samples~/Benchmarks/README.md).
