# Reference frames and poses

A reference frame is anything that carries poses with it, such as a moving platform, a ship's deck or a lift. Storing a pose in its frame, rather than in the world, keeps a crate on a moving deck where it was put, and lets two machines agree on it however far the deck has sailed.

The type to reach first is `ReferenceFramePose`, in `Spellbound.Core.ReferenceFrames`: a position and rotation inside one frame. A frame implements `IReferenceFrame`, and a `ReferenceFrameDirectory` finds a frame by its id.

## Make something a frame

A frame has a `ReferenceFrameId`, its pose in the world, its angular velocity and the velocity of any point on it. The id `ReferenceFrameId.World` is the world itself.

```csharp
public sealed class MovingDeck : IReferenceFrame {
    private readonly Transform _deck;
    private readonly Vector3 _velocity;

    public MovingDeck(ReferenceFrameId id, Transform deck, Vector3 velocity) {
        Id = id;
        _deck = deck;
        _velocity = velocity;
    }

    public ReferenceFrameId Id { get; }

    public Pose WorldPose => new Pose(_deck.position, _deck.rotation);

    public Vector3 AngularVelocity => Vector3.zero;

    public Vector3 VelocityAt(Vector3 worldPoint) => _velocity;
}
```

## Find a frame by its id

A world keeps one `ReferenceFrameDirectory`. `TryRegister` answers false for a frame whose id is already registered, for the world's id and for null. `TryGet` always finds the world frame, `ReferenceFrameDirectory.World`.

```csharp
var frames = new ReferenceFrameDirectory();
var deck = new MovingDeck(new ReferenceFrameId(12), deckTransform, new Vector3(0f, 0f, 4f));

if (!frames.TryRegister(deck)) {
    Log.Warn("A frame with the id " + deck.Id + " is already registered.");
}
```

## Store a pose in a frame

`ReferenceFramePose.FromWorld` turns a world pose into a pose inside a frame, and `ToWorld` turns it back with the frame where it is now. `ReferenceFramePose.InWorld` makes a pose in the world frame.

```csharp
var onDeck = ReferenceFramePose.FromWorld(new Pose(position, rotation), deck);

if (frames.TryGet(onDeck.Frame, out var frame)) {
    var inWorld = onDeck.ToWorld(frame);
}
```

A `ReferenceFramePose` holds only its frame's id, its position and its rotation, so it packs into a save or a message as it is.

## Ask which way is up

An `IUpProvider` answers which way is up at a point, and gives an `UpField` for a region that a Burst job can read. `ConstantUpProvider` answers one direction everywhere, the world's up unless you give another. `UpField.RadialFrom` points up away from a centre, as on a small planet.

```csharp
IUpProvider gravity = new ConstantUpProvider(Vector3.up);
var up = gravity.UpAt(position);
var planet = UpField.RadialFrom(0f, -500f, 0f);
```

A system that only works with one up everywhere calls `ReferenceFrameChecks.RequireConstantUp`, which answers false and checks the guard `core.reference_frame.up_varies` when the field is not constant.

## Limits and failure answers

- `FromWorld` and `ToWorld` throw ArgumentNullException for a null frame, and `ToWorld` throws ArgumentException when the frame's id is not the pose's frame.
- `Unregister` answers false for the world's id and for an id that is not registered.
- `UpField.Constant` throws ArgumentException for a zero or endless direction, and `UpField.Sampled` throws for a grid without its directions.
- A frame is found by id only; the directory never searches by position.
