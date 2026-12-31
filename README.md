# AR Darts

Darts on your own wall, in augmented reality. For Android, with a PC version for the mouse. Built in Unity with C# and AR Foundation.

![The PC version after three darts](docs/pc-version.png)

## At a glance

```mermaid
flowchart LR
  F[Find a surface] --> P[Tap to place the board]
  P --> T[Flick to throw]
  T --> H[Dart sticks]
  H --> S[Score]
  S --> T
```

**To play it:** download it from [Releases](https://github.com/zainkazim/ar-darts/releases/latest).
- **Windows:** unpack `AR-Darts-PC.zip` and open `AR Darts.exe`.
- **Android phone with ARCore:** install `ARDarts.apk`.

<details><summary><b>How to play on a phone</b></summary>

1. Move the phone slowly until a surface turns blue.
2. Tap a wall or clear surface to place the dartboard.
3. Aim at the board and flick upward on the screen to throw.
4. Darts stick where they land and are scored automatically. Three darts make a turn.
5. **Move board** takes the board away so you can place it again. **Reset** clears the score.

</details>

<details><summary><b>How to play on a PC</b></summary>

Move the mouse to aim the yellow cross. Hold the left button, flick up and let go to throw. The aim sways a little, and a crooked flick sends the dart sideways.

</details>

<details><summary><b>Code</b></summary>

| File | What it does |
|---|---|
| `Assets/Scripts/ARDartsGameManager.cs` | AR surface placement, touch input, throwing, the score display and round reset |
| `Assets/Scripts/PcMode.cs` | The PC version: virtual wall, mouse aiming and throwing. It switches itself off on a phone |
| `Assets/Scripts/DartProjectile.cs` | Dart flight, alignment with its velocity, impact and sticking |
| `Assets/Scripts/DartboardLayout.cs` | The regulation board: scoring and colours. The board picture is painted from the scoring rules |
| `Assets/Scripts/DartboardScorer.cs` | Turns a hit position in the room into a position on the board |
| `Assets/Editor/ARDartsProjectBuilder.cs` | Builds the playable scene and prefabs from code, and adds menu items to rebuild the scene, the Android APK and the PC version |

</details>

<details><summary><b>Building</b></summary>

1. Open the folder in Unity 2020.3.49f1 and let the packages resolve.
2. The scene is ready to use. To rebuild it from code, choose **Tools > AR Darts > Rebuild Playable Scene**.
3. **Tools > AR Darts > Build Android APK** writes `Builds/ARDarts.apk`. It runs on ARCore-capable Android devices.
4. **Tools > AR Darts > Build PC Version** writes `Builds/PC/AR Darts.exe`.

</details>

<details><summary><b>Tests</b></summary>

`sh Tests/run.sh` checks the scoring (303 checks) on Windows without Unity.

</details>

<details><summary><b>Progress since the first version (December 2026)</b></summary>

The first version could place a board on a surface, throw darts and add up a score. Running it in Unity and checking it against a real dartboard led to these changes:

| Before | Now | How it was checked |
|---|---|---|
| Throws aimed at the middle dropped below it, and slower throws missed the board | Darts fly to the point that is aimed at, at any throwing speed | Simulated throws in Unity: at the middle 25 or 50 points, slightly beside it 6 or 18, far beside it a miss |
| The board's picture and its scoring were made separately, and the bullseye rings were twice the regulation size | Both come from `DartboardLayout.cs`, with regulation measurements | 303 scoring checks |
| Found surfaces were invisible | They turn blue until the board is placed | Not yet checked on a phone |
| A dart that missed was never reported | It counts as a miss after three seconds, and three darts make a turn | Simulated throws |
| **Reset** could not be pressed, and the board could not be moved | **Reset** works, and there is a **Move board** button | **Reset** was pressed in the PC version, moving was simulated |
| Darts looked black because the scene had no light | The scene has a light | Pictures from Unity |
| Only for Android phones with ARCore | Also a PC version, and both are ready to download | Played with mouse throws on Windows; the Android app builds |

</details>

**Still open:** a test on a real Android phone, and an iPhone build, which needs a Mac.
