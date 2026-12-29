# Moving Cities

Prototype of a game where you drive a huge tiered city. Backlog tasks 1.1 to 2.3 so far.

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
- Camera: the exported values on `scenes/follow_camera.tscn`.

All sizes, speeds and camera values are first guesses.

## Conventions

- 1 unit is 1 m. The city's forward is -Z and its origin is at ground level.
- Physics layers: 1 ground, 2 rocks, 3 city, 4 pickups, 5 towns.
- Scenes in `scenes/`, C# in `scripts/` (namespace `MovingCities`), tunable resources in `data/`.
