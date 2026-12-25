# FlightCompass

A small KSP 1.12 mod that adds a 2D aviation ("whiskey") compass below the altimeter in the flight scene,
styled to match the stock flight UI.

- The compass card scrolls behind a window with an orange lubber line. By default it reads like a real
  aircraft compass: the numbers get bigger to the **left** (`33 30 W 24`).
- Click the green label on the left to switch modes:
  - **HDG**: heading of the active vessel, using the same reference as the navball (the part you control from).
    When the nose points nearly straight up, it uses the top of the cockpit instead.
  - **CAM**: the direction the camera looks (in IVA, the direction the Kerbal looks).
- The active navigation waypoint (the one on the navball) shows on the card at its bearing, in its navball icon and
  color at 50 % opacity, so the card stays readable. Outside the visible part of the card it waits at the edge,
  and it blinks when the navball marker blinks. With the default reversed card it appears on the opposite side of
  the turn, like the numbers do; `reversedCard = False` puts it on the side you turn to.
- It is part of the altimeter: its edges line up with the altimeter's lower corners and it tucks under its frame.
  It slides, scales and hides (F2) together with the altimeter, and hides in map view.

## How it's built

The compass is uGUI, built in code like Foothold's UI: no Unity project, no asset bundle, no textures.
`CompassPrefab` builds a template once; each flight scene gets an instance of it, placed inside the altimeter's
hierarchy just behind the altimeter frame.

- `RoundedPanel`: the bezel and the window, a rounded rectangle mesh with gradient, rim and anti-aliased edge
- `CompassCard`: all tick marks as one mesh, rebuilt only when the heading changes
- `ShadeGraphic`: the dark card edges and the glass reflection
- `CompassView`: heading, the few visible labels (a reused pool of TMP texts), the waypoint marker, the HDG/CAM switch

`tools/preview/preview.sh` draws the compass without KSP: it runs the real mesh code with Mono
(`WAYPOINT=<bearing>` adds a stand-in waypoint marker).

## Settings

The settings file `GameData/FlightCompass/PluginData/FlightCompass.cfg` is created on first start.
Only edit it while KSP isn't running.

| key | default | meaning |
|---|---|---|
| cameraMode | False | starting mode (the mod saves the last one you used) |
| reversedCard | True | True = card reads like a real whiskey compass, False = numbers get bigger to the right |
| showDigits | True | show the heading as a number on the right side |
| scale | 1 | extra size factor on top of the altimeter's scale |
| xOffset / yOffset | 0 | moves the compass (positive = right / down) |
| damping | 10 | how fast the card follows the heading; 0 = instant |
| showWaypoint | True | show the active navigation waypoint on the card |
| waypointOpacity | 0.5 | opacity of the waypoint marker |

## Building

Run `./build.sh` in Git Bash (adapted from the Kerbal Konstructs script). It builds `src/FlightCompass.csproj` with the
MSBuild of your Visual Studio into `./GameData`, then copies that folder into the KSP `GameData`.

```
./build.sh               Release build, then copy
./build.sh -c Debug      Debug build, then copy
./build.sh --zip         Release build, copy, then pack FlightCompass-<version>.zip (7-Zip)
./build.sh -b feature/x  fetch origin/feature/x, switch to it, build, copy
./build.sh --help        all options
```

KSP folder: `--ksp-root`, else the `KSPRoot` environment variable, else `C:\Steam\SteamApps\common\Kerbal Space Program`.
KSP 1.12 ships TextMeshPro inside `Assembly-CSharp.dll`, so no separate TMP reference is needed.

## License

MIT, see [LICENSE](LICENSE). A copy is in `GameData/FlightCompass` so it ships with the mod.
