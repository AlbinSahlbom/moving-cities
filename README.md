# Moving Cities

Prototype of a game where you drive a huge tiered city. Backlog tasks 1.1 to 2.3, 4.1, 4.2, 5.1, 6.1, 6.2, 7.1 and the test map (3.1, 3.2) so far.

## Run it

Needs [Godot 4.8 .NET edition](https://godotengine.org/download/archive/4.8-stable/) and the .NET 10 SDK.
Import `project.godot` in Godot and press F5.

| Input | Action |
| --- | --- |
| W / S | Drive forward / brake, then reverse |
| A / D | Turn left / right |
| Mouse | Turn the camera |
| Wheel | Zoom |
| Esc / left click | Release / capture the mouse |

## Tune it

- Driving: `data/city_driving.tres` in the inspector.
- Scrap, fuel and hold: `data/cargo/cargo_settings.tres`. `FuelUsesHold` decides whether fuel takes hold space.
- Pickup size: `Amount` on each pickup, or on the two scenes in `scenes/cargo/` for all of them.
- Hills on speed: `HillSlowdown` and `SlowestClimb` in `data/city_driving.tres`.
- Hills, map size and rocks: the constants at the top of `scripts/map/Terrain.cs` and `scripts/map/RockField.cs`.
- Wandering town: the exported values on `scenes/town/town.tscn`.
- Camera: the exported values on `scenes/follow_camera.tscn`.

All sizes, speeds and camera values are first guesses.

## Conventions

- 1 unit is 1 m. The city's forward is -Z and its origin is at ground level.
- Physics layers: 1 ground, 2 rocks, 3 city, 4 pickups, 5 towns.
- Scenes in `scenes/`, C# in `scripts/` (namespace `MovingCities`), tunable resources in `data/`.

## Cargo

- `Cargo` (child of the city) is the only place that stores scrap and fuel. Call `AddScrap`, `AddFuel`,
  `RemoveScrap`, `BurnFuel` or `SetHoldCapacity`, and listen to `Changed` and `Refused`.
- `DriveMeter` (child of the city) burns fuel by distance and is the only one that sets `City.TopSpeedFactor`.
- What does not fit stays in the pickup. The city must drive onto it again to load the rest.
- Check it: `godot --headless --fixed-fps 60 --path . res://scenes/tests/cargo_check.tscn`

## Map and town

- `Terrain.Height(x, z)` is the only place that shapes the ground. Mesh, collision, rocks, navigation, city and town
  all use it. Place things on the map with it, or put them under a node that `GroundSnap` points to.
- `City.HillFactor` is the slowdown from slopes. It is separate from `TopSpeedFactor`, which belongs to fuel.
- `MapNavigation` bakes the walkable area in the background at load, with holes around the rocks.
- Check it: `godot --headless --fixed-fps 60 --path . res://scenes/tests/map_check.tscn`
