# Viewpoints

A viewpoint is a place a world wakes things around, such as a player's camera or a spectator. Systems that load terrain, build detail or simulate creatures read the viewpoints to decide what matters now, so the world does the most work near the people looking at it.

The type to reach first is `ViewpointRegistry`, in `Spellbound.Core.Viewpoints`. Each `Viewpoint` in it carries its `ViewpointId`, its position, a collision radius and a detail radius.

## Add a viewpoint

Make one registry per world instance; it holds nothing static. `Add` takes the position, the collision radius and the detail radius, and returns the new id. Ids start at 1 in each registry and are never reused.

```csharp
var viewpoints = new ViewpointRegistry();
var camera = viewpoints.Add(Vector3.zero, 1f, 120f);
viewpoints.Move(camera, new Vector3(0f, 0f, 10f));
```

## Move, resize and remove it

`Move` changes the position, and `Update` changes the position and both radii. Both answer false for an id the registry does not hold. `Remove` answers false the second time.

```csharp
if (!viewpoints.Update(camera, new Vector3(0f, 2f, 10f), 1f, 200f)) {
    Log.Warn("The camera's viewpoint is no longer in this world.");
}

viewpoints.Remove(camera);
```

## Read every viewpoint without allocating

`All` is a span over the registry's own array and reads without allocating. Its order is not the order of adding, and a span taken before an `Add` or a `Remove` is no longer valid, so read it and finish before changing the registry. `Read` fills a list you own instead.

```csharp
foreach (var viewpoint in viewpoints.All) {
    if (Vector3.Distance(viewpoint.Position, chunkCentre) <= viewpoint.DetailRadius) {
        BuildDetail(chunkCentre);
    }
}
```

## Follow what changed

`Added`, `Moved` and `Removed` each pass the viewpoint as `in Viewpoint`. `Moved` is raised by both `Move` and `Update`.

```csharp
viewpoints.Added += (in Viewpoint viewpoint) => Wake(viewpoint.Position, viewpoint.DetailRadius);
viewpoints.Removed += (in Viewpoint viewpoint) => Log.Info("Viewpoint " + viewpoint.Id + " left.");
```

## Move a viewpoint to another world

A viewpoint crossing worlds is removed from one registry and added to the other, where it gets a new id.

```csharp
oldWorld.Remove(camera);
var arrived = newWorld.Add(position, 1f, 120f);
```

## Limits and failure answers

- A radius below zero or not finite, or a position with a component that is not finite, throws ArgumentOutOfRangeException.
- The registry starts with room for `ViewpointRegistry.DefaultCapacity` viewpoints and grows as needed; pass a capacity to the constructor to start larger.
- `ViewpointId.None` means no viewpoint, and the registry never issues it.
