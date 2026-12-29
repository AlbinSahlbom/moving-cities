# Moving Cities

Prototype of a game where you drive a huge tiered city. Backlog tasks 1.1 to 2.3, 4.1, 4.2, 5.1, 6.1, 6.2, 7.1 and the test map (3.1, 3.2) so far,
plus city health and losing a mission, which are not in the backlog.

## Run it

Needs [Godot 4.8 .NET edition](https://godotengine.org/download/archive/4.8-stable/) and the .NET 10 SDK.
Import `project.godot` in Godot and press F5.

| Input | Action |
| --- | --- |
| W / S | Drive forward / brake, then reverse |
| A / D | Turn left / right |
| R | Try again after a lost mission |
| Mouse | Turn the camera |
| Wheel | Zoom |
| Esc / left click | Release / capture the mouse |

## Tune it

- Driving: `data/city_driving.tres` in the inspector.
- Scrap, fuel and hold: `data/cargo/cargo_settings.tres`. `FuelUsesHold` decides whether fuel takes hold space.
- Health and rock damage: `data/city_health.tres`. Hits at `SafeImpactSpeed` or slower are free.
- Pickup size: `Amount` on each pickup, or on the two scenes in `scenes/cargo/` for all of them.
- Hills on speed: `HillSlowdown` and `SlowestClimb` in `data/city_driving.tres`.
- Hills, map size and rocks: the constants at the top of `scripts/map/Terrain.cs` and `scripts/map/RockField.cs`.
- Wandering town: the exported values on `scenes/town/town.tscn`.
- Camera: the exported values on `scenes/follow_camera.tscn`.

All sizes, speeds, damage and camera values are first guesses.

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

## Health and losing

- `CityHealth` (child of the city) is the only place that stores health. Call `Damage` for new kinds of damage, and
  listen to `Changed`, `Damaged` and `Destroyed`.
- Only bodies in the `rocks` group do damage. The speed straight into the rock counts, so scraping past costs less.
  One contact is one hit, however long the city scrapes along.
- `Mission` in the main scene stops the game when the city is destroyed. R loads the scene again, so scrap and fuel
  from the run are gone. Anything that should survive a loss must be stored outside the scene.
- Check it: `godot --headless --fixed-fps 60 --path . res://scenes/tests/health_check.tscn`

## Map and town

- `Terrain.Height(x, z)` is the only place that shapes the ground. Mesh, collision, rocks, navigation, city and town
  all use it. Place things on the map with it, or put them under a node that `GroundSnap` points to.
- `City.HillFactor` is the slowdown from slopes. It is separate from `TopSpeedFactor`, which belongs to fuel.
- `MapNavigation` bakes the walkable area in the background at load, with holes around the rocks.
- Check it: `godot --headless --fixed-fps 60 --path . res://scenes/tests/map_check.tscn`
