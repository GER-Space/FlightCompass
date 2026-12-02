# FlightCompass

A small KSP 1.12 mod that adds a 2D aviation ("whiskey") compass below the altimeter in the flight scene,
styled to match the stock flight UI.

- The compass card scrolls behind a window with an orange lubber line. By default it reads like a real
  aircraft compass: the numbers get bigger to the **left** (`33 30 W 24`).
- Click the green label on the left to switch modes:
  - **HDG**: heading of the active vessel, using the same reference as the navball (the part you control from).
    When the nose points nearly straight up, it uses the top of the cockpit instead.
  - **CAM**: the direction the camera looks (in IVA, the direction the Kerbal looks).
- When the altimeter buttons slide out, the compass moves down with them so it never covers them.
- Its edges line up with the altimeter's lower corners and it tucks under its frame. It scales with the altimeter's UI scale, and hides in map view and when the UI is hidden (F2).

## Settings

The settings file `GameData/FlightCompass/PluginData/FlightCompass.cfg` is created on first start.
Only edit it while KSP isn't running.

| key | default | meaning |
|---|---|---|
| cameraMode | False | starting mode (the mod saves the last one you used) |
| reversedCard | True | True = card reads like a real whiskey compass, False = numbers get bigger to the right |
| showDigits | True | show the heading as a number on the right side |
| useStockFrame | True | reuse the altimeter frame sprite if possible, otherwise use a built-in dark bezel |
| scale | 1 | extra size factor |
| xOffset / yOffset | 0 | moves the compass (positive = right / down) |
| damping | 10 | how fast the card follows the heading; 0 = instant |
| matchWidth | 0 | 0 = fixed width that lines up with the altimeter's lower corners; otherwise a fraction of the altimeter width |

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
